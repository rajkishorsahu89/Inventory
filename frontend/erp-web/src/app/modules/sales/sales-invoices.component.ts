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
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SalesService, CustomerInvoice, SalesOrder } from './sales.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-sales-invoices',
  standalone: true,
  imports: [FormsModule, DecimalPipe, DatePipe, PageHeaderComponent, StatCardComponent,
    TableToolbarComponent, ButtonComponent, InputComponent, SelectComponent,
    BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent, OrgCurrencyPipe],
  templateUrl: './sales-invoices.component.html',
})
export class SalesInvoicesComponent implements OnInit {
  private readonly service = inject(SalesService);
  readonly orgCurrency = inject(OrgCurrencyService);

  invoices = signal<CustomerInvoice[]>([]);
  fulfilledOrders = signal<SalesOrder[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  expandedId = signal<string | null>(null);
  selectedInvoice = signal<CustomerInvoice | null>(null);

  showModal = signal(false);
  showPayModal = signal(false);
  saving = signal(false);
  modalError = signal('');

  form = { soId: '', invoiceDate: '', dueDate: '', totalAmount: 0, notes: '' };
  payForm = { amount: 0 };
  payingId = signal<string | null>(null);
  emailingId = signal<string | null>(null);
  emailSuccess = signal<string | null>(null);

  soOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Select fulfilled SO' },
    ...this.fulfilledOrders().map(o => ({ value: o.id, label: `${o.soNumber} · ${o.customerName}` })),
  ]);

  filteredInvoices = computed(() => {
    const q = this.search().toLowerCase();
    return this.invoices().filter(i =>
      !q || i.invoiceNumber.toLowerCase().includes(q) || i.customerName.toLowerCase().includes(q) || i.soNumber.toLowerCase().includes(q)
    );
  });

  unpaidCount = computed(() => this.invoices().filter(i => i.status === 'Unpaid').length);
  partialCount = computed(() => this.invoices().filter(i => i.status === 'PartiallyPaid').length);
  paidCount = computed(() => this.invoices().filter(i => i.status === 'Paid').length);
  totalReceivable = computed(() => this.invoices().reduce((s, i) => s + (i.totalAmount - i.amountPaid), 0));

  statusTone(status: string): BadgeTone {
    return ({ Unpaid: 'danger', PartiallyPaid: 'warning', Paid: 'success' } as Record<string, BadgeTone>)[status] ?? 'neutral';
  }

  async ngOnInit() {
    const [, orders] = await Promise.all([this.load(), this.service.getOrders()]);
    this.fulfilledOrders.set(orders.filter(o => o.status === 'Fulfilled'));
  }

  private async load() {
    this.loading.set(true);
    try { this.invoices.set(await this.service.getInvoices()); } finally { this.loading.set(false); }
  }

  openDetail(inv: CustomerInvoice) { this.selectedInvoice.set(inv); }
  closeDetail() { this.selectedInvoice.set(null); }
  refreshDetail(id: string) {
    const updated = this.invoices().find(i => i.id === id);
    if (updated) this.selectedInvoice.set(updated);
  }

  openAdd() {
    this.form = { soId: '', invoiceDate: new Date().toISOString().slice(0, 10), dueDate: '', totalAmount: 0, notes: '' };
    this.modalError.set('');
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); }

  onSoSelected(soId: string) {
    const so = this.fulfilledOrders().find(o => o.id === soId);
    if (so) {
      const total = so.lines.reduce((s, l) => s + l.qty * l.unitPrice, 0);
      this.form.totalAmount = total;
    }
  }

  async submit() {
    if (!this.form.soId) { this.modalError.set('Select a sales order.'); return; }
    if (!this.form.invoiceDate) { this.modalError.set('Invoice date is required.'); return; }
    this.saving.set(true);
    try {
      await this.service.createInvoice({
        soId: this.form.soId,
        invoiceDate: this.form.invoiceDate,
        dueDate: this.form.dueDate || null,
        totalAmount: this.form.totalAmount,
        notes: this.form.notes || null,
      });
      await this.load(); this.closeModal();
    } catch { this.modalError.set('Failed to create invoice.'); } finally { this.saving.set(false); }
  }

  async printInvoice(inv: CustomerInvoice) {
    try {
      const blob = await this.service.downloadInvoicePdf(inv.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `${inv.invoiceNumber}.pdf`;
      a.click();
      setTimeout(() => URL.revokeObjectURL(url), 5000);
    } catch {
      this.emailSuccess.set(`Could not download PDF for ${inv.invoiceNumber}.`);
    }
  }

  async sendEmail(inv: CustomerInvoice) {
    if (!inv.customerEmail) { this.emailSuccess.set(`No email address for ${inv.customerName}.`); return; }
    this.emailingId.set(inv.id);
    this.emailSuccess.set(null);
    try {
      await this.service.emailInvoice(inv.id);
      this.emailSuccess.set(`Invoice ${inv.invoiceNumber} sent to ${inv.customerEmail}.`);
    } catch {
      this.emailSuccess.set(`Failed to send email for ${inv.invoiceNumber}.`);
    } finally {
      this.emailingId.set(null);
    }
  }

  openPay(invoice: CustomerInvoice) {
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
      const id2 = id;
      await this.load(); this.closePayModal(); this.refreshDetail(id2);
    } catch { } finally { this.saving.set(false); }
  }
}
