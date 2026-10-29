import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../shared/components/badge.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Subscription, SubscriptionsService } from './subscriptions.service';

@Component({
  selector: 'app-subscriptions-dashboard',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, BadgeComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './subscriptions-dashboard.component.html',
})
export class SubscriptionsDashboardComponent implements OnInit {
  private svc = inject(SubscriptionsService);
  subscriptions = signal<Subscription[]>([]);
  loading = signal(true);

  readonly active = computed(() => this.subscriptions().filter(s => s.status === 'Active').length);
  readonly trial = computed(() => this.subscriptions().filter(s => s.status === 'Trial').length);
  readonly cancelled = computed(() => this.subscriptions().filter(s => s.status === 'Cancelled').length);
  readonly mrr = computed(() =>
    this.subscriptions()
      .filter(s => s.status === 'Active' && s.billingCycle === 'Monthly')
      .reduce((sum, s) => sum + s.price, 0)
  );

  readonly expiringTrials = computed(() => {
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() + 7);
    return this.subscriptions()
      .filter(s => s.status === 'Trial' && s.trialEndsAt && new Date(s.trialEndsAt) <= cutoff)
      .sort((a, b) => a.trialEndsAt!.localeCompare(b.trialEndsAt!));
  });

  readonly renewingSoon = computed(() => {
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() + 7);
    return this.subscriptions()
      .filter(s => s.status === 'Active' && new Date(s.currentPeriodEnd) <= cutoff)
      .sort((a, b) => a.currentPeriodEnd.localeCompare(b.currentPeriodEnd))
      .slice(0, 6);
  });

  readonly planBreakdown = computed(() => {
    const map = new Map<string, number>();
    for (const s of this.subscriptions().filter(s => s.status === 'Active')) {
      map.set(s.planName, (map.get(s.planName) ?? 0) + 1);
    }
    const total = this.active() || 1;
    return [...map.entries()]
      .map(([plan, count]) => ({ plan, count, pct: Math.round((count / total) * 100) }))
      .sort((a, b) => b.count - a.count);
  });

  readonly recentSubscriptions = computed(() =>
    [...this.subscriptions()]
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
      .slice(0, 6)
  );

  async ngOnInit(): Promise<void> {
    try { this.subscriptions.set(await this.svc.getSubscriptions()); }
    finally { this.loading.set(false); }
  }

  statusTone(s: string): 'success' | 'primary' | 'warning' | 'neutral' {
    if (s === 'Active') return 'success';
    if (s === 'Trial') return 'primary';
    if (s === 'Cancelled') return 'warning';
    return 'neutral';
  }

  initials(name: string): string {
    return name.split(' ').map(p => p[0]).join('').slice(0, 2).toUpperCase();
  }
}
