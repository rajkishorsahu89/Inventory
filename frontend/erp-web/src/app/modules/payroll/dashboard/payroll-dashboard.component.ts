import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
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

@Component({
  selector: 'app-payroll-dashboard',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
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
