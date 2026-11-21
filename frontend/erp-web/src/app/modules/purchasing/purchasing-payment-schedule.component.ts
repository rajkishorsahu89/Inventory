import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { PaymentSchedule, PurchasingService, SupplierInvoice } from './purchasing.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-purchasing-payment-schedule',
  standalone: true,
  imports: [DatePipe, FormsModule, BadgeComponent, ButtonComponent, EmptyStateComponent,
    IconComponent, InputComponent, ModalComponent, PageHeaderComponent, SelectComponent,
    SkeletonComponent, StatCardComponent, TableToolbarComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-payment-schedule.component.html',
})
export class PurchasingPaymentScheduleComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  private readonly toast = inject(ToastService);

  schedules = signal<PaymentSchedule[]>([]);
  invoices = signal<SupplierInvoice[]>([]);
  loading = signal(true);
  search = signal('');

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.schedules().filter(s =>
      !q || `${s.invoiceNumber} ${s.supplierName} ${s.status}`.toLowerCase().includes(q));
  });

  dueThisWeek = computed(() => {
    const cutoff = new Date(); cutoff.setDate(cutoff.getDate() + 7);
    return this.schedules().filter(s => s.status === 'Scheduled' && new Date(s.scheduledDate) <= cutoff).length;
  });

  totalScheduled = computed(() =>
    this.schedules().filter(s => s.status === 'Scheduled').reduce((sum, s) => sum + s.amount, 0));

  invoiceOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select invoice (optional) —' },
    ...this.invoices().filter(i => i.status !== 'Paid').map(i => ({
      value: i.id,
      label: `${i.invoiceNumber} · ${i.supplierName} · ${i.totalAmount - i.amountPaid} due`,
    })),
  ]);

  showModal = signal(false);
  saving = signal(false);
  form = { invoiceId: '', invoiceNumber: '', supplierId: '', supplierName: '', scheduledDate: '', amount: 0, notes: '' };

  async ngOnInit(): Promise<void> {
    const [schedules, invoices] = await Promise.all([
      this.service.getPaymentSchedules().catch(() => []),
      this.service.getInvoices().catch(() => []),
    ]);
    this.schedules.set(schedules);
    this.invoices.set(invoices);
    this.loading.set(false);
  }

  openCreate(): void {
    this.form = { invoiceId: '', invoiceNumber: '', supplierId: '', supplierName: '', scheduledDate: new Date().toISOString().split('T')[0], amount: 0, notes: '' };
    this.showModal.set(true);
  }

  onInvoiceSelect(id: string): void {
    const inv = this.invoices().find(i => i.id === id);
    if (inv) {
      this.form.invoiceNumber = inv.invoiceNumber;
      this.form.supplierId = inv.supplierId;
      this.form.supplierName = inv.supplierName;
      this.form.amount = +(inv.totalAmount - inv.amountPaid).toFixed(2);
    }
  }

  async save(): Promise<void> {
    if (!this.form.supplierName.trim() || !this.form.scheduledDate) {
      this.toast.error('Supplier name and scheduled date are required.'); return;
    }
    this.saving.set(true);
    try {
      await this.service.createPaymentSchedule({
        invoiceId: this.form.invoiceId || null,
        invoiceNumber: this.form.invoiceNumber.trim() || 'N/A',
        supplierId: this.form.supplierId ? (this.form.supplierId as unknown as string) : '00000000-0000-0000-0000-000000000000' as unknown as string,
        supplierName: this.form.supplierName.trim(),
        scheduledDate: this.form.scheduledDate,
        amount: this.form.amount,
        notes: this.form.notes.trim() || null,
      });
      this.schedules.set(await this.service.getPaymentSchedules());
      this.showModal.set(false);
      this.toast.success('Payment scheduled.');
    } catch { this.toast.error('Could not save.'); }
    finally { this.saving.set(false); }
  }

  async markPaid(id: string): Promise<void> {
    try {
      await this.service.markSchedulePaid(id);
      this.schedules.set(await this.service.getPaymentSchedules());
      this.toast.success('Marked as paid.');
    } catch { this.toast.error('Could not update.'); }
  }

  async cancel(id: string): Promise<void> {
    try {
      await this.service.cancelPaymentSchedule(id);
      this.schedules.set(await this.service.getPaymentSchedules());
    } catch { this.toast.error('Could not cancel.'); }
  }

  statusTone(s: string): BadgeTone {
    if (s === 'Paid') return 'success';
    if (s === 'Cancelled') return 'neutral';
    return 'warning';
  }

  isDue(scheduledDate: string): boolean {
    const d = new Date(scheduledDate);
    const today = new Date(); today.setHours(0,0,0,0);
    return d <= today;
  }
}
