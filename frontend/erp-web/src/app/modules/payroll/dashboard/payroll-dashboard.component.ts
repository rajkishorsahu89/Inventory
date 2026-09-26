import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Loan, LoanService } from '../loans/loan.service';
import { ReimbursementClaim, ReimbursementClaimService } from '../reimbursements/reimbursement-claim.service';
import { SalaryRevisionRequest, SalaryStructureService } from '../salary-structures/salary-structure.service';
import { PayrollRunDetail, PayrollRunService, PayrollRunSummary } from '../runs/payroll-run.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'warning',
  Completed: 'success',
  Reversed: 'danger',
  Discarded: 'neutral',
};

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

const CHART_PALETTE = ['#4f46e5', '#16a34a', '#d97706', '#7c3aed'];

@Component({
  selector: 'app-payroll-dashboard',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './payroll-dashboard.component.html',
})
export class PayrollDashboardComponent implements OnInit {
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly loanService = inject(LoanService);
  private readonly reimbursementClaimService = inject(ReimbursementClaimService);
  private readonly salaryStructureService = inject(SalaryStructureService);

  loading = signal(true);

  runs = signal<PayrollRunSummary[]>([]);
  latestRunDetail = signal<PayrollRunDetail | null>(null);
  pendingLoans = signal<Loan[]>([]);
  pendingReimbursements = signal<ReimbursementClaim[]>([]);
  pendingRevisions = signal<SalaryRevisionRequest[]>([]);

  latestRun = computed<PayrollRunSummary | null>(() => {
    const sorted = [...this.runs()].sort((a, b) => b.payPeriodYear - a.payPeriodYear || b.payPeriodMonth - a.payPeriodMonth);
    return sorted[0] ?? null;
  });

  draftRuns = computed(() => this.runs().filter((r) => r.status === 'Draft'));

  pfLiability = computed(() => {
    const items = this.latestRunDetail()?.items ?? [];
    return items.reduce((sum, i) => sum + i.pfEmployeeContribution + i.pfEmployerContribution, 0);
  });

  esiLiability = computed(() => {
    const items = this.latestRunDetail()?.items ?? [];
    return items.reduce((sum, i) => sum + i.esiEmployeeDeduction + i.esiEmployerContribution, 0);
  });

  taxLiability = computed(() => {
    const items = this.latestRunDetail()?.items ?? [];
    return items.reduce((sum, i) => sum + i.taxDeducted + i.professionalTaxDeducted, 0);
  });

  latestCompletedNetPay = computed(() => {
    const items = this.latestRunDetail()?.items ?? [];
    return items.reduce((sum, i) => sum + i.netPay, 0);
  });

  pendingApprovalCount = computed(
    () => this.pendingLoans().length + this.pendingReimbursements().length + this.pendingRevisions().length,
  );

  readonly hasRunHistory = computed(() => this.runs().filter((r) => r.status === 'Completed').length > 0);
  readonly hasCostBreakdown = computed(() => this.latestRunDetail() !== null);

  // Completed runs only — a Draft or Discarded run's totalNetPay isn't a real
  // paid amount yet, and charting it next to actually-paid months would make the
  // trend line lie about what was genuinely disbursed.
  readonly payrollTrendChartData = computed<ChartData<'bar'>>(() => {
    const runs = [...this.runs()]
      .filter((r) => r.status === 'Completed')
      .sort((a, b) => a.payPeriodYear - b.payPeriodYear || a.payPeriodMonth - b.payPeriodMonth)
      .slice(-6);
    return {
      labels: runs.map((r) => `${this.monthName(r.payPeriodMonth).slice(0, 3)} ${r.payPeriodYear}`),
      datasets: [{
        label: 'Net pay',
        data: runs.map((r) => r.totalNetPay),
        backgroundColor: CHART_PALETTE[0],
        borderRadius: 6,
        maxBarThickness: 36,
      }],
    };
  });

  readonly barChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      tooltip: { callbacks: { label: (ctx) => `₹${Number(ctx.parsed.y).toLocaleString('en-IN')}` } },
    },
    scales: {
      y: { ticks: { callback: (v) => `₹${(Number(v) / 1000).toLocaleString('en-IN')}k` }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
      x: { grid: { display: false } },
    },
  };

  // The latest completed run's disbursement split into what the employee actually
  // took home vs. the three liabilities withheld/matched alongside it — reuses the
  // exact same sums the stat cards above already compute, just visualized.
  readonly costBreakdownChartData = computed<ChartData<'doughnut'>>(() => {
    const labels = ['Net pay', 'PF', 'ESI', 'Tax'];
    const values = [this.latestCompletedNetPay(), this.pfLiability(), this.esiLiability(), this.taxLiability()];
    return {
      labels,
      datasets: [{ data: values, backgroundColor: CHART_PALETTE, borderWidth: 0, hoverOffset: 6 }],
    };
  });

  readonly doughnutChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: {
      legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } },
      tooltip: { callbacks: { label: (ctx) => `${ctx.label}: ₹${Number(ctx.parsed).toLocaleString('en-IN')}` } },
    },
  };

  async ngOnInit(): Promise<void> {
    const [runs, pendingLoans, pendingReimbursements, pendingRevisions] = await Promise.allSettled([
      this.payrollRunService.getAll(),
      this.loanService.getPending(),
      this.reimbursementClaimService.getPending(),
      this.salaryStructureService.getPendingRevisions(),
    ]);

    if (runs.status === 'fulfilled') this.runs.set(runs.value);
    if (pendingLoans.status === 'fulfilled') this.pendingLoans.set(pendingLoans.value);
    if (pendingReimbursements.status === 'fulfilled') this.pendingReimbursements.set(pendingReimbursements.value);
    if (pendingRevisions.status === 'fulfilled') this.pendingRevisions.set(pendingRevisions.value);

    const latestCompleted = [...this.runs()]
      .filter((r) => r.status === 'Completed')
      .sort((a, b) => b.payPeriodYear - a.payPeriodYear || b.payPeriodMonth - a.payPeriodMonth)[0];
    if (latestCompleted) {
      try {
        this.latestRunDetail.set(await this.payrollRunService.getById(latestCompleted.id));
      } catch {
        this.latestRunDetail.set(null);
      }
    }

    this.loading.set(false);
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
