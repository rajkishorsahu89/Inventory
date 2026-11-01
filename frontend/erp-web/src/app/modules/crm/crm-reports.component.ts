import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Lead, LeadService } from './leads/lead.service';
import { Opportunity, OpportunityService } from './opportunities/opportunity.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

const MONTH_SHORT = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

function last6Months(): { year: number; month: number; label: string }[] {
  const result = [];
  const d = new Date();
  for (let i = 5; i >= 0; i--) {
    const m = new Date(d.getFullYear(), d.getMonth() - i, 1);
    result.push({ year: m.getFullYear(), month: m.getMonth() + 1, label: `${MONTH_SHORT[m.getMonth()]} ${String(m.getFullYear()).slice(2)}` });
  }
  return result;
}

const STAGE_ORDER = ['Qualification', 'Proposal', 'Negotiation', 'Won', 'Lost'];
const STAGE_COLORS: Record<string, string> = {
  Qualification: '#4f46e5',
  Proposal: '#0ea5e9',
  Negotiation: '#d97706',
  Won: '#16a34a',
  Lost: '#ef4444',
};

const STAGE_WIN_PROB: Record<string, number> = {
  Qualification: 25,
  Proposal: 50,
  Negotiation: 75,
  Won: 100,
  Lost: 0,
};

@Component({
  selector: 'app-crm-reports',
  standalone: true,
  imports: [
    CurrencyPipe, BaseChartDirective,
    AiReportPanelComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent,
    OrgCurrencyPipe],
  templateUrl: './crm-reports.component.html',
})
export class CrmReportsComponent implements OnInit {
  private readonly leadService = inject(LeadService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly opportunityService = inject(OpportunityService);
  protected readonly aiFeature = inject(AiFeatureService);

  protected readonly Math = Math;

  loading = signal(true);
  showAiPanel = signal(false);
  activeTab = signal<'pipeline' | 'forecast'>('pipeline');
  leads = signal<Lead[]>([]);
  opportunities = signal<Opportunity[]>([]);

  // ── Lead KPIs ────────────────────────────────────────────────────────────
  readonly totalLeads = computed(() => this.leads().length);
  readonly convertedLeads = computed(() => this.leads().filter(l => l.status === 'Converted').length);
  readonly conversionRate = computed(() =>
    this.totalLeads() === 0 ? '0%' : `${Math.round((this.convertedLeads() / this.totalLeads()) * 100)}%`);

  // ── Opportunity KPIs ─────────────────────────────────────────────────────
  readonly openOpps = computed(() => this.opportunities().filter(o => o.stage !== 'Won' && o.stage !== 'Lost'));
  readonly wonOpps = computed(() => this.opportunities().filter(o => o.stage === 'Won'));
  readonly totalPipelineValue = computed(() => this.openOpps().reduce((s, o) => s + o.estimatedValue, 0));
  readonly totalWonValue = computed(() => this.wonOpps().reduce((s, o) => s + o.estimatedValue, 0));
  readonly avgDealSize = computed(() =>
    this.openOpps().length === 0 ? 0 : Math.round(this.totalPipelineValue() / this.openOpps().length));
  readonly winRate = computed(() => {
    const closed = this.opportunities().filter(o => o.stage === 'Won' || o.stage === 'Lost').length;
    return closed === 0 ? '—' : `${Math.round((this.wonOpps().length / closed) * 100)}%`;
  });

  // ── Stage pipeline chart ─────────────────────────────────────────────────
  readonly stageBreakdown = computed(() => {
    const map = new Map<string, { count: number; value: number }>();
    for (const o of this.opportunities()) {
      const s = o.stage;
      const cur = map.get(s) ?? { count: 0, value: 0 };
      map.set(s, { count: cur.count + 1, value: cur.value + o.estimatedValue });
    }
    return STAGE_ORDER.filter(s => map.has(s)).map(s => ({ stage: s, ...map.get(s)! }));
  });

  readonly funnelData = computed(() =>
    STAGE_ORDER.map(stage => ({
      stage,
      count: this.opportunities().filter(o => o.stage === stage).length,
    }))
  );

  readonly pipelineChartData = computed<ChartData<'bar'>>(() => ({
    labels: this.stageBreakdown().map(s => s.stage),
    datasets: [{
      label: 'Opportunities',
      data: this.stageBreakdown().map(s => s.count),
      backgroundColor: this.stageBreakdown().map(s => STAGE_COLORS[s.stage] ?? '#64748b'),
      borderRadius: 5,
      maxBarThickness: 44,
    }],
  }));

  // ── Lead source donut ────────────────────────────────────────────────────
  readonly sourceBreakdown = computed(() => {
    const map = new Map<string, number>();
    for (const l of this.leads()) map.set(l.source, (map.get(l.source) ?? 0) + 1);
    return [...map.entries()].sort((a, b) => b[1] - a[1]);
  });

  readonly sourceChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: this.sourceBreakdown().map(([s]) => s),
    datasets: [{
      data: this.sourceBreakdown().map(([, c]) => c),
      backgroundColor: ['#4f46e5', '#10b981', '#d97706', '#0ea5e9', '#8b5cf6'],
      borderWidth: 2,
      borderColor: 'transparent',
    }],
  }));

  // ── Monthly opps created ─────────────────────────────────────────────────
  readonly months = last6Months();

  readonly monthlyOpps = computed(() =>
    this.months.map(m => this.opportunities().filter(o => {
      const d = new Date(o.createdAt);
      return d.getFullYear() === m.year && d.getMonth() + 1 === m.month;
    }).length)
  );

  readonly monthlyOppChartData = computed<ChartData<'bar'>>(() => ({
    labels: this.months.map(m => m.label),
    datasets: [{
      label: 'Opportunities created',
      data: this.monthlyOpps(),
      backgroundColor: '#4f46e5',
      borderRadius: 5,
      maxBarThickness: 36,
    }],
  }));

  readonly pipelineValueLabel = computed(() => this.orgCurrency.abbr(this.totalPipelineValue()));
  readonly wonValueLabel = computed(() => this.orgCurrency.abbr(this.totalWonValue()));
  readonly avgDealLabel = computed(() => this.orgCurrency.abbr(this.avgDealSize()));

  // ── Deal Forecasting ─────────────────────────────────────────────────────
  readonly weightedPipelineValue = computed(() =>
    this.opportunities().reduce((sum, o) =>
      sum + o.estimatedValue * ((STAGE_WIN_PROB[o.stage] ?? 0) / 100), 0));

  readonly forecastByMonth = computed(() =>
    this.months.map((m) => {
      const opps = this.opportunities().filter((o) => {
        if (!o.expectedCloseDate) return false;
        const d = new Date(o.expectedCloseDate);
        return d.getFullYear() === m.year && d.getMonth() + 1 === m.month;
      });
      return {
        label: m.label,
        total: opps.reduce((s, o) => s + o.estimatedValue, 0),
        weighted: opps.reduce((s, o) => s + o.estimatedValue * ((STAGE_WIN_PROB[o.stage] ?? 0) / 100), 0),
        count: opps.length,
      };
    }),
  );

  readonly forecastChartData = computed<ChartData<'bar'>>(() => ({
    labels: this.forecastByMonth().map((m) => m.label),
    datasets: [
      {
        label: 'Expected value',
        data: this.forecastByMonth().map((m) => m.total),
        backgroundColor: '#4f46e520',
        borderColor: '#4f46e5',
        borderWidth: 1.5,
        borderRadius: 5,
        maxBarThickness: 28,
      },
      {
        label: 'Weighted forecast',
        data: this.forecastByMonth().map((m) => m.weighted),
        backgroundColor: '#16a34a',
        borderRadius: 5,
        maxBarThickness: 28,
      },
    ],
  }));

  readonly weightedPipelineLabel = computed(() => this.orgCurrency.abbr(this.weightedPipelineValue()));
  readonly forecastCoverageLabel = computed(() => {
    const total = this.totalPipelineValue();
    return total === 0 ? '—' : `${Math.round((this.weightedPipelineValue() / total) * 100)}%`;
  });

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false } },
      y: { ticks: { precision: 0, stepSize: 1 }, grid: { color: 'rgba(148,152,176,0.15)' } },
    },
  };

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 12, padding: 14, font: { size: 11 } } } },
  };

  async ngOnInit(): Promise<void> {
    try {
      const [leads, opps] = await Promise.all([
        this.leadService.getAll(),
        this.opportunityService.getAll(),
      ]);
      this.leads.set(leads);
      this.opportunities.set(opps);
    } finally {
      this.loading.set(false);
    }
  }
}
