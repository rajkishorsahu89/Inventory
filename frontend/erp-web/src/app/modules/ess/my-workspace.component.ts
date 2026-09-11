import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { Employee } from '../hr/employees/employee.service';
import { AttendanceRecord, EssService, LeaveBalance, LeaveRequest, Payslip, PayslipSummary } from './ess.service';

const LEAVE_TYPE_OPTIONS = [
  { value: 'Sick', label: 'Sick' },
  { value: 'Casual', label: 'Casual' },
  { value: 'Earned', label: 'Earned' },
];

const LEAVE_STATUS_TONE: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-my-workspace',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    CurrencyPipe,
    DatePipe,
    CardComponent,
    ButtonComponent,
    InputComponent,
    BadgeComponent,
    EmptyStateComponent,
    IconComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
  ],
  templateUrl: './my-workspace.component.html',
})
export class MyWorkspaceComponent implements OnInit {
  private readonly ess = inject(EssService);
  readonly leaveTypeOptions = LEAVE_TYPE_OPTIONS;

  loading = signal(true);
  profile = signal<Employee | null>(null);
  attendance = signal<AttendanceRecord[]>([]);
  leave = signal<LeaveRequest[]>([]);
  balance = signal<LeaveBalance[]>([]);
  attendanceBusy = signal(false);
  leaveSubmitting = signal(false);
  leaveError = signal('');

  // Payslips depend on the Payroll module being active for this org — fetched
  // separately from the rest of ESS (own try/catch) so an org without Payroll
  // still gets a working workspace instead of the whole page failing to load.
  payslipsAvailable = signal(true);
  payslips = signal<PayslipSummary[]>([]);
  expandedPayslipId = signal<string | null>(null);
  payslipDetails = signal<Record<string, Payslip>>({});
  loadingPayslipDetail = signal<string | null>(null);

  todayRecord = computed(() => this.attendance().find((a) => a.date === todayIso()) ?? null);

  leaveForm = { leaveType: 'Casual', startDate: '', endDate: '', reason: '' };

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
      await Promise.all([this.refreshAttendance(), this.refreshLeave(), this.refreshBalance()]);
    } catch {
      this.profile.set(null);
    } finally {
      this.loading.set(false);
    }

    if (this.profile()) {
      try {
        this.payslips.set(await this.ess.getMyPayslips());
      } catch {
        this.payslipsAvailable.set(false);
      }
    }
  }

  private async refreshAttendance(): Promise<void> {
    this.attendance.set(await this.ess.getMyAttendance());
  }

  private async refreshLeave(): Promise<void> {
    this.leave.set(await this.ess.getMyLeave());
  }

  private async refreshBalance(): Promise<void> {
    this.balance.set(await this.ess.getMyLeaveBalance());
  }

  async checkIn(): Promise<void> {
    this.attendanceBusy.set(true);
    try {
      await this.ess.checkIn();
      await this.refreshAttendance();
    } finally {
      this.attendanceBusy.set(false);
    }
  }

  async checkOut(): Promise<void> {
    this.attendanceBusy.set(true);
    try {
      await this.ess.checkOut();
      await this.refreshAttendance();
    } finally {
      this.attendanceBusy.set(false);
    }
  }

  async submitLeave(): Promise<void> {
    this.leaveError.set('');
    if (!this.leaveForm.startDate || !this.leaveForm.endDate || !this.leaveForm.reason.trim()) {
      this.leaveError.set('Fill in start date, end date, and a reason.');
      return;
    }

    this.leaveSubmitting.set(true);
    try {
      await this.ess.requestLeave(this.leaveForm);
      this.leaveForm = { leaveType: 'Casual', startDate: '', endDate: '', reason: '' };
      await this.refreshLeave();
    } catch (err) {
      this.leaveError.set(this.extractErrorMessage(err) ?? 'Could not submit that leave request.');
    } finally {
      this.leaveSubmitting.set(false);
    }
  }

  async cancelLeave(item: LeaveRequest): Promise<void> {
    await this.ess.cancelLeave(item.id);
    await this.refreshLeave();
  }

  statusTone(status: string): BadgeTone {
    return LEAVE_STATUS_TONE[status] ?? 'neutral';
  }

  async togglePayslip(item: PayslipSummary): Promise<void> {
    if (this.expandedPayslipId() === item.payrollRunId) {
      this.expandedPayslipId.set(null);
      return;
    }

    this.expandedPayslipId.set(item.payrollRunId);
    if (this.payslipDetails()[item.payrollRunId]) return;

    this.loadingPayslipDetail.set(item.payrollRunId);
    try {
      const detail = await this.ess.getMyPayslip(item.payrollRunId);
      this.payslipDetails.update((map) => ({ ...map, [item.payrollRunId]: detail }));
    } finally {
      this.loadingPayslipDetail.set(null);
    }
  }

  monthLabel(month: number): string {
    return new Date(2000, month - 1, 1).toLocaleString('default', { month: 'long' });
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
