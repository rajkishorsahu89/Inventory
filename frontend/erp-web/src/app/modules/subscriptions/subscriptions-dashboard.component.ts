import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Subscription, SubscriptionsService, SubscriptionSupportTicket } from './subscriptions.service';

@Component({
  selector: 'app-subscriptions-dashboard',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './subscriptions-dashboard.component.html',
})
export class SubscriptionsDashboardComponent implements OnInit {
  private svc = inject(SubscriptionsService);
  subscriptions = signal<Subscription[]>([]);
  supportTickets = signal<SubscriptionSupportTicket[]>([]);
  loading = signal(true);

  readonly openTickets = computed(() => this.supportTickets().filter(t => t.status === 'Open').length);
  readonly inProgressTickets = computed(() => this.supportTickets().filter(t => t.status === 'InProgress').length);
  readonly resolvedToday = computed(() => {
    const today = new Date().toDateString();
    return this.supportTickets().filter(t => t.status === 'Resolved' && new Date(t.updatedAt).toDateString() === today).length;
  });
  readonly recentOpenTickets = computed(() =>
    this.supportTickets()
      .filter(t => t.status === 'Open' || t.status === 'InProgress')
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
      .slice(0, 6)
  );

  readonly active = computed(() => this.subscriptions().filter(s => s.status === 'Active').length);
  readonly trial = computed(() => this.subscriptions().filter(s => s.status === 'Trial').length);
  readonly cancelled = computed(() => this.subscriptions().filter(s => s.status === 'Cancelled').length);
  readonly mrr = computed(() =>
    this.subscriptions()
      .filter(s => s.status === 'Active' && s.billingCycle === 'Monthly')
      .reduce((sum, s) => sum + s.price, 0)
  );

  readonly arr = computed(() => {
    const active = this.subscriptions().filter(s => s.status === 'Active');
    return active.reduce((sum, s) => {
      if (s.billingCycle === 'Annual') return sum + s.price;
      if (s.billingCycle === 'Quarterly') return sum + s.price * 4;
      return sum + s.price * 12; // Monthly
    }, 0);
  });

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

  private static readonly STATUS_COLORS: Record<string, string> = {
    Active: '#22c55e', Trial: '#6366f1', Cancelled: '#ef4444', Paused: '#f59e0b',
  };

  readonly statusDistribution = computed(() => {
    const map = new Map<string, number>();
    for (const s of this.subscriptions()) map.set(s.status, (map.get(s.status) ?? 0) + 1);
    const total = this.subscriptions().length || 1;
    return [...map.entries()]
      .map(([status, count]) => ({
        status, count, pct: Math.round((count / total) * 100),
        color: SubscriptionsDashboardComponent.STATUS_COLORS[status] ?? '#94a3b8',
      }))
      .sort((a, b) => b.count - a.count);
  });

  readonly donutGradient = computed(() => {
    const dist = this.statusDistribution();
    let cur = 0;
    const stops = dist.map(d => { const s = `${d.color} ${cur}% ${cur + d.pct}%`; cur += d.pct; return s; });
    if (cur < 100) stops.push(`#e5e7eb ${cur}% 100%`);
    return `conic-gradient(${stops.join(', ')})`;
  });

  readonly billingCycleSplit = computed(() => {
    const active = this.subscriptions().filter(s => s.status === 'Active');
    const total = active.length || 1;
    const cycles = ['Monthly', 'Quarterly', 'Annual'];
    const colors = ['#6366f1', '#f59e0b', '#22c55e'];
    return cycles.map((cycle, i) => {
      const count = active.filter(s => s.billingCycle === cycle).length;
      return { label: cycle, count, pct: Math.round((count / total) * 100), color: colors[i] };
    }).filter(c => c.count > 0);
  });

  readonly mrrTrend = computed(() => {
    const now = new Date();
    return Array.from({ length: 6 }, (_, i) => {
      const d = new Date(now.getFullYear(), now.getMonth() - (5 - i), 1);
      const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
      const mrr = this.subscriptions()
        .filter(s => s.status === 'Active' && s.billingCycle === 'Monthly' && s.createdAt.startsWith(key))
        .reduce((sum, s) => sum + s.price, 0);
      return { label: d.toLocaleDateString('en-US', { month: 'short' }), mrr };
    });
  });

  readonly mrrMax = computed(() => Math.max(...this.mrrTrend().map(m => m.mrr), 1));

  formatInr(v: number): string {
    if (v >= 1_00_00_000) return '₹' + (v / 1_00_00_000).toFixed(1) + ' Cr';
    if (v >= 1_00_000) return '₹' + (v / 1_00_000).toFixed(1) + ' L';
    if (v >= 1_000) return '₹' + (v / 1_000).toFixed(0) + 'K';
    return '₹' + v.toLocaleString('en-IN');
  }

  async ngOnInit(): Promise<void> {
    try {
      const [subs, tickets] = await Promise.all([
        this.svc.getSubscriptions(),
        this.svc.getAllSupportTickets().catch(() => [] as SubscriptionSupportTicket[]),
      ]);
      this.subscriptions.set(subs);
      this.supportTickets.set(tickets);
    } finally { this.loading.set(false); }
  }

  ticketStatusTone(s: string): 'warning' | 'primary' | 'success' | 'neutral' {
    if (s === 'Open') return 'warning';
    if (s === 'InProgress') return 'primary';
    if (s === 'Resolved') return 'success';
    return 'neutral';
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
