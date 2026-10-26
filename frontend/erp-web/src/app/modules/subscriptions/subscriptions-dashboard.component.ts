import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { SubscriptionsService, Subscription } from './subscriptions.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';

@Component({
  selector: 'app-subscriptions-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, PageHeaderComponent, StatCardComponent],
  templateUrl: './subscriptions-dashboard.component.html',
})
export class SubscriptionsDashboardComponent implements OnInit {
  private svc = inject(SubscriptionsService);
  subscriptions = signal<Subscription[]>([]);
  loading = signal(true);

  active = computed(() => this.subscriptions().filter(s => s.status === 'Active').length);
  trial = computed(() => this.subscriptions().filter(s => s.status === 'Trial').length);
  cancelled = computed(() => this.subscriptions().filter(s => s.status === 'Cancelled').length);
  mrr = computed(() =>
    this.subscriptions()
      .filter(s => s.status === 'Active' && s.billingCycle === 'Monthly')
      .reduce((sum, s) => sum + s.price, 0)
  );

  async ngOnInit() {
    try { this.subscriptions.set(await this.svc.getSubscriptions()); }
    finally { this.loading.set(false); }
  }
}
