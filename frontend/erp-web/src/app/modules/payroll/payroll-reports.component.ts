import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { PayrollRunService, PayrollRunSummary } from './runs/payroll-run.service';

const MONTH_SHORT = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const CHART_COLORS = ['#4f46e5', '#16a34a', '#d97706', '#0ea5e9', '#7c3aed', '#db2777'];

const STATUS_TONES: Record<string, BadgeTone> = {
  Completed: 'success', Approved: 'success',
  Draft: 'neutral', Pending: 'warning',
  Reversed: 'danger', Discarded: 'danger',
};

function formatInr(n: number): string {
  if (n >= 10_000_000) return `₹${(n / 10_000_000).toFixed(2)}Cr`;
  if (n >= 100_000) return `₹${(n / 100_000).toFixed(1)}L`;
  if (n >= 1_000) return `₹${(n / 1_000).toFixed(0)}K`;
  return `₹${n.toFixed(0)}`;
}

@Component({
  selector: 'app-payroll-reports',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, DecimalPipe, BaseChartDirective,
    AiReportPanelComponent, BadgeComponent, ButtonComponent, CardComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './payroll-reports.component.html',
})
export class PayrollReportsComponent implements OnInit {
  private readonly runService = inject(PayrollRunService);
  readonly aiFeature = inject(AiFeatureService);

  loading = signal(true);
  runs = signal<PayrollRunSummary[]>([]);
  activeTab = signal<'overview' | 'history'>('overview');
  showAiPanel = signal(false);

  readonly completedRuns = computed(() =>
    this.runs()
      .filter(r => r.status === 'Completed' || r.status === 'Approved')
      .sort((a, b) => a.payPeriodYear !== b.payPeriodYear
        ? a.payPeriodYear - b.payPeriodYear
        : a.payPeriodMonth - b.payPeriodMonth)
  );

  readonly totalRuns = computed(() => this.completedRuns().length);
  readonly totalNetPay = computed(() => this.completedRuns().reduce((s, r) => s + r.totalNetPay, 0));
  readonly totalEmployeeMonths = computed(() => this.completedRuns().reduce((s, r) => s + r.employeeCount, 0));
  readonly avgNetPayPerRun = computed(() =>
    this.totalRuns() === 0 ? 0 : Math.round(this.totalNetPay() / this.totalRuns()));
  readonly avgEmployeesPerRun = computed(() =>
    this.totalRuns() === 0 ? 0 : Math.round(this.totalEmployeeMonths() / this.totalRuns()));

  readonly totalNetPayLabel = computed(() => formatInr(this.totalNetPay()));
  readonly avgNetPayLabel = computed(() => formatInr(this.avgNetPayPerRun()));

  // Monthly trend — last 12 months of completed runs
  readonly monthlyTrendData = computed((): ChartData<'bar'> => {
    const months: string[] = [];
    const values: number[] = [];
    const employees: number[] = [];

    const byKey = new Map<string, { pay: number; emp: number }>();
    for (const r of this.completedRuns()) {
      const key = `${r.payPeriodYear}-${String(r.payPeriodMonth).padStart(2, '0')}`;
      const existing = byKey.get(key) ?? { pay: 0, emp: 0 };
      byKey.set(key, { pay: existing.pay + r.totalNetPay, emp: Math.max(existing.emp, r.employeeCount) });
    }

    const sorted = [...byKey.entries()].sort(([a], [b]) => a.localeCompare(b)).slice(-12);
    for (const [key, { pay, emp }] of sorted) {
      const [y, m] = key.split('-');
      months.push(`${MONTH_SHORT[parseInt(m) - 1]} ${y}`);
      values.push(pay);
      employees.push(emp);
    }

    return {
      labels: months,
      datasets: [
        { label: 'Net Pay', data: values, backgroundColor: '#4f46e5', borderRadius: 4 },
        { label: 'Employees', data: employees, backgroundColor: '#16a34a', borderRadius: 4, yAxisID: 'y1' },
      ],
    };
  });

  readonly trendChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: true, position: 'top' } },
    scales: {
      y: { beginAtZero: true, ticks: { callback: (v) => formatInr(Number(v)) } },
      y1: { beginAtZero: true, position: 'right', grid: { drawOnChartArea: false } },
    },
  };

  // Run type breakdown
  readonly runTypeBreakdown = computed(() => {
    const m = new Map<string, { count: number; total: number }>();
    for (const r of this.completedRuns()) {
      const existing = m.get(r.runType) ?? { count: 0, total: 0 };
      m.set(r.runType, { count: existing.count + 1, total: existing.total + r.totalNetPay });
    }
    return [...m.entries()].map(([type, { count, total }]) => ({ type, count, total }))
      .sort((a, b) => b.total - a.total);
  });

  readonly maxTypeTotal = computed(() =>
    Math.max(1, ...this.runTypeBreakdown().map(t => t.total)));

  // Status counts (all runs, not just completed)
  readonly statusBreakdown = computed(() => {
    const m = new Map<string, number>();
    for (const r of this.runs()) {
      m.set(r.status, (m.get(r.status) ?? 0) + 1);
    }
    return [...m.entries()].map(([status, count]) => ({ status, count }))
      .sort((a, b) => b.count - a.count);
  });

  // History tab — all runs sorted newest first
  readonly sortedRuns = computed(() =>
    [...this.runs()].sort((a, b) => {
      if (a.payPeriodYear !== b.payPeriodYear) return b.payPeriodYear - a.payPeriodYear;
      return b.payPeriodMonth - a.payPeriodMonth;
    })
  );

  async ngOnInit() {
    try {
      this.runs.set(await this.runService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  tone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  monthLabel(month: number, year: number): string {
    return `${MONTH_SHORT[month - 1]} ${year}`;
  }
}
