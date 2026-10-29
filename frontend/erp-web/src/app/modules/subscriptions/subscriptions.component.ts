import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { exportToCsv } from '../../shared/utils/csv-export';
import { ToastService } from '../../core/toast/toast.service';
import { SubscriptionsService, Subscription, SubscriptionPlan, CreateSubscriptionRequest } from './subscriptions.service';
import { ContactService, Contact } from '../crm/contacts/contact.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';

@Component({
  selector: 'app-subscriptions',
  standalone: true,
  imports: [CommonModule, DatePipe, FormsModule, RouterLink, PageHeaderComponent, ButtonComponent, CardComponent,
    SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent,
    BadgeComponent, TableToolbarComponent],
  templateUrl: './subscriptions.component.html',
})
export class SubscriptionsComponent implements OnInit {
  private svc = inject(SubscriptionsService);
  private contactSvc = inject(ContactService);
  private toast = inject(ToastService);

  subscriptions = signal<Subscription[]>([]);
  plans = signal<SubscriptionPlan[]>([]);
  loading = signal(true);
  acting = signal(false);

  search = signal('');
  statusFilter = signal('all');

  readonly STATUS_OPTIONS = ['all', 'Active', 'Trial', 'Paused', 'Cancelled'];

  readonly filtered = computed(() => {
    const q = this.search().toLowerCase().trim();
    const status = this.statusFilter();
    return this.subscriptions().filter(s => {
      if (status !== 'all' && s.status !== status) return false;
      if (!q) return true;
      return s.customerName.toLowerCase().includes(q) || s.customerEmail.toLowerCase().includes(q) || s.planName.toLowerCase().includes(q);
    });
  });

  readonly PAGE_SIZE = 10;
  page = signal(1);
  readonly totalPages = computed(() => Math.max(1, Math.ceil(this.filtered().length / this.PAGE_SIZE)));
  readonly paged = computed(() => {
    const p = Math.min(this.page(), this.totalPages());
    return this.filtered().slice((p - 1) * this.PAGE_SIZE, p * this.PAGE_SIZE);
  });
  setSearch(v: string) { this.search.set(v); this.page.set(1); }
  setStatus(v: string) { this.statusFilter.set(v); this.page.set(1); }
  pageEnd() { return Math.min(this.page() * this.PAGE_SIZE, this.filtered().length); }
  pageRange(): number[] {
    const total = this.totalPages(), cur = this.page();
    if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1);
    const pages: number[] = [1];
    if (cur > 3) pages.push(-1);
    for (let p = Math.max(2, cur - 1); p <= Math.min(total - 1, cur + 1); p++) pages.push(p);
    if (cur < total - 2) pages.push(-1);
    pages.push(total);
    return pages;
  }

  // New subscription modal
  showModal = false;
  saving = signal(false);
  form: CreateSubscriptionRequest = { planId: '', customerName: '', customerEmail: '', customerId: null };

  // CRM contact picker
  private allContacts: Contact[] = [];
  contactSearch = signal('');
  contactDropdownOpen = signal(false);
  readonly contactSuggestions = computed(() => {
    const q = this.contactSearch().toLowerCase().trim();
    if (!q) return [];
    return this.allContacts
      .filter(c => `${c.firstName} ${c.lastName}`.toLowerCase().includes(q) || c.email.toLowerCase().includes(q) || c.companyName.toLowerCase().includes(q))
      .slice(0, 6);
  });

  // Confirm modals
  cancelId = signal<string | null>(null);
  pauseId = signal<string | null>(null);

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    try {
      const [subs, plans, contacts] = await Promise.all([
        this.svc.getSubscriptions(), this.svc.getPlans(), this.contactSvc.getAll().catch(() => [] as Contact[])
      ]);
      this.subscriptions.set(subs);
      this.plans.set(plans);
      this.allContacts = contacts;
    } finally { this.loading.set(false); }
  }

  openNew() {
    this.form = { planId: this.plans()[0]?.id ?? '', customerName: '', customerEmail: '', customerId: null };
    this.contactSearch.set('');
    this.contactDropdownOpen.set(false);
    this.showModal = true;
  }

  pickContact(c: Contact): void {
    this.form.customerId = c.id;
    this.form.customerName = `${c.firstName} ${c.lastName}`.trim();
    this.form.customerEmail = c.email;
    this.contactSearch.set(this.form.customerName);
    this.contactDropdownOpen.set(false);
  }

  clearContact(): void {
    this.form.customerId = null;
    this.form.customerName = '';
    this.form.customerEmail = '';
    this.contactSearch.set('');
    this.contactDropdownOpen.set(false);
  }

  async save() {
    this.saving.set(true);
    try { await this.svc.createSubscription(this.form); this.showModal = false; await this.load(); }
    catch { this.toast.error('Failed to create subscription.'); }
    finally { this.saving.set(false); }
  }

  async doCancel() {
    const id = this.cancelId();
    if (!id) return;
    this.acting.set(true);
    try { await this.svc.cancel(id); this.toast.info('Subscription cancelled.'); this.cancelId.set(null); await this.load(); }
    catch { this.toast.error('Failed to cancel subscription.'); }
    finally { this.acting.set(false); }
  }

  async doPause() {
    const id = this.pauseId();
    if (!id) return;
    this.acting.set(true);
    try { await this.svc.pause(id); this.toast.info('Subscription paused.'); this.pauseId.set(null); await this.load(); }
    catch { this.toast.error('Failed to pause subscription.'); }
    finally { this.acting.set(false); }
  }

  async resume(id: string) {
    this.acting.set(true);
    try { await this.svc.resume(id); this.toast.success('Subscription resumed.'); await this.load(); }
    catch { this.toast.error('Failed to resume subscription.'); }
    finally { this.acting.set(false); }
  }

  statusTone(s: string): 'success' | 'primary' | 'warning' | 'neutral' {
    if (s === 'Active') return 'success';
    if (s === 'Trial') return 'primary';
    if (s === 'Paused') return 'warning';
    return 'neutral';
  }

  exportCsv(): void {
    exportToCsv('subscriptions.csv', this.filtered().map(s => ({
      Customer: s.customerName, Email: s.customerEmail,
      Plan: s.planName, 'Billing Cycle': s.billingCycle,
      Price: s.price, Status: s.status,
      'Start Date': s.startDate.slice(0, 10),
      'Period End': s.currentPeriodEnd.slice(0, 10),
    })));
  }
}
