import { DatePipe, NgClass } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { AiSummarizeButtonComponent } from '../../shared/components/ai-summarize-button.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { ContractSummary, ContractTemplate, ContractsService } from './contracts.service';

@Component({
  selector: 'app-contracts-reports',
  standalone: true,
  imports: [
    DatePipe, NgClass, RouterLink,
    AiReportPanelComponent, AiSummarizeButtonComponent, ButtonComponent,
    BadgeComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
    OrgCurrencyPipe,
  ],
  templateUrl: './contracts-reports.component.html',
})
export class ContractsReportsComponent implements OnInit {
  private readonly svc = inject(ContractsService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly aiFeature = inject(AiFeatureService);
  readonly aiEnabled = computed(() => this.aiFeature.isModuleEnabled('contracts'));
  showAiPanel = signal(false);

  loading = signal(true);
  contracts = signal<ContractSummary[]>([]);
  templates = signal<ContractTemplate[]>([]);

  // ── KPIs ─────────────────────────────────────────────────────────────────

  readonly totalValue = computed(() => this.contracts().reduce((s, c) => s + c.value, 0));
  readonly activeValue = computed(() =>
    this.contracts().filter((c) => c.status === 'Active').reduce((s, c) => s + c.value, 0),
  );
  readonly avgContractValue = computed(() => {
    const all = this.contracts();
    return all.length === 0 ? 0 : Math.round(this.totalValue() / all.length);
  });

  readonly expiringSoon = computed(() => {
    const today = new Date(); today.setHours(0, 0, 0, 0);
    const limit = new Date(today); limit.setDate(limit.getDate() + 30);
    return this.contracts().filter((c) => {
      if (!c.endDate || c.status !== 'Active') return false;
      const d = new Date(c.endDate);
      return d >= today && d <= limit;
    });
  });

  readonly expiringIn90 = computed(() => {
    const today = new Date(); today.setHours(0, 0, 0, 0);
    const limit = new Date(today); limit.setDate(limit.getDate() + 90);
    return this.contracts().filter((c) => {
      if (!c.endDate || c.status !== 'Active') return false;
      const d = new Date(c.endDate);
      return d >= today && d <= limit;
    });
  });

  // ── Status breakdown ──────────────────────────────────────────────────────

  readonly statusBreakdown = computed(() => {
    const statuses = ['Active', 'Draft', 'Expired', 'Terminated'];
    const total = this.contracts().length || 1;
    return statuses.map((status) => {
      const items = this.contracts().filter((c) => c.status === status);
      const value = items.reduce((s, c) => s + c.value, 0);
      return { status, count: items.length, value, pct: Math.round((items.length / total) * 100) };
    }).filter((r) => r.count > 0);
  });

  // ── Template usage ────────────────────────────────────────────────────────

  readonly templateUsage = computed(() => {
    const map = new Map<string, number>();
    for (const t of this.templates()) {
      map.set(t.name, 0);
    }
    return [...map.entries()]
      .map(([name, count]) => ({ name, count }))
      .sort((a, b) => b.count - a.count)
      .slice(0, 5);
  });

  // ── Renewal pipeline (expiring in 90 days, sorted by date) ───────────────

  readonly renewalPipeline = computed(() =>
    [...this.expiringIn90()].sort((a, b) =>
      (a.endDate ?? '').localeCompare(b.endDate ?? ''),
    ),
  );

  // ── Recently signed (last 30 days) ────────────────────────────────────────

  readonly recentlySigned = computed(() => {
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() - 30);
    const cutoffStr = cutoff.toISOString().slice(0, 10);
    return this.contracts()
      .filter((c) => c.isSigned && c.createdAt >= cutoffStr)
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt));
  });

  // ── Monthly trend (last 6 months, by createdAt) ───────────────────────────

  readonly monthlyNewContracts = computed(() => {
    const now = new Date();
    return Array.from({ length: 6 }, (_, i) => {
      const d = new Date(now.getFullYear(), now.getMonth() - (5 - i), 1);
      const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
      const label = d.toLocaleString('default', { month: 'short', year: '2-digit' });
      const items = this.contracts().filter((c) => c.createdAt.startsWith(key));
      return { label, count: items.length, value: items.reduce((s, c) => s + c.value, 0) };
    });
  });

  // ── AI context ────────────────────────────────────────────────────────────

  readonly aiContext = computed(() => ({
    total: this.contracts().length,
    totalValue: Math.round(this.totalValue()),
    activeValue: Math.round(this.activeValue()),
    avgValue: this.avgContractValue(),
    expiringSoon: this.expiringSoon().length,
    expiringIn90: this.expiringIn90().length,
    recentlySigned: this.recentlySigned().length,
    statusBreakdown: this.statusBreakdown().map((r) => ({
      status: r.status, count: r.count, value: Math.round(r.value),
    })),
    renewalPipeline: this.renewalPipeline().slice(0, 10).map((c) => ({
      title: c.title, party: c.partyName, endDate: c.endDate, value: c.value,
    })),
  }));

  // ── Helpers ───────────────────────────────────────────────────────────────

  daysUntil(dateStr: string | null): number {
    if (!dateStr) return 999;
    const today = new Date(); today.setHours(0, 0, 0, 0);
    return Math.ceil((new Date(dateStr).getTime() - today.getTime()) / 86400000);
  }

  expiryBadgeTone(dateStr: string | null): BadgeTone {
    const days = this.daysUntil(dateStr);
    if (days < 30) return 'danger';
    if (days < 60) return 'warning';
    return 'success';
  }

  statusTone(status: string): BadgeTone {
    if (status === 'Active') return 'success';
    if (status === 'Draft') return 'neutral';
    if (status === 'Expired') return 'warning';
    return 'danger';
  }

  statusBarColor(status: string): string {
    if (status === 'Active') return 'bg-success';
    if (status === 'Draft') return 'bg-fg-muted/40';
    if (status === 'Expired') return 'bg-warning';
    return 'bg-danger';
  }

  maxStatusCount = computed(() => Math.max(...this.statusBreakdown().map((r) => r.count), 1));

  async ngOnInit(): Promise<void> {
    const [contracts, templates] = await Promise.allSettled([
      this.svc.getAll(),
      this.svc.getAllTemplates(),
    ]);
    if (contracts.status === 'fulfilled') this.contracts.set(contracts.value);
    if (templates.status === 'fulfilled') this.templates.set(templates.value);
    this.loading.set(false);
  }
}
