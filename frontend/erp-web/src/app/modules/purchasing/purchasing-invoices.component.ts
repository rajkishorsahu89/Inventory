import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DecimalPipe, DatePipe } from '@angular/common';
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
import { PurchasingService, SupplierInvoice, PurchaseOrder } from './purchasing.service';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-purchasing-invoices',
  standalone: true,
  imports: [FormsModule, DecimalPipe, DatePipe, PageHeaderComponent, StatCardComponent,
    TableToolbarComponent, ButtonComponent, InputComponent, SelectComponent,
    BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-invoices.component.html',
})
export class PurchasingInvoicesComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  readonly orgCurrency = inject(OrgCurrencyService);

  invoices = signal<SupplierInvoice[]>([]);
  receivedPOs = signal<PurchaseOrder[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  showPayModal = signal(false);
  saving = signal(false);
  modalError = signal('');

  form = { poId: '', invoiceNumber: '', invoiceDate: '', dueDate: '', totalAmount: 0, notes: '' };
  attachmentFile: File | null = null;
  payForm = { amount: 0 };
  payingId = signal<string | null>(null);

  poOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select received PO —' },
    ...this.receivedPOs().map(po => ({ value: po.id, label: `${po.poNumber} · ${po.supplierName}` })),
  ]);

  statusOptions: SelectOption[] = [
    { value: 'Unpaid', label: 'Unpaid' },
    { value: 'PartiallyPaid', label: 'Partially Paid' },
    { value: 'Paid', label: 'Paid' },
  ];

  filteredInvoices = computed(() => {
    const q = this.search().toLowerCase();
    return this.invoices().filter(i =>
      !q || i.invoiceNumber.toLowerCase().includes(q) || i.supplierName.toLowerCase().includes(q) || i.poNumber.toLowerCase().includes(q)
    );
  });

  unpaidCount = computed(() => this.invoices().filter(i => i.status === 'Unpaid').length);
  partialCount = computed(() => this.invoices().filter(i => i.status === 'PartiallyPaid').length);
  paidCount = computed(() => this.invoices().filter(i => i.status === 'Paid').length);
  totalOutstanding = computed(() => this.invoices().reduce((s, i) => s + (i.totalAmount - i.amountPaid), 0));

  statusTone(status: string): BadgeTone {
    return ({ Unpaid: 'danger', PartiallyPaid: 'warning', Paid: 'success' } as Record<string, BadgeTone>)[status] ?? 'neutral';
  }

  isOverdue(inv: SupplierInvoice): boolean {
    return inv.status !== 'Paid' && !!inv.dueDate && new Date(inv.dueDate) < new Date();
  }

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [invoices, orders] = await Promise.all([
        this.service.getInvoices().catch(() => [] as SupplierInvoice[]),
        this.service.getOrders().catch(() => [] as PurchaseOrder[]),
      ]);
      this.invoices.set(invoices);
      this.receivedPOs.set(orders.filter(o => o.status === 'Received'));
    } finally {
      this.loading.set(false);
    }
  }

  private async load() {
    this.loading.set(true);
    try { this.invoices.set(await this.service.getInvoices()); }
    catch { /* keep invoices as-is on refresh failure */ }
    finally { this.loading.set(false); }
  }

  openAdd() {
    this.form = { poId: '', invoiceNumber: '', invoiceDate: new Date().toISOString().slice(0, 10), dueDate: '', totalAmount: 0, notes: '' };
    this.attachmentFile = null;
    this.modalError.set('');
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); this.attachmentFile = null; }

  onAttachmentPicked(event: Event) {
    const input = event.target as HTMLInputElement;
    this.attachmentFile = input.files?.[0] ?? null;
  }

  onPoSelected(poId: string) {
    const po = this.receivedPOs().find(p => p.id === poId);
    if (po) {
      const total = po.lines.reduce((s, l) => s + l.orderedQty * l.unitPrice, 0);
      this.form.totalAmount = total;
    }
  }

  async submit() {
    if (!this.form.poId) { this.modalError.set('Select a purchase order.'); return; }
    if (!this.form.invoiceNumber.trim()) { this.modalError.set('Invoice number is required.'); return; }
    if (!this.form.invoiceDate) { this.modalError.set('Invoice date is required.'); return; }
    this.saving.set(true);
    try {
      const { id } = await this.service.createInvoice({
        poId: this.form.poId,
        invoiceNumber: this.form.invoiceNumber,
        invoiceDate: this.form.invoiceDate,
        dueDate: this.form.dueDate || null,
        totalAmount: this.form.totalAmount,
        notes: this.form.notes || null,
      });
      if (this.attachmentFile) {
        await this.service.uploadInvoiceAttachment(id, this.attachmentFile).catch(() => {});
      }
      await this.load(); this.closeModal();
    } catch { this.modalError.set('Failed to create invoice.'); } finally { this.saving.set(false); }
  }

  async attachFile(id: string, event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    this.actingId.set(id);
    try {
      await this.service.uploadInvoiceAttachment(id, file);
      await this.load();
    } catch { } finally { this.actingId.set(null); input.value = ''; }
  }

  async downloadAttachment(id: string) {
    try {
      const blob = await this.service.downloadInvoiceAttachment(id);
      const inv = this.invoices().find(i => i.id === id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = inv?.attachmentFileName ?? 'invoice'; a.click();
      setTimeout(() => URL.revokeObjectURL(url), 5000);
    } catch { }
  }

  openPay(invoice: SupplierInvoice) {
    this.payingId.set(invoice.id);
    this.payForm = { amount: +(invoice.totalAmount - invoice.amountPaid).toFixed(2) };
    this.showPayModal.set(true);
  }

  closePayModal() { this.showPayModal.set(false); this.payingId.set(null); }

  async submitPay() {
    const id = this.payingId();
    if (!id) return;
    this.saving.set(true);
    try {
      await this.service.recordPayment(id, { amount: this.payForm.amount });
      await this.load(); this.closePayModal();
    } catch { } finally { this.saving.set(false); }
  }
}
