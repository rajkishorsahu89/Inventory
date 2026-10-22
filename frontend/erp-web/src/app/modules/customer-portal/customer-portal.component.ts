import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { CustomerAuthService } from './customer-auth.service';
import { CustomerPortalService, CustomerMe, CustomerOrder, CustomerInvoice } from './customer-portal.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-customer-portal',
  standalone: true,
  imports: [FormsModule, CurrencyPipe, DatePipe, BadgeComponent, ButtonComponent, IconComponent, InputComponent, SelectComponent, SkeletonComponent, StatCardComponent, OrgCurrencyPipe],
  templateUrl: './customer-portal.component.html',
})
export class CustomerPortalComponent implements OnInit {
  private readonly service = inject(CustomerPortalService);
  private readonly auth = inject(CustomerAuthService);
  private readonly router = inject(Router);

  me = signal<CustomerMe | null>(null);
  orders = signal<CustomerOrder[]>([]);
  invoices = signal<CustomerInvoice[]>([]);
  loading = signal(true);
  activeTab = signal<'orders' | 'invoices' | 'support'>('orders');
  expandedOrderId = signal<string | null>(null);

  showTicketForm = signal(false);
  ticketSaving = signal(false);
  ticketSuccess = signal(false);
  ticketError = signal('');
  ticketForm = { subject: '', description: '', priority: 'Medium' };

  priorityOptions: SelectOption[] = [
    { value: 'Low', label: 'Low' },
    { value: 'Medium', label: 'Medium' },
    { value: 'High', label: 'High' },
  ];

  openOrderCount = computed(() => this.orders().filter(o => o.status !== 'Cancelled' && o.status !== 'Fulfilled').length);
  totalOrdersValue = computed(() => this.orders().reduce((s, o) => s + o.totalAmount, 0));
  unpaidInvoiceCount = computed(() => this.invoices().filter(i => i.status !== 'Paid').length);
  totalOutstanding = computed(() => this.invoices().reduce((s, i) => s + i.outstanding, 0));

  async ngOnInit(): Promise<void> {
    try {
      const [me, orders, invoices] = await Promise.all([
        this.service.getMe(),
        this.service.getOrders(),
        this.service.getInvoices(),
      ]);
      this.me.set(me);
      this.orders.set(orders);
      this.invoices.set(invoices);
    } catch {
      this.auth.logout();
      await this.router.navigate(['/']);
    } finally {
      this.loading.set(false);
    }
  }

  toggleOrder(id: string): void {
    this.expandedOrderId.set(this.expandedOrderId() === id ? null : id);
  }

  orderTone(status: string): BadgeTone {
    if (status === 'Fulfilled') return 'success';
    if (status === 'Confirmed') return 'primary';
    if (status === 'Cancelled') return 'neutral';
    return 'warning';
  }

  invoiceTone(status: string): BadgeTone {
    if (status === 'Paid') return 'success';
    if (status === 'PartiallyPaid') return 'warning';
    return 'danger';
  }

  async submitTicket(): Promise<void> {
    if (!this.ticketForm.subject.trim() || !this.ticketForm.description.trim()) {
      this.ticketError.set('Subject and description are required.');
      return;
    }
    this.ticketSaving.set(true);
    this.ticketError.set('');
    try {
      await this.service.submitTicket(this.ticketForm);
      this.ticketSuccess.set(true);
      this.ticketForm = { subject: '', description: '', priority: 'Medium' };
      this.showTicketForm.set(false);
    } catch {
      this.ticketError.set('Could not submit ticket. Please try again.');
    } finally {
      this.ticketSaving.set(false);
    }
  }

  signOut(): void {
    this.auth.logout();
    this.router.navigate(['/']);
  }
}
