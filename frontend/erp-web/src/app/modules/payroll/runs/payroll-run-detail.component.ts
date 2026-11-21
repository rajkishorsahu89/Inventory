import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { AuthService } from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { OrgUser, UsersService } from '../../team/users.service';
import { Loan, LoanService } from '../loans/loan.service';
import { PayslipService } from '../payslips/payslip.service';
import { PayrollItem, PayrollRunDetail, PayrollRunService } from './payroll-run.service';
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

@Component({
  selector: 'app-payroll-run-detail',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
    OrgCurrencyPipe],
  templateUrl: './payroll-run-detail.component.html',
})
export class PayrollRunDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly employeeService = inject(EmployeeService);
  private readonly payslipService = inject(PayslipService);
  private readonly loanService = inject(LoanService);
  private readonly usersService = inject(UsersService);
  protected readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly sanitizer = inject(DomSanitizer);

  run = signal<PayrollRunDetail | null>(null);
  employees = signal<Employee[]>([]);
  loansById = signal<Record<string, Loan>>({});
  usersById = signal<Record<string, OrgUser>>({});
  loading = signal(true);

  totalGross = computed(() => this.run()?.items.reduce((s, i) => s + i.grossPay, 0) ?? 0);
  totalNetPay = computed(() => this.run()?.items.reduce((s, i) => s + i.netPay, 0) ?? 0);
  totalTds = computed(() => this.run()?.items.reduce((s, i) => s + i.taxDeducted, 0) ?? 0);

  // Department breakdown — net pay per department
  readonly deptBreakdownChartData = computed<ChartData<'doughnut'>>(() => {
    const deptMap = new Map<string, number>();
    for (const item of (this.run()?.items ?? [])) {
      const emp = this.employees().find((e) => e.id === item.employeeId);
      const dept = emp?.departmentName ?? 'Unassigned';
      deptMap.set(dept, (deptMap.get(dept) ?? 0) + item.netPay);
    }
    const entries = [...deptMap.entries()].sort((a, b) => b[1] - a[1]);
    const palette = ['#4f46e5', '#16a34a', '#d97706', '#7c3aed', '#0ea5e9', '#db2777', '#9498b0'];
    return {
      labels: entries.map(([dept]) => dept),
      datasets: [{
        data: entries.map(([, v]) => Math.round(v)),
        backgroundColor: entries.map((_, i) => palette[i % palette.length]),
        borderWidth: 0, hoverOffset: 6,
      }],
    };
  });

  readonly deptDoughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true, maintainAspectRatio: false, cutout: '68%',
    plugins: {
      legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } },
      tooltip: { callbacks: { label: (ctx) => ` ${this.orgCurrency.symbol()}${Number(ctx.parsed).toLocaleString('en-IN')}` } },
    },
  };

  // Salary component totals — single bar chart
  readonly componentBreakdownChartData = computed<ChartData<'bar'>>(() => {
    const items = this.run()?.items ?? [];
    const sum = (fn: (i: typeof items[0]) => number) => Math.round(items.reduce((s, i) => s + fn(i), 0));
    const labels = ['Gross', 'PF (Emp)', 'PF (Org)', 'ESI (Emp)', 'ESI (Org)', 'TDS', 'Prof Tax', 'Loan Ded.', 'Net Pay'];
    const data = [
      sum((i) => i.grossPay),
      sum((i) => i.pfEmployeeContribution),
      sum((i) => i.pfEmployerContribution),
      sum((i) => i.esiEmployeeDeduction),
      sum((i) => i.esiEmployerContribution),
      sum((i) => i.taxDeducted),
      sum((i) => i.professionalTaxDeducted),
      sum((i) => i.loanDeduction),
      sum((i) => i.netPay),
    ];
    const colors = ['#4f46e5', '#d97706', '#d97706', '#7c3aed', '#7c3aed', '#ef4444', '#9498b0', '#db2777', '#16a34a'];
    return {
      labels,
      datasets: [{
        label: 'Amount',
        data,
        backgroundColor: colors,
        borderRadius: 6,
        maxBarThickness: 44,
      }],
    };
  });

  readonly componentBarOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true, maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      tooltip: { callbacks: { label: (ctx) => ` ${this.orgCurrency.symbol()}${Number(ctx.parsed.y).toLocaleString('en-IN')}` } },
    },
    scales: {
      y: { ticks: { callback: (v) => `${this.orgCurrency.symbol()}${Number(v).toLocaleString('en-IN')}` }, grid: { color: 'rgba(148,152,176,0.15)' } },
      x: { grid: { display: false } },
    },
  };

  readonly hasDeptData = computed(() => this.employees().length > 0 && (this.run()?.items.length ?? 0) > 0);

  approving = signal(false);
  reversing = signal(false);
  discarding = signal(false);
  locking = signal(false);
  showReverseForm = signal(false);
  showDiscardConfirm = signal(false);
  reverseReason = '';
  downloadingItemId = signal<string | null>(null);
  downloadingRegister = signal(false);
  downloadingAll = signal(false);

  previewItem = signal<PayrollItem | null>(null);
  previewLoading = signal(false);
  private previewRawUrl = signal<string | null>(null);
  previewSafeUrl = computed<SafeResourceUrl | null>(() => {
    const url = this.previewRawUrl();
    return url ? this.sanitizer.bypassSecurityTrustResourceUrl(url) : null;
  });

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id')!;
    await this.load(id);
    this.employees.set(await this.employeeService.getAll());

    // Best-effort — an org that hasn't granted Loan.View to Admin yet (permission
    // codes don't retroactively reach existing orgs) just won't see the loan
    // column instead of breaking the whole page.
    try {
      const loans = await this.loanService.getAll();
      this.loansById.set(Object.fromEntries(loans.map((l) => [l.id, l])));
    } catch {
      this.loansById.set({});
    }

    // Same best-effort shape — GET /api/users needs User.Manage, which a
    // Payroll.Approve holder doesn't necessarily also have. Without it, "run by"
    // and "approved by" just fall back to a raw id instead of breaking the page.
    try {
      const users = await this.usersService.getAll();
      this.usersById.set(Object.fromEntries(users.map((u) => [u.id, u])));
    } catch {
      this.usersById.set({});
    }
  }

  userName(userId: string | null): string {
    if (!userId) return '—';
    const user = this.usersById()[userId];
    return user ? `${user.firstName} ${user.lastName}` : userId;
  }

  // The domain rejects this too (Complete throws if approvedByUserId ==
  // RunByUserId) — this is purely to disable the button and explain why up
  // front, rather than let the obvious attempt round-trip to a 400.
  isOwnRun(run: PayrollRunDetail): boolean {
    return run.runByUserId === this.auth.userId();
  }

  private async load(id: string): Promise<void> {
    this.loading.set(true);
    try {
      this.run.set(await this.payrollRunService.getById(id));
    } finally {
      this.loading.set(false);
    }
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  isPartialEmi(item: PayrollItem): boolean {
    if (!item.loanId || item.loanDeduction <= 0) return false;
    const loan = this.loansById()[item.loanId];
    return !!loan && item.loanDeduction < loan.monthlyEmi;
  }

  async approve(): Promise<void> {
    const run = this.run();
    if (!run) return;
    this.approving.set(true);
    try {
      await this.payrollRunService.approve(run.id);
      this.toast.success('Payroll run approved.');
      await this.load(run.id);
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not approve this payroll run.');
    } finally {
      this.approving.set(false);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }

  async confirmReverse(): Promise<void> {
    const run = this.run();
    if (!run) return;
    this.reversing.set(true);
    try {
      await this.payrollRunService.reverse(run.id, this.reverseReason.trim() || null);
      this.toast.success('Payroll run reversed.');
      this.showReverseForm.set(false);
      this.reverseReason = '';
      await this.load(run.id);
    } catch {
      this.toast.error('Could not reverse this payroll run.');
    } finally {
      this.reversing.set(false);
    }
  }

  async confirmDiscard(): Promise<void> {
    const run = this.run();
    if (!run) return;
    this.discarding.set(true);
    try {
      await this.payrollRunService.discard(run.id);
      this.toast.success('Payroll run discarded.');
      this.showDiscardConfirm.set(false);
      await this.load(run.id);
    } catch {
      this.toast.error('Could not discard this payroll run.');
    } finally {
      this.discarding.set(false);
    }
  }

  async toggleLock(): Promise<void> {
    const run = this.run();
    if (!run) return;
    this.locking.set(true);
    try {
      if (run.isLocked) {
        await this.payrollRunService.unlock(run.id);
        this.toast.success('Pay period unlocked.');
      } else {
        await this.payrollRunService.lock(run.id);
        this.toast.success('Pay period locked. No new runs can be started for this period.');
      }
      await this.load(run.id);
    } catch {
      this.toast.error(run.isLocked ? 'Could not unlock this pay period.' : 'Could not lock this pay period.');
    } finally {
      this.locking.set(false);
    }
  }

  async openPreview(item: PayrollItem): Promise<void> {
    const run = this.run();
    if (!run) return;
    this.previewItem.set(item);
    this.previewLoading.set(true);
    this.previewRawUrl.set(null);
    try {
      const url = await this.payslipService.getPdfBlobUrl(item.employeeId, run.id);
      this.previewRawUrl.set(url);
    } catch {
      this.toast.error('Could not load payslip preview.');
      this.previewItem.set(null);
    } finally {
      this.previewLoading.set(false);
    }
  }

  closePreview(): void {
    const url = this.previewRawUrl();
    if (url) URL.revokeObjectURL(url);
    this.previewItem.set(null);
    this.previewRawUrl.set(null);
  }

  async downloadRegister(): Promise<void> {
    const run = this.run();
    if (!run) return;
    this.downloadingRegister.set(true);
    try {
      const fileName = `Payroll-Register-${this.monthName(run.payPeriodMonth)}-${run.payPeriodYear}.csv`;
      await this.payrollRunService.downloadRegisterCsv(run.id, fileName);
    } catch {
      this.toast.error('Could not download the payroll register.');
    } finally {
      this.downloadingRegister.set(false);
    }
  }

  async downloadPayslip(item: PayrollItem): Promise<void> {
    const run = this.run();
    if (!run) return;
    this.downloadingItemId.set(item.id);
    try {
      const fileName = `Payslip-${this.employeeName(item.employeeId)}-${this.monthName(run.payPeriodMonth)}-${run.payPeriodYear}.pdf`;
      await this.payslipService.downloadPdf(item.employeeId, run.id, fileName);
    } catch {
      this.toast.error('Could not download this payslip.');
    } finally {
      this.downloadingItemId.set(null);
    }
  }

  async downloadAllPayslips(): Promise<void> {
    const run = this.run();
    if (!run || this.downloadingAll()) return;
    this.downloadingAll.set(true);
    let failed = 0;
    for (const item of run.items) {
      try {
        const fileName = `Payslip-${this.employeeName(item.employeeId)}-${this.monthName(run.payPeriodMonth)}-${run.payPeriodYear}.pdf`;
        await this.payslipService.downloadPdf(item.employeeId, run.id, fileName);
      } catch {
        failed++;
      }
    }
    this.downloadingAll.set(false);
    if (failed === 0) {
      this.toast.success(`Downloaded ${run.items.length} payslips.`);
    } else {
      this.toast.error(`${failed} payslip(s) could not be downloaded.`);
    }
  }
}
