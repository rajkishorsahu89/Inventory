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
import { IconComponent } from '../../shared/components/icon.component';
import { SalesService, SalesQuotation, CreateQuotationLineRequest } from './sales.service';
import { InventoryService, Product } from '../inventory/inventory.service';

@Component({
  selector: 'app-sales-quotations',
  standalone: true,
  imports: [FormsModule, CurrencyPipe, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent],
  templateUrl: './sales-quotations.component.html',
})
export class SalesQuotationsComponent implements OnInit {
  private readonly service = inject(SalesService);
  private readonly inventoryService = inject(InventoryService);

  quotations = signal<SalesQuotation[]>([]);
  products = signal<Product[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');

  form = { customerName: '', customerEmail: '', customerPhone: '', expiryDate: '', notes: '' };
  formLines: { productId: string; productName: string; qty: number; unitPrice: number }[] = [];

  productOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select product —' },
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
    this.quotations().filter(q => q.status !== 'Rejected').reduce((s, q) => s + q.lines.reduce((ls, l) => ls + l.qty * l.unitPrice, 0), 0)
  );

  async ngOnInit() {
    const [quotations, products] = await Promise.all([
      this.service.getQuotations(),
      this.inventoryService.getAll(),
    ]);
    this.quotations.set(quotations);
    this.products.set(products);
    this.loading.set(false);
  }

  openCreate() {
    this.form = { customerName: '', customerEmail: '', customerPhone: '', expiryDate: '', notes: '' };
    this.formLines = [{ productId: '', productName: '', qty: 1, unitPrice: 0 }];
    this.modalError.set('');
    this.showModal.set(true);
  }

  addLine() {
    this.formLines.push({ productId: '', productName: '', qty: 1, unitPrice: 0 });
  }

  removeLine(i: number) {
    this.formLines.splice(i, 1);
  }

  onProductSelect(i: number) {
    const p = this.products().find(x => x.id === this.formLines[i].productId);
    if (p) {
      this.formLines[i].productName = p.name;
      this.formLines[i].unitPrice = p.unitPrice;
    }
  }

  lineTotal(l: { qty: number; unitPrice: number }) { return l.qty * l.unitPrice; }
  formTotal() { return this.formLines.reduce((s, l) => s + l.qty * l.unitPrice, 0); }
  quoteTotal(q: SalesQuotation) { return q.lines.reduce((s, l) => s + l.qty * l.unitPrice, 0); }

  async saveCreate() {
    if (!this.form.customerName.trim()) { this.modalError.set('Customer name is required.'); return; }
    if (this.formLines.length === 0 || this.formLines.some(l => !l.productId)) { this.modalError.set('Add at least one product.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    try {
      const lines: CreateQuotationLineRequest[] = this.formLines.map(l => ({
        productId: l.productId, productName: l.productName, qty: l.qty, unitPrice: l.unitPrice,
      }));
      await this.service.createQuotation({
        customerName: this.form.customerName,
        customerEmail: this.form.customerEmail || null,
        customerPhone: this.form.customerPhone || null,
        expiryDate: this.form.expiryDate || null,
        notes: this.form.notes || null,
        lines,
      });
      this.quotations.set(await this.service.getQuotations());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create quotation.'); }
    this.saving.set(false);
  }

  async send(q: SalesQuotation) {
    this.actingId.set(q.id);
    try { await this.service.sendQuotation(q.id); this.quotations.set(await this.service.getQuotations()); }
    catch { alert('Failed to send.'); }
    this.actingId.set(null);
  }

  async accept(q: SalesQuotation) {
    this.actingId.set(q.id);
    try { await this.service.acceptQuotation(q.id); this.quotations.set(await this.service.getQuotations()); }
    catch { alert('Failed to accept.'); }
    this.actingId.set(null);
  }

  async reject(q: SalesQuotation) {
    if (!confirm('Reject this quotation?')) return;
    this.actingId.set(q.id);
    try { await this.service.rejectQuotation(q.id); this.quotations.set(await this.service.getQuotations()); }
    catch { alert('Failed to reject.'); }
    this.actingId.set(null);
  }

  async convert(q: SalesQuotation) {
    if (!confirm('Convert to Sales Order?')) return;
    this.actingId.set(q.id);
    try { await this.service.convertQuotationToOrder(q.id); this.quotations.set(await this.service.getQuotations()); }
    catch { alert('Failed to convert.'); }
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
}
