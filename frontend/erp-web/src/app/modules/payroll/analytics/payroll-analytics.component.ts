import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { PayrollRunService, PayrollRunSummary } from '../runs/payroll-run.service';

const MONTH_SHORT = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

function formatInr(n: number): string {
  if (n >= 10_000_000) return `₹${(n / 10_000_000).toFixed(2)}Cr`;
  if (n >= 100_000) return `₹${(n / 100_000).toFixed(1)}L`;
  if (n >= 1_000) return `₹${(n / 1_000).toFixed(0)}K`;
  return `₹${n}`;
}

@Component({
  selector: 'app-payroll-analytics',
  standalone: true,
  imports: [
    CurrencyPipe, BaseChartDirective,
    CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './payroll-analytics.component.html',
})
export class PayrollAnalyticsComponent implements OnInit {
  private readonly payrollRunService = inject(PayrollRunService);

  loading = signal(true);
  runs = signal<PayrollRunSummary[]>([]);

  // Only completed runs carry meaningful financials
  readonly completedRuns = computed(() =>
    [...this.runs().filter(r => r.status === 'Completed')]
      .sort((a, b) => a.payPeriodYear !== b.payPeriodYear
        ? a.payPeriodYear - b.payPeriodYear
        : a.payPeriodMonth - b.payPeriodMonth)
  );

  readonly currentYear = new Date().getFullYear();
  readonly ytdRuns = computed(() => this.completedRuns().filter(r => r.payPeriodYear === this.currentYear));
  readonly totalYtd = computed(() => this.ytdRuns().reduce((s, r) => s + r.totalNetPay, 0));
  readonly runCount = computed(() => this.completedRuns().length);
  readonly avgPerRun = computed(() =>
    this.completedRuns().length === 0 ? 0 : Math.round(this.totalYtd() / (this.ytdRuns().length || 1)));
  readonly peakRun = computed(() =>
    this.completedRuns().reduce<PayrollRunSummary | null>((best, r) =>
      !best || r.totalNetPay > best.totalNetPay ? r : best, null));

  readonly totalYtdLabel = computed(() => formatInr(this.totalYtd()));
  readonly avgPerRunLabel = computed(() => formatInr(this.avgPerRun()));
  readonly peakLabel = computed(() => {
    const r = this.peakRun();
    return r ? `${MONTH_SHORT[r.payPeriodMonth - 1]} ${r.payPeriodYear}` : '—';
  });

  // Net pay trend — all completed runs
  readonly trendChartData = computed<ChartData<'bar'>>(() => {
    const runs = this.completedRuns().slice(-12);
    return {
      labels: runs.map(r => `${MONTH_SHORT[r.payPeriodMonth - 1]} ${String(r.payPeriodYear).slice(2)}`),
      datasets: [{
        label: 'Net Pay',
        data: runs.map(r => r.totalNetPay),
        backgroundColor: '#4f46e5',
        borderRadius: 5,
        maxBarThickness: 40,
      }],
    };
  });

  // Employee count trend
  readonly headcountChartData = computed<ChartData<'bar'>>(() => {
    const runs = this.completedRuns().slice(-12);
    return {
      labels: runs.map(r => `${MONTH_SHORT[r.payPeriodMonth - 1]} ${String(r.payPeriodYear).slice(2)}`),
      datasets: [{
        label: 'Employees paid',
        data: runs.map(r => r.employeeCount),
        backgroundColor: '#10b981',
        borderRadius: 5,
        maxBarThickness: 40,
      }],
    };
  });

  // Run type donut
  readonly runTypeBreakdown = computed(() => {
    const map = new Map<string, number>();
    for (const r of this.runs()) map.set(r.runType, (map.get(r.runType) ?? 0) + 1);
    return [...map.entries()].sort((a, b) => b[1] - a[1]);
  });

  readonly runTypeChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: this.runTypeBreakdown().map(([t]) => t.replace(/([A-Z])/g, ' $1').trim()),
    datasets: [{
      data: this.runTypeBreakdown().map(([, c]) => c),
      backgroundColor: ['#4f46e5', '#d97706', '#ef4444'],
      borderWidth: 2,
      borderColor: 'transparent',
    }],
  }));

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false } },
      y: { ticks: { precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' } },
    },
  };

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 12, padding: 14, font: { size: 11 } } } },
  };

  readonly formatInr = formatInr;

  async ngOnInit(): Promise<void> {
    try {
      this.runs.set(await this.payrollRunService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
