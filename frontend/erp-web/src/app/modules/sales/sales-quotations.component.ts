import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';
import { SalesService, SalesQuotation, Customer, CreateQuotationLineRequest } from './sales.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { AccountService } from '../../core/auth/account.service';

@Component({
  selector: 'app-sales-quotations',
  standalone: true,
  imports: [FormsModule, CurrencyPipe, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent, OrgCurrencyPipe],
  templateUrl: './sales-quotations.component.html',
})
export class SalesQuotationsComponent implements OnInit {
  private readonly service = inject(SalesService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly inventoryService = inject(InventoryService);
  private readonly toast = inject(ToastService);
  private readonly accountSvc = inject(AccountService);

  currentUserName = signal('');

  quotations = signal<SalesQuotation[]>([]);
  products = signal<Product[]>([]);
  customers = signal<Customer[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  search = signal('');
  selectedQuotation = signal<SalesQuotation | null>(null);

  confirmReject = signal<SalesQuotation | null>(null);
  confirmConvert = signal<SalesQuotation | null>(null);

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');

  readonly taxRateOptions: SelectOption[] = [
    { value: '0', label: 'No Tax (0%)' },
    { value: '5', label: 'GST 5%' },
    { value: '12', label: 'GST 12%' },
    { value: '18', label: 'GST 18%' },
    { value: '28', label: 'GST 28%' },
  ];

  form = { customerId: '', customerName: '', customerEmail: '', customerPhone: '', expiryDate: '', notes: '', salesPerson: '' };
  formLines: { productId: string; productName: string; qty: number; unitPrice: number; taxRate: string }[] = [];

  customerOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Type manually or pick a customer —' },
    ...this.customers().filter(c => c.isActive).map(c => ({ value: c.id, label: c.name })),
  ]);

  productOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Select product' },
    ...this.products().filter(p => p.isActive).map(p => ({ value: p.id, label: `${p.name} (${p.sku})` })),
  ]);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.quotations().filter(qt =>
      !q || qt.customerName.toLowerCase().includes(q) || qt.quoteNumber.toLowerCase().includes(q) || qt.status.toLowerCase().includes(q)
    );
  });

  totalDraft = computed(() => this.quotations().filter(q => q.status === 'Draft').length);
  totalSent = computed(() => this.quotations().filter(q => q.status === 'Sent').length);
  totalAccepted = computed(() => this.quotations().filter(q => q.status === 'Accepted').length);

  totalValue = computed(() =>
    this.quotations().filter(q => q.status !== 'Rejected').reduce((s, q) => s + this.quoteTotal(q), 0)
  );

  async ngOnInit() {
    const [quotations, products, customers] = await Promise.all([
      this.service.getQuotations(),
      this.inventoryService.getAll(),
      this.service.getCustomers(),
    ]);
    this.quotations.set(quotations);
    this.products.set(products);
    this.customers.set(customers);
    this.loading.set(false);
    this.accountSvc.getProfile().then(p => this.currentUserName.set(`${p.firstName} ${p.lastName}`.trim())).catch(() => {});
  }

  pickCustomer(id: string) {
    const c = this.customers().find(c => c.id === id);
    if (c) {
      this.form.customerName = c.name;
      this.form.customerEmail = c.email ?? '';
      this.form.customerPhone = c.phone ?? '';
    } else {
      this.form.customerName = '';
      this.form.customerEmail = '';
      this.form.customerPhone = '';
    }
  }

  openCreate() {
    this.form = { customerId: '', customerName: '', customerEmail: '', customerPhone: '', expiryDate: '', notes: '', salesPerson: this.currentUserName() };
    this.formLines = [{ productId: '', productName: '', qty: 1, unitPrice: 0, taxRate: '0' }];
    this.modalError.set('');
    this.showModal.set(true);
  }

  addLine() {
    this.formLines.push({ productId: '', productName: '', qty: 1, unitPrice: 0, taxRate: '0' });
  }

  removeLine(i: number) {
    this.formLines.splice(i, 1);
  }

  onProductSelect(i: number) {
    const p = this.products().find(x => x.id === this.formLines[i].productId);
    if (p) {
      this.formLines[i].productName = p.name;
      this.formLines[i].unitPrice = p.unitPrice;
      this.formLines[i].taxRate = String(p.taxRatePercent ?? 0);
    }
  }

  private parseTaxRate(taxRate: string): number { return parseFloat(taxRate) || 0; }
  lineSubtotal(l: { qty: number; unitPrice: number }) { return l.qty * l.unitPrice; }
  formLineTax(l: { qty: number; unitPrice: number; taxRate: string }) { return l.qty * l.unitPrice * this.parseTaxRate(l.taxRate) / 100; }
  formLineTotal(l: { qty: number; unitPrice: number; taxRate: string }) { return this.lineSubtotal(l) + this.formLineTax(l); }
  formSubtotal() { return this.formLines.reduce((s, l) => s + this.lineSubtotal(l), 0); }
  formTax() { return this.formLines.reduce((s, l) => s + this.formLineTax(l), 0); }
  formTotal() { return this.formSubtotal() + this.formTax(); }
  quoteSubtotal(q: SalesQuotation) { return q.lines.reduce((s, l) => s + l.qty * l.unitPrice, 0); }
  quoteTax(q: SalesQuotation) { return q.lines.reduce((s, l) => s + l.qty * l.unitPrice * l.taxRatePercent / 100, 0); }
  quoteTotal(q: SalesQuotation) { return this.quoteSubtotal(q) + this.quoteTax(q); }

  async saveCreate() {
    if (!this.form.customerName.trim()) { this.modalError.set('Customer name is required.'); return; }
    if (this.formLines.length === 0 || this.formLines.some(l => !l.productId)) { this.modalError.set('Add at least one product.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    try {
      const lines: CreateQuotationLineRequest[] = this.formLines.map(l => ({
        productId: l.productId, productName: l.productName, qty: l.qty, unitPrice: l.unitPrice,
        taxRatePercent: parseFloat(l.taxRate) || 0,
      }));
      await this.service.createQuotation({
        customerName: this.form.customerName,
        customerEmail: this.form.customerEmail || null,
        customerPhone: this.form.customerPhone || null,
        expiryDate: this.form.expiryDate || null,
        notes: this.form.notes || null,
        lines,
        salesPerson: this.form.salesPerson.trim() || null,
      });
      this.quotations.set(await this.service.getQuotations());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create quotation.'); }
    this.saving.set(false);
  }

  openDetail(q: SalesQuotation) { this.selectedQuotation.set(q); }
  closeDetail() { this.selectedQuotation.set(null); }
  refreshDetail(id: string) {
    const updated = this.quotations().find(q => q.id === id);
    if (updated) this.selectedQuotation.set(updated);
  }

  async send(q: SalesQuotation) {
    this.actingId.set(q.id);
    try { await this.service.sendQuotation(q.id); this.quotations.set(await this.service.getQuotations()); this.refreshDetail(q.id); }
    catch { this.toast.error('Failed to send quotation.'); }
    this.actingId.set(null);
  }

  async accept(q: SalesQuotation) {
    this.actingId.set(q.id);
    try { await this.service.acceptQuotation(q.id); this.quotations.set(await this.service.getQuotations()); this.refreshDetail(q.id); }
    catch { this.toast.error('Failed to accept quotation.'); }
    this.actingId.set(null);
  }

  async confirmAndReject() {
    const q = this.confirmReject();
    if (!q) return;
    this.confirmReject.set(null);
    this.actingId.set(q.id);
    try { await this.service.rejectQuotation(q.id); this.quotations.set(await this.service.getQuotations()); this.refreshDetail(q.id); }
    catch { this.toast.error('Failed to reject quotation.'); }
    this.actingId.set(null);
  }

  async confirmAndConvert() {
    const q = this.confirmConvert();
    if (!q) return;
    this.confirmConvert.set(null);
    this.actingId.set(q.id);
    try { await this.service.convertQuotationToOrder(q.id); this.quotations.set(await this.service.getQuotations()); this.closeDetail(); }
    catch { this.toast.error('Failed to convert quotation.'); }
    this.actingId.set(null);
  }

  toggleExpand(id: string) {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }

  tone(status: string): BadgeTone {
    if (status === 'Accepted' || status === 'Converted') return 'success';
    if (status === 'Sent') return 'primary';
    if (status === 'Rejected') return 'danger';
    if (status === 'Draft') return 'neutral';
    return 'neutral';
  }

  async downloadPdf(q: SalesQuotation) {
    try {
      const blob = await this.service.downloadQuotationPdf(q.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = `${q.quoteNumber}.pdf`; a.click();
      setTimeout(() => URL.revokeObjectURL(url), 5000);
    } catch { this.toast.error('Could not download PDF.'); }
  }
}
