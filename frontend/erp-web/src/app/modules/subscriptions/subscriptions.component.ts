import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { exportToCsv } from '../../shared/utils/csv-export';
import { SubscriptionsService, Subscription, SubscriptionPlan, CreateSubscriptionRequest } from './subscriptions.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';

@Component({
  selector: 'app-subscriptions',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent],
  templateUrl: './subscriptions.component.html',
})
export class SubscriptionsComponent implements OnInit {
  private svc = inject(SubscriptionsService);
  subscriptions = signal<Subscription[]>([]);
  plans = signal<SubscriptionPlan[]>([]);
  loading = signal(true);
  showModal = false;
  saving = signal(false);
  form: CreateSubscriptionRequest = { planId: '', customerName: '', customerEmail: '', customerId: null };

  async ngOnInit() { await this.load(); }
  async load() {
    this.loading.set(true);
    try {
      const [subs, plans] = await Promise.all([this.svc.getSubscriptions(), this.svc.getPlans()]);
      this.subscriptions.set(subs);
      this.plans.set(plans);
    } finally { this.loading.set(false); }
  }
  openNew() {
    this.form = { planId: this.plans()[0]?.id ?? '', customerName: '', customerEmail: '', customerId: null };
    this.showModal = true;
  }
  async save() {
    this.saving.set(true);
    try { await this.svc.createSubscription(this.form); this.showModal = false; await this.load(); }
    finally { this.saving.set(false); }
  }
  async cancel(id: string) { if (confirm('Cancel subscription?')) { await this.svc.cancel(id); await this.load(); } }
  statusClass(s: string) { return s === 'Active' ? 'text-success' : s === 'Trial' ? 'text-primary' : s === 'Cancelled' ? 'text-danger' : 'text-fg-muted'; }

  exportCsv(): void {
    exportToCsv('subscriptions.csv', this.subscriptions().map(s => ({
      Customer: s.customerName,
      Email: s.customerEmail,
      Plan: s.planName,
      'Billing Cycle': s.billingCycle,
      Price: s.price,
      Status: s.status,
      'Start Date': s.startDate.slice(0, 10),
      'Period End': s.currentPeriodEnd.slice(0, 10),
    })));
  }
}
