import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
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
    PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './payroll-run-detail.component.html',
})
export class PayrollRunDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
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
  approving = signal(false);
  reversing = signal(false);
  discarding = signal(false);
  showReverseForm = signal(false);
  showDiscardConfirm = signal(false);
  reverseReason = '';
  downloadingItemId = signal<string | null>(null);
  downloadingRegister = signal(false);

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
}
