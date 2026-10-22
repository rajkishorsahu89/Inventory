import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe, CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { SupplierAuthService } from './supplier-auth.service';
import { SupplierPortalService, SupplierMe, SupplierPo, SupplierInvoice } from './supplier-portal.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-supplier-portal',
  standalone: true,
  imports: [FormsModule, DatePipe, CurrencyPipe, BadgeComponent, ButtonComponent, IconComponent, InputComponent, SelectComponent, SkeletonComponent, StatCardComponent, OrgCurrencyPipe],
  templateUrl: './supplier-portal.component.html',
})
export class SupplierPortalComponent implements OnInit {
  private readonly service = inject(SupplierPortalService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly auth = inject(SupplierAuthService);
  private readonly router = inject(Router);

  me = signal<SupplierMe | null>(null);
  pos = signal<SupplierPo[]>([]);
  invoices = signal<SupplierInvoice[]>([]);
  loading = signal(true);
  activeTab = signal<'orders' | 'invoices'>('orders');
  expandedPoId = signal<string | null>(null);

  showInvoiceForm = signal(false);
  invoiceSaving = signal(false);
  invoiceSuccess = signal(false);
  invoiceError = signal('');
  invoiceForm = { poId: '', invoiceNumber: '', invoiceDate: '', dueDate: '', totalAmount: 0, notes: '' };

  poOptions = computed<SelectOption[]>(() =>
    this.pos().map(po => ({ value: po.id, label: `${po.poNumber} — ${this.orgCurrency.symbol()}${po.totalAmount.toLocaleString('en-IN')}` })));

  openPoCount = computed(() => this.pos().filter(po => po.status !== 'Cancelled' && po.status !== 'Closed').length);
  pendingInvoiceCount = computed(() => this.invoices().filter(i => i.status !== 'Paid').length);
  totalOutstanding = computed(() => this.invoices().reduce((s, i) => s + i.outstanding, 0));
  totalPosValue = computed(() => this.pos().reduce((s, po) => s + po.totalAmount, 0));

  async ngOnInit(): Promise<void> {
    try {
      const [me, pos, invoices] = await Promise.all([
        this.service.getMe(),
        this.service.getPurchaseOrders(),
        this.service.getInvoices(),
      ]);
      this.me.set(me);
      this.pos.set(pos);
      this.invoices.set(invoices);
    } catch {
      // Token may be expired — redirect to login
      this.auth.logout();
      await this.router.navigate(['/']);
    } finally {
      this.loading.set(false);
    }
  }

  togglePo(id: string): void {
    this.expandedPoId.set(this.expandedPoId() === id ? null : id);
  }

  poTone(status: string): BadgeTone {
    if (status === 'Received') return 'success';
    if (status === 'Submitted') return 'primary';
    if (status === 'Cancelled') return 'neutral';
    return 'warning';
  }

  invoiceTone(status: string): BadgeTone {
    if (status === 'Paid') return 'success';
    if (status === 'PartiallyPaid') return 'warning';
    return 'danger';
  }

  async submitInvoice(): Promise<void> {
    if (!this.invoiceForm.poId) { this.invoiceError.set('Select a purchase order.'); return; }
    if (!this.invoiceForm.invoiceNumber.trim()) { this.invoiceError.set('Invoice number is required.'); return; }
    if (!this.invoiceForm.invoiceDate) { this.invoiceError.set('Invoice date is required.'); return; }
    if (!this.invoiceForm.totalAmount || this.invoiceForm.totalAmount <= 0) { this.invoiceError.set('Total amount must be greater than zero.'); return; }
    this.invoiceSaving.set(true);
    this.invoiceError.set('');
    try {
      await this.service.submitInvoice({
        poId: this.invoiceForm.poId,
        invoiceNumber: this.invoiceForm.invoiceNumber,
        invoiceDate: this.invoiceForm.invoiceDate,
        dueDate: this.invoiceForm.dueDate || null,
        totalAmount: this.invoiceForm.totalAmount,
        notes: this.invoiceForm.notes || null,
      });
      const invoices = await this.service.getInvoices();
      this.invoices.set(invoices);
      this.invoiceSuccess.set(true);
      this.invoiceForm = { poId: '', invoiceNumber: '', invoiceDate: '', dueDate: '', totalAmount: 0, notes: '' };
      this.showInvoiceForm.set(false);
    } catch {
      this.invoiceError.set('Could not submit invoice. Please try again.');
    } finally {
      this.invoiceSaving.set(false);
    }
  }

  signOut(): void {
    this.auth.logout();
    this.router.navigate(['/']);
  }
}
