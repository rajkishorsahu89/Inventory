import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { ProfitLossDto, PosService } from './pos.service';

@Component({
  selector: 'app-pos-profit-loss',
  standalone: true,
  imports: [DecimalPipe, FormsModule, BaseChartDirective, CardComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, ButtonComponent, InputComponent,
    OrgCurrencyPipe],
  template: `
<div class="space-y-6">
  <app-page-header title="Profit & Loss" subtitle="Revenue and returns summary by date range">
    <div class="flex items-center gap-2 flex-wrap">
      <app-input type="date" [ngModel]="from" (ngModelChange)="from = $event" />
      <span class="text-[12px] text-fg-muted shrink-0">to</span>
      <app-input type="date" [ngModel]="to" (ngModelChange)="to = $event" />
      <app-button variant="primary" (click)="load()">Apply</app-button>
    </div>
  </app-page-header>

  @if (loading()) {
    <app-skeleton [rows]="4" />
  } @else if (data()) {
    <div class="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-5">
      <app-stat-card label="Gross Revenue"   [value]="orgCurrency.abbr(data()!.grossRevenue)"   icon="banknote"  tone="success" />
      <app-stat-card label="Returns"         [value]="orgCurrency.abbr(data()!.returns)"         icon="arrow-left" tone="warning" />
      <app-stat-card label="Net Revenue"     [value]="orgCurrency.abbr(data()!.netRevenue)"      icon="bar-chart" tone="primary" />
      <app-stat-card label="Tax Collected"   [value]="orgCurrency.abbr(data()!.taxCollected)"    icon="percent" />
      <app-stat-card label="Discounts Given" [value]="orgCurrency.abbr(data()!.discountsGiven)"  icon="tag" />
    </div>

    <!-- Revenue Trend chart -->
    @if (data()!.revenueByDay.length > 0) {
      <app-card>
        <div class="p-5">
          <div class="flex items-center justify-between mb-5 flex-wrap gap-3">
            <div>
              <h3 class="font-semibold text-[15px] text-fg">Revenue Trend</h3>
              <p class="text-[11px] text-fg-muted mt-0.5">{{ data()!.revenueByDay.length }} data points · hover for details</p>
            </div>
            <div class="flex overflow-hidden rounded-[5px] border border-border bg-surface shadow-[var(--shadow-xs)]">
              <button type="button"
                class="px-3.5 py-1.5 text-[12px] font-semibold transition-colors"
                [class]="chartView() === 'daily' ? 'bg-primary text-white' : 'text-fg-muted hover:text-fg hover:bg-surface-hover'"
                (click)="chartView.set('daily')">Daily</button>
              <div class="w-px bg-border self-stretch"></div>
              <button type="button"
                class="px-3.5 py-1.5 text-[12px] font-semibold transition-colors"
                [class]="chartView() === 'weekly' ? 'bg-primary text-white' : 'text-fg-muted hover:text-fg hover:bg-surface-hover'"
                (click)="chartView.set('weekly')">Weekly</button>
            </div>
          </div>
          <div class="h-64">
            <canvas baseChart
              [data]="trendChartData()"
              [options]="lineOptions"
              type="line">
            </canvas>
          </div>
        </div>
      </app-card>

      <!-- Weekly bar chart (only when multiple weeks) -->
      @if (weeklyGroups().length > 1) {
        <app-card>
          <div class="p-5">
            <div class="mb-5">
              <h3 class="font-semibold text-[15px] text-fg">Week-over-Week Revenue</h3>
              <p class="text-[11px] text-fg-muted mt-0.5">{{ weeklyGroups().length }} weeks · gross revenue comparison</p>
            </div>
            <div class="h-52">
              <canvas baseChart
                [data]="weeklyBarChartData()"
                [options]="barOptions"
                type="bar">
              </canvas>
            </div>
          </div>
        </app-card>
      }
    }

    <!-- P&L Summary -->
    <app-card>
      <div class="p-5">
        <h3 class="font-semibold text-[15px] text-fg mb-4">P&L Summary</h3>
        <div class="space-y-1 text-sm">
          <div class="flex justify-between items-center py-2.5 border-b border-border">
            <span class="text-fg-muted">Gross Revenue</span>
            <span class="font-mono font-semibold text-fg">{{ data()!.grossRevenue | orgCurrency:'1.2-2' }}</span>
          </div>
          <div class="flex justify-between items-center py-2.5 border-b border-border">
            <span class="text-fg-muted">Less: Returns</span>
            <span class="font-mono font-semibold text-danger">−{{ data()!.returns | orgCurrency:'1.2-2' }}</span>
          </div>
          <div class="flex justify-between items-center py-2.5 border-b-2 border-border font-semibold text-[15px]">
            <span class="text-fg">Net Revenue</span>
            <span class="font-mono text-fg">{{ data()!.netRevenue | orgCurrency:'1.2-2' }}</span>
          </div>
          <div class="flex justify-between items-center py-2.5 border-b border-border">
            <span class="text-fg-muted">Tax Collected</span>
            <span class="font-mono text-fg">{{ data()!.taxCollected | orgCurrency:'1.2-2' }}</span>
          </div>
          <div class="flex justify-between items-center py-2.5">
            <span class="text-fg-muted">Discounts Given</span>
            <span class="font-mono text-warning">{{ data()!.discountsGiven | orgCurrency:'1.2-2' }}</span>
          </div>
        </div>
      </div>
    </app-card>
  }
</div>
  `,
})
export class PosProfitLossComponent implements OnInit {
  private readonly posService = inject(PosService);
  readonly orgCurrency = inject(OrgCurrencyService);

  from = new Date(Date.now() - 29 * 86400_000).toISOString().slice(0, 10);
  to = new Date().toISOString().slice(0, 10);
  loading = signal(true);
  data = signal<ProfitLossDto | null>(null);
  chartView = signal<'daily' | 'weekly'>('daily');

  weeklyGroups = computed(() => {
    const days = this.data()?.revenueByDay ?? [];
    const map = new Map<string, { label: string; amount: number }>();
    for (const d of days) {
      // Parse label as ISO date, fall back gracefully
      const date = new Date((d.label.includes('T') ? d.label : d.label + 'T00:00:00'));
      if (isNaN(date.getTime())) { map.set(d.label, { label: d.label, amount: (map.get(d.label)?.amount ?? 0) + d.amount }); continue; }
      const day = date.getDay();
      const diff = day === 0 ? -6 : 1 - day;
      const ws = new Date(date); ws.setDate(date.getDate() + diff);
      const we = new Date(ws); we.setDate(ws.getDate() + 6);
      const key = ws.toISOString().slice(0, 10);
      const label = `${ws.getDate()}/${ws.getMonth() + 1}–${we.getDate()}/${we.getMonth() + 1}`;
      const existing = map.get(key);
      if (existing) existing.amount += d.amount;
      else map.set(key, { label, amount: d.amount });
    }
    return Array.from(map.values());
  });

  trendChartData = computed<ChartData<'line'>>(() => {
    const d = this.data();
    if (!d) return { labels: [], datasets: [] };
    const points = this.chartView() === 'daily'
      ? d.revenueByDay.map(r => ({ label: this.shortDate(r.label), amount: r.amount }))
      : this.weeklyGroups();
    const sparse = points.length > 40;
    return {
      labels: points.map(p => p.label),
      datasets: [
        {
          label: 'Gross Revenue',
          data: points.map(p => p.amount),
          fill: true,
          tension: 0.35,
          borderColor: '#4f46e5',
          backgroundColor: 'rgba(79,70,229,0.08)',
          borderWidth: 2,
          pointRadius: sparse ? 0 : 3,
          pointHoverRadius: 5,
          pointBackgroundColor: '#4f46e5',
        },
      ],
    };
  });

  weeklyBarChartData = computed<ChartData<'bar'>>(() => {
    const groups = this.weeklyGroups();
    return {
      labels: groups.map(g => g.label),
      datasets: [
        {
          label: 'Revenue',
          data: groups.map(g => g.amount),
          backgroundColor: '#4f46e5',
          hoverBackgroundColor: '#6366f1',
          borderRadius: 5,
          maxBarThickness: 48,
        },
      ],
    };
  });

  readonly lineOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    interaction: { mode: 'index', intersect: false },
    plugins: {
      legend: { display: false },
      tooltip: {
        callbacks: {
          label: ctx => ` ${this.orgCurrency.symbol()}${Number(ctx.parsed.y).toLocaleString('en-IN', { maximumFractionDigits: 0 })}`,
        },
      },
    },
    scales: {
      x: {
        grid: { display: false },
        ticks: { font: { size: 11 }, color: '#9ca3af', maxRotation: 40, autoSkip: true, maxTicksLimit: 12 },
      },
      y: {
        grid: { color: 'rgba(148,152,176,0.15)' },
        border: { display: false },
        ticks: {
          font: { size: 11 },
          color: '#9ca3af',
          callback: v => `${this.orgCurrency.symbol()}${Number(v) >= 100000 ? (Number(v) / 100000).toFixed(1) + 'L' : Number(v) >= 1000 ? (Number(v) / 1000).toFixed(0) + 'K' : v}`,
        },
      },
    },
  };

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      tooltip: {
        callbacks: {
          label: ctx => ` ${this.orgCurrency.symbol()}${Number(ctx.parsed.y).toLocaleString('en-IN', { maximumFractionDigits: 0 })}`,
        },
      },
    },
    scales: {
      x: {
        grid: { display: false },
        ticks: { font: { size: 11 }, color: '#9ca3af' },
      },
      y: {
        grid: { color: 'rgba(148,152,176,0.15)' },
        border: { display: false },
        ticks: {
          font: { size: 11 },
          color: '#9ca3af',
          callback: v => `${this.orgCurrency.symbol()}${Number(v) >= 100000 ? (Number(v) / 100000).toFixed(1) + 'L' : Number(v) >= 1000 ? (Number(v) / 1000).toFixed(0) + 'K' : v}`,
        },
      },
    },
  };

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    try {
      this.data.set(await this.posService.getProfitLoss(this.from, this.to));
    } catch {
      this.data.set(null);
    } finally {
      this.loading.set(false);
    }
  }

  shortDate(label: string): string {
    if (/^\d{4}-\d{2}-\d{2}$/.test(label)) {
      const d = new Date(label + 'T00:00:00');
      return `${d.getDate()}/${d.getMonth() + 1}`;
    }
    return label;
  }

  fmt(n: number): string {
    if (n >= 10_000_000) return `${(n / 10_000_000).toFixed(2)}Cr`;
    if (n >= 100_000) return `${(n / 100_000).toFixed(1)}L`;
    if (n >= 1_000) return `${(n / 1_000).toFixed(1)}K`;
    return n.toFixed(0);
  }
}
