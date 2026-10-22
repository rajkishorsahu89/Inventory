import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AiSummarizeButtonComponent } from '../../../shared/components/ai-summarize-button.component';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Bonus, BonusService } from '../bonuses/bonus.service';
import { Loan, LoanService } from '../loans/loan.service';
import { ReimbursementClaim, ReimbursementClaimService } from '../reimbursements/reimbursement-claim.service';
import { SalaryRevisionRequest, SalaryStructure, SalaryStructureService } from '../salary-structures/salary-structure.service';
import { PayrollRunDetail, PayrollRunService, PayrollRunSummary } from '../runs/payroll-run.service';
import { EmployeeTaxDeclaration, TaxDeclarationService } from '../tax-declarations/tax-declaration.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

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
    CurrencyPipe, RouterLink, AiSummarizeButtonComponent, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
    OrgCurrencyPipe],
  templateUrl: './payroll-dashboard.component.html',
})
export class PayrollDashboardComponent implements OnInit {
  private readonly payrollRunService = inject(PayrollRunService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly loanService = inject(LoanService);
  private readonly reimbursementClaimService = inject(ReimbursementClaimService);
  private readonly salaryStructureService = inject(SalaryStructureService);
  private readonly bonusService = inject(BonusService);
  private readonly taxDeclarationService = inject(TaxDeclarationService);
  private readonly employeeService = inject(EmployeeService);

  loading = signal(true);

  employees = signal<Employee[]>([]);
  runs = signal<PayrollRunSummary[]>([]);
  latestRunDetail = signal<PayrollRunDetail | null>(null);
  pendingLoans = signal<Loan[]>([]);
  allLoans = signal<Loan[]>([]);
  pendingReimbursements = signal<ReimbursementClaim[]>([]);
  allReimbursements = signal<ReimbursementClaim[]>([]);
  pendingRevisions = signal<SalaryRevisionRequest[]>([]);
  pendingTaxDeclarations = signal<EmployeeTaxDeclaration[]>([]);
  allStructures = signal<SalaryStructure[]>([]);
  allBonuses = signal<Bonus[]>([]);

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

  pendingTaxDeclarationsCount = computed(() => this.pendingTaxDeclarations().length);

  // Extra stat computeds
  monthlyGrossPayroll = computed(() => this.allStructures().reduce((s, st) => s + st.gross, 0));

  activeLoans = computed(() => this.allLoans().filter((l) => l.status === 'Active'));
  activeLoanOutstanding = computed(() => this.activeLoans().reduce((s, l) => s + l.outstandingBalance, 0));

  pendingBonuses = computed(() => this.allBonuses().filter((b) => b.status === 'Pending'));
  pendingBonusAmount = computed(() => this.pendingBonuses().reduce((s, b) => s + b.amount, 0));

  pendingReimbursementAmount = computed(() => this.pendingReimbursements().reduce((s, r) => s + r.amount, 0));

  // Employee coverage
  readonly totalEmployeeCount = computed(() => this.employees().length);
  readonly activeEmployeeCount = computed(() => this.employees().filter((e) => e.status === 'Active').length);
  readonly onPayrollCount = computed(() => this.allStructures().length);
  readonly notOnPayrollCount = computed(() => Math.max(0, this.activeEmployeeCount() - this.onPayrollCount()));

  readonly employeeCoverageChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: ['On payroll', 'Not enrolled', 'Inactive'],
    datasets: [{
      data: [
        this.onPayrollCount(),
        this.notOnPayrollCount(),
        this.totalEmployeeCount() - this.activeEmployeeCount(),
      ],
      backgroundColor: ['#4f46e5', '#e5e7eb', '#9498b0'],
      borderWidth: 0,
      hoverOffset: 6,
    }],
  }));

  readonly employeeCoverageChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: {
      legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } },
    },
  };

  // Employees processed per run (last 6 completed)
  readonly employeesPerRunChartData = computed<ChartData<'bar'>>(() => {
    const runs = [...this.runs()]
      .filter((r) => r.status === 'Completed')
      .sort((a, b) => a.payPeriodYear - b.payPeriodYear || a.payPeriodMonth - b.payPeriodMonth)
      .slice(-6);
    return {
      labels: runs.map((r) => `${this.monthName(r.payPeriodMonth).slice(0, 3)} ${r.payPeriodYear}`),
      datasets: [{
        label: 'Employees',
        data: runs.map((r) => r.employeeCount),
        backgroundColor: '#7c3aed',
        borderRadius: 6,
        maxBarThickness: 36,
      }],
    };
  });

  readonly employeesPerRunChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      tooltip: { callbacks: { label: (ctx) => ` ${ctx.parsed.y} employees` } },
    },
    scales: {
      y: { ticks: { stepSize: 1 }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
      x: { grid: { display: false } },
    },
  };

  readonly hasRunHistory = computed(() => this.runs().filter((r) => r.status === 'Completed').length > 0);
  readonly hasCostBreakdown = computed(() => this.latestRunDetail() !== null);

  readonly aiContext = computed<Record<string, unknown>>(() => {
    const latest = this.latestRun();
    return {
      payrollRuns: {
        total: this.runs().length,
        byStatus: this.runs().reduce((acc, r) => ({ ...acc, [r.status]: (acc[r.status] ?? 0) + 1 }), {} as Record<string, number>),
        latest: latest ? { month: latest.payPeriodMonth, year: latest.payPeriodYear, status: latest.status, employeeCount: latest.employeeCount, totalNetPay: latest.totalNetPay } : null,
      },
      loans: { total: this.allLoans().length, active: this.activeLoans().length, pending: this.pendingLoans().length, totalOutstandingBalance: this.activeLoanOutstanding() },
      bonuses: { total: this.allBonuses().length, pending: this.pendingBonuses().length, pendingAmount: this.pendingBonusAmount() },
      reimbursements: { total: this.allReimbursements().length, pending: this.pendingReimbursements().length, pendingAmount: this.pendingReimbursementAmount() },
      employees: { total: this.totalEmployeeCount(), active: this.activeEmployeeCount(), onPayroll: this.onPayrollCount() },
    };
  });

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
      tooltip: { callbacks: { label: (ctx) => `${this.orgCurrency.symbol()}${Number(ctx.parsed.y).toLocaleString('en-IN')}` } },
    },
    scales: {
      y: { ticks: { callback: (v) => `${this.orgCurrency.symbol()}${(Number(v) / 1000).toLocaleString('en-IN')}k` }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
      x: { grid: { display: false } },
    },
  };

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
      tooltip: { callbacks: { label: (ctx) => `${ctx.label}: ${this.orgCurrency.symbol()}${Number(ctx.parsed).toLocaleString('en-IN')}` } },
    },
  };

  async ngOnInit(): Promise<void> {
    const [runs, pendingLoans, allLoans, pendingReimbursements, allReimbursements, pendingRevisions, pendingTaxDeclarations, allStructures, allBonuses, employees] =
      await Promise.allSettled([
        this.payrollRunService.getAll(),
        this.loanService.getPending(),
        this.loanService.getAll(),
        this.reimbursementClaimService.getPending(),
        this.reimbursementClaimService.getAll(),
        this.salaryStructureService.getPendingRevisions(),
        this.taxDeclarationService.getPending(),
        this.salaryStructureService.getAll(),
        this.bonusService.getAll(),
        this.employeeService.getAll(),
      ]);

    if (runs.status === 'fulfilled') this.runs.set(runs.value);
    if (pendingLoans.status === 'fulfilled') this.pendingLoans.set(pendingLoans.value);
    if (allLoans.status === 'fulfilled') this.allLoans.set(allLoans.value);
    if (pendingReimbursements.status === 'fulfilled') this.pendingReimbursements.set(pendingReimbursements.value);
    if (allReimbursements.status === 'fulfilled') this.allReimbursements.set(allReimbursements.value);
    if (pendingRevisions.status === 'fulfilled') this.pendingRevisions.set(pendingRevisions.value);
    if (pendingTaxDeclarations.status === 'fulfilled') this.pendingTaxDeclarations.set(pendingTaxDeclarations.value);
    if (allStructures.status === 'fulfilled') this.allStructures.set(allStructures.value);
    if (allBonuses.status === 'fulfilled') this.allBonuses.set(allBonuses.value);
    if (employees.status === 'fulfilled') this.employees.set(employees.value);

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
