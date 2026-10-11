import { Injectable, inject } from '@angular/core';
import { AiReportProvider, ReportTemplate } from '../../core/ai-report/ai-report.types';
import { BonusService } from './bonuses/bonus.service';
import { LoanService } from './loans/loan.service';
import { ReimbursementClaimService } from './reimbursements/reimbursement-claim.service';
import { PayrollRunService } from './runs/payroll-run.service';

@Injectable()
export class PayrollReportProvider implements AiReportProvider {
  readonly moduleId = 'payroll';
  readonly moduleLabel = 'Payroll';

  readonly templates: ReportTemplate[] = [
    {
      id: 'payroll-summary',
      label: 'Payroll Summary',
      description: 'Latest payroll run overview and cost breakdown',
      defaultPrompt:
        'Give a comprehensive payroll summary including the latest run details, total net pay, statutory contributions (PF/ESI/TDS), and compare with previous run trends.',
    },
    {
      id: 'cost-analysis',
      label: 'Cost Analysis',
      description: 'Total compensation costs, deductions and liabilities',
      defaultPrompt:
        'Analyse the overall payroll cost structure. Identify the largest cost components, any deductions anomalies, and employer statutory contribution liability.',
    },
    {
      id: 'loan-portfolio',
      label: 'Loan Portfolio',
      description: 'Active loans, outstanding balances and pending approvals',
      defaultPrompt:
        'Summarise the employee loan portfolio including active loans, total outstanding balance, pending approvals, and highlight any concentration risks.',
    },
    {
      id: 'bonus-reimbursements',
      label: 'Bonus & Reimbursements',
      description: 'Pending bonuses and reimbursement claims overview',
      defaultPrompt:
        'Analyse pending bonuses and reimbursement claims. Highlight total amounts awaiting approval, trends in claim types, and flag any large individual amounts.',
    },
  ];

  private readonly payrollRunService = inject(PayrollRunService);
  private readonly loanService = inject(LoanService);
  private readonly bonusService = inject(BonusService);
  private readonly reimbursementService = inject(ReimbursementClaimService);

  buildContext(): Promise<Record<string, unknown>> {
    return this.buildContextAsync();
  }

  private async buildContextAsync(): Promise<Record<string, unknown>> {
    const [runs, loans, bonuses, reimbursements] = await Promise.all([
      this.payrollRunService.getAll().catch(() => []),
      this.loanService.getAll().catch(() => []),
      this.bonusService.getAll().catch(() => []),
      this.reimbursementService.getAll().catch(() => []),
    ]);

    const sorted = [...runs].sort(
      (a, b) => b.payPeriodYear - a.payPeriodYear || b.payPeriodMonth - a.payPeriodMonth,
    );
    const latestRun = sorted[0] ?? null;

    const runsByStatus = runs.reduce(
      (acc, r) => ({ ...acc, [r.status]: (acc[r.status] ?? 0) + 1 }),
      {} as Record<string, number>,
    );

    const activeLoans = loans.filter((l) => l.status === 'Active');
    const pendingLoans = loans.filter((l) => l.status === 'Pending');

    const pendingBonuses = bonuses.filter((b) => b.status === 'Pending');

    const pendingReimbs = reimbursements.filter((r) => r.status === 'Pending');

    return {
      payrollRuns: {
        total: runs.length,
        byStatus: runsByStatus,
        latest: latestRun
          ? {
              month: latestRun.payPeriodMonth,
              year: latestRun.payPeriodYear,
              status: latestRun.status,
              employeeCount: latestRun.employeeCount,
              totalNetPay: latestRun.totalNetPay,
            }
          : null,
      },
      loans: {
        total: loans.length,
        active: activeLoans.length,
        pending: pendingLoans.length,
        totalOutstandingBalance: activeLoans.reduce((s, l) => s + l.outstandingBalance, 0),
      },
      bonuses: {
        total: bonuses.length,
        pending: pendingBonuses.length,
        pendingAmount: pendingBonuses.reduce((s, b) => s + b.amount, 0),
      },
      reimbursements: {
        total: reimbursements.length,
        pending: pendingReimbs.length,
        pendingAmount: pendingReimbs.reduce((s, r) => s + r.amount, 0),
      },
    };
  }
}
