import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe, NgClass } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { ToastService } from '../../core/toast/toast.service';
import { SubscriptionsService, Subscription } from './subscriptions.service';
import { AiSummarizeButtonComponent } from '../../shared/components/ai-summarize-button.component';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { IconComponent } from '../../shared/components/icon.component';

@Component({
  selector: 'app-subscriptions-reports',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, NgClass, RouterLink,
    AiSummarizeButtonComponent, AiReportPanelComponent,
    PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent,
    StatCardComponent, IconComponent],
  templateUrl: './subscriptions-reports.component.html',
})
export class SubscriptionsReportsComponent implements OnInit {
  private svc = inject(SubscriptionsService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private toast = inject(ToastService);

  private readonly aiFeature = inject(AiFeatureService);
  readonly aiEnabled = computed(() => this.aiFeature.isModuleEnabled('subscriptions'));

  subs = signal<Subscription[]>([]);
  loading = signal(true);
  showAiPanel = signal(false);
  generatingRevenue = signal(false);

  // ── Core KPIs ──────────────────────────────────────────────────────────────
  readonly active = computed(() => this.subs().filter(s => s.status === 'Active').length);
  readonly trial = computed(() => this.subs().filter(s => s.status === 'Trial').length);
  readonly cancelled = computed(() => this.subs().filter(s => s.status === 'Cancelled').length);
  readonly paused = computed(() => this.subs().filter(s => s.status === 'Paused').length);
  readonly total = computed(() => this.subs().length);

  readonly mrr = computed(() =>
    this.subs().filter(s => s.status === 'Active' && s.billingCycle === 'Monthly')
      .reduce((sum, s) => sum + s.price, 0)
  );
  readonly arr = computed(() =>
    this.subs().filter(s => s.status === 'Active').reduce((sum, s) => {
      if (s.billingCycle === 'Annual') return sum + s.price;
      if (s.billingCycle === 'Quarterly') return sum + s.price * 4;
      return sum + s.price * 12;
    }, 0)
  );

  readonly churnRate = computed(() => {
    const denom = this.active() + this.cancelled();
    return denom === 0 ? 0 : Math.round((this.cancelled() / denom) * 100);
  });

  // New subs in the last 30 days
  readonly newThisMonth = computed(() => {
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() - 30);
    return this.subs().filter(s => new Date(s.createdAt) >= cutoff).length;
  });
  readonly newLastMonth = computed(() => {
    const from = new Date();
    from.setDate(from.getDate() - 60);
    const to = new Date();
    to.setDate(to.getDate() - 30);
    return this.subs().filter(s => {
      const d = new Date(s.createdAt);
      return d >= from && d < to;
    }).length;
  });
  readonly growthPct = computed(() => {
    const prev = this.newLastMonth();
    if (prev === 0) return this.newThisMonth() > 0 ? 100 : 0;
    return Math.round(((this.newThisMonth() - prev) / prev) * 100);
  });

  // ── Revenue by plan ────────────────────────────────────────────────────────
  readonly revenueByPlan = computed(() => {
    const map = new Map<string, { count: number; mrr: number; arr: number }>();
    for (const s of this.subs().filter(s => s.status === 'Active')) {
      const entry = map.get(s.planName) ?? { count: 0, mrr: 0, arr: 0 };
      entry.count++;
      if (s.billingCycle === 'Monthly') entry.mrr += s.price;
      const annualised = s.billingCycle === 'Annual' ? s.price
        : s.billingCycle === 'Quarterly' ? s.price * 4 : s.price * 12;
      entry.arr += annualised;
      map.set(s.planName, entry);
    }
    const totalArr = this.arr() || 1;
    return [...map.entries()]
      .map(([plan, d]) => ({ plan, ...d, pct: Math.round((d.arr / totalArr) * 100) }))
      .sort((a, b) => b.arr - a.arr);
  });
  readonly revenueByPlanMax = computed(() => Math.max(...this.revenueByPlan().map(p => p.arr), 1));

  // ── Billing cycle breakdown ────────────────────────────────────────────────
  readonly billingCycleSplit = computed(() => {
    const active = this.subs().filter(s => s.status === 'Active');
    const total = active.length || 1;
    const cycles = [
      { label: 'Monthly', color: 'bg-primary' },
      { label: 'Quarterly', color: 'bg-warning' },
      { label: 'Annual', color: 'bg-success' },
    ];
    return cycles.map(c => ({
      ...c,
      count: active.filter(s => s.billingCycle === c.label).length,
      pct: Math.round((active.filter(s => s.billingCycle === c.label).length / total) * 100),
    })).filter(c => c.count > 0);
  });

  // ── Subscriber growth trend (last 6 months) ────────────────────────────────
  readonly growthTrend = computed(() => {
    const now = new Date();
    return Array.from({ length: 6 }, (_, i) => {
      const d = new Date(now.getFullYear(), now.getMonth() - (5 - i), 1);
      const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
      const newSubs = this.subs().filter(s => s.createdAt.startsWith(key)).length;
      const churned = this.subs().filter(s => s.cancelledAt?.startsWith(key)).length;
      return { label: d.toLocaleDateString('en-US', { month: 'short' }), newSubs, churned };
    });
  });
  readonly growthTrendMax = computed(() =>
    Math.max(...this.growthTrend().flatMap(m => [m.newSubs, m.churned]), 1)
  );

  // ── MRR trend (last 6 months) ──────────────────────────────────────────────
  readonly mrrTrend = computed(() => {
    const now = new Date();
    return Array.from({ length: 6 }, (_, i) => {
      const d = new Date(now.getFullYear(), now.getMonth() - (5 - i), 1);
      const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
      const mrr = this.subs()
        .filter(s => s.status === 'Active' && s.billingCycle === 'Monthly' && s.createdAt.startsWith(key))
        .reduce((sum, s) => sum + s.price, 0);
      return { label: d.toLocaleDateString('en-US', { month: 'short' }), mrr };
    });
  });
  readonly mrrTrendMax = computed(() => Math.max(...this.mrrTrend().map(m => m.mrr), 1));

  // ── Trials expiring soon (next 7 days) ─────────────────────────────────────
  readonly expiringTrials = computed(() => {
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() + 7);
    return this.subs()
      .filter(s => s.status === 'Trial' && s.trialEndsAt && new Date(s.trialEndsAt) <= cutoff)
      .sort((a, b) => a.trialEndsAt!.localeCompare(b.trialEndsAt!));
  });

  // ── AI context ─────────────────────────────────────────────────────────────
  readonly aiContext = computed(() => ({
    totalSubscriptions: this.total(),
    active: this.active(),
    trial: this.trial(),
    cancelled: this.cancelled(),
    paused: this.paused(),
    mrr: this.mrr(),
    arr: this.arr(),
    churnRate: this.churnRate(),
    newThisMonth: this.newThisMonth(),
    growthPct: this.growthPct(),
    revenueByPlan: this.revenueByPlan().map(p => ({ plan: p.plan, subscribers: p.count, arr: p.arr, pct: p.pct })),
    billingCycleSplit: this.billingCycleSplit().map(c => ({ cycle: c.label, count: c.count, pct: c.pct })),
    expiringTrials: this.expiringTrials().length,
  }));

  readonly Math = Math;

  formatCurrency(v: number): string {
    if (v >= 1_00_00_000) return this.orgCurrency.symbol() + (v / 1_00_00_000).toFixed(1) + ' Cr';
    if (v >= 1_00_000) return this.orgCurrency.symbol() + (v / 1_00_000).toFixed(1) + 'L';
    if (v >= 1_000) return this.orgCurrency.symbol() + (v / 1_000).toFixed(0) + 'K';
    return this.orgCurrency.symbol() + v.toLocaleString();
  }

  async ngOnInit(): Promise<void> {
    try { this.subs.set(await this.svc.getSubscriptions()); }
    finally { this.loading.set(false); }
  }

  async generateRevenue() {
    this.generatingRevenue.set(true);
    try {
      await this.svc.generateRevenueEntries();
      this.toast.success('Revenue entries generated for all active subscriptions.');
    } catch {
      this.toast.error('Failed to generate revenue entries.');
    } finally {
      this.generatingRevenue.set(false);
    }
  }
}
