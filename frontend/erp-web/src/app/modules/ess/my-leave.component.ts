import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { Employee } from '../hr/employees/employee.service';
import { LeavePolicyService } from '../hr/leave/leave-policy.service';
import { WorkSchedule, WorkScheduleService } from '../organisation/work-schedule/work-schedule.service';
import { EssService, LeaveBalance, LeaveRequest } from './ess.service';

type StatusFilter = 'All' | 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

function parseDateOnly(s: string): Date {
  const [y, m, d] = s.split('-').map(Number);
  return new Date(y, m - 1, d);
}

function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-my-leave',
  standalone: true,
  imports: [
    DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent,
    SelectComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './my-leave.component.html',
})
export class MyLeaveComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly leavePolicyService = inject(LeavePolicyService);
  private readonly workScheduleService = inject(WorkScheduleService);
  private readonly toast = inject(ToastService);

  private workSchedule = signal<WorkSchedule | null>(null);

  loading = signal(true);
  profile = signal<Employee | null>(null);

  leave = signal<LeaveRequest[]>([]);
  balance = signal<LeaveBalance[]>([]);
  leaveTypeOptions = signal<SelectOption[]>([]);

  showModal = signal(false);
  submitting = signal(false);
  cancellingId = signal<string | null>(null);
  cancelTarget = signal<LeaveRequest | null>(null);
  formError = signal('');

  // Plain object bound by ngModel — not a signal — same pattern as My Workspace.
  leaveForm = { leaveType: '', startDate: '', endDate: '', reason: '' };

  statusFilter = signal<StatusFilter>('All');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Pending', label: 'Pending' },
    { value: 'Approved', label: 'Approved' },
    { value: 'Rejected', label: 'Rejected' },
    { value: 'Cancelled', label: 'Cancelled' },
  ];

  totalEntitlement = computed(() => this.balance().reduce((s, b) => s + b.entitlement + b.carriedForward, 0));
  totalUsed = computed(() => this.balance().reduce((s, b) => s + b.used, 0));
  totalRemaining = computed(() => this.totalEntitlement() - this.totalUsed());
  pendingCount = computed(() => this.leave().filter((r) => r.status === 'Pending').length);

  filteredLeave = computed(() => {
    const f = this.statusFilter();
    if (f === 'All') return this.leave();
    return this.leave().filter((r) => r.status === f);
  });

  readonly todayIso = todayIso();

  viewMode = signal<'list' | 'calendar'>('list');
  calendarYear = signal(new Date().getFullYear());
  calendarMonth = signal(new Date().getMonth());

  readonly calendarTitle = computed(() => {
    const d = new Date(this.calendarYear(), this.calendarMonth(), 1);
    return d.toLocaleString('en-US', { month: 'long', year: 'numeric' });
  });

  readonly calendarWeeks = computed<
    { iso: string; day: number; currentMonth: boolean; isWorkingDay: boolean; leaveStatus: 'approved' | 'pending' | null }[][]
  >(() => {
    const year = this.calendarYear();
    const month = this.calendarMonth();
    const leaves = this.leave();
    const schedule = this.workSchedule();
    const startOffset = new Date(year, month, 1).getDay();
    const cursor = new Date(year, month, 1 - startOffset);
    const weeks = [];
    for (let w = 0; w < 6; w++) {
      const week = [];
      for (let d = 0; d < 7; d++) {
        const iso =
          cursor.getFullYear() +
          '-' + String(cursor.getMonth() + 1).padStart(2, '0') +
          '-' + String(cursor.getDate()).padStart(2, '0');
        const isWorkingDay = !schedule || schedule.workingDays.includes(cursor.getDay());
        let leaveStatus: 'approved' | 'pending' | null = null;
        if (isWorkingDay) {
          for (const r of leaves) {
            if (r.startDate <= iso && iso <= r.endDate) {
              if (r.status === 'Approved') { leaveStatus = 'approved'; break; }
              if (r.status === 'Pending') leaveStatus = 'pending';
            }
          }
        }
        week.push({ iso, day: cursor.getDate(), currentMonth: cursor.getMonth() === month, isWorkingDay, leaveStatus });
        cursor.setDate(cursor.getDate() + 1);
      }
      weeks.push(week);
    }
    return weeks;
  });

  prevMonth(): void {
    if (this.calendarMonth() === 0) {
      this.calendarMonth.set(11);
      this.calendarYear.update((y) => y - 1);
    } else {
      this.calendarMonth.update((m) => m - 1);
    }
  }

  nextMonth(): void {
    if (this.calendarMonth() === 11) {
      this.calendarMonth.set(0);
      this.calendarYear.update((y) => y + 1);
    } else {
      this.calendarMonth.update((m) => m + 1);
    }
  }

  async ngOnInit(): Promise<void> {
    this.workScheduleService.getCached().then((s) => this.workSchedule.set(s)).catch(() => {});
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
    } catch {
      this.profile.set(null);
    }

    if (this.profile()) {
      await Promise.all([this.refreshLeave(), this.refreshBalance(), this.refreshLeaveTypes()]);
    }

    this.loading.set(false);
  }

  private async refreshLeave(): Promise<void> {
    this.leave.set(await this.ess.getMyLeave());
  }

  private async refreshBalance(): Promise<void> {
    this.balance.set(await this.ess.getMyLeaveBalance());
  }

  private async refreshLeaveTypes(): Promise<void> {
    const policies = await this.leavePolicyService.getAll();
    const active = policies.filter((p) => p.isActive);
    this.leaveTypeOptions.set(active.map((p) => ({ value: p.code, label: p.name })));
    if (active.length > 0) this.leaveForm.leaveType = active[0].code;
  }

  openModal(): void {
    this.formError.set('');
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
  }

  selectedBalance(): LeaveBalance | null {
    return this.balance().find((b) => b.leaveType === this.leaveForm.leaveType) ?? null;
  }

  requestedDays(): number {
    if (!this.leaveForm.startDate || !this.leaveForm.endDate) return 0;
    const start = parseDateOnly(this.leaveForm.startDate);
    const end = parseDateOnly(this.leaveForm.endDate);
    if (end < start) return 0;
    return this.countWorkingDays(start, end);
  }

  exceedsBalance(): boolean {
    const bal = this.selectedBalance();
    const days = this.requestedDays();
    return bal !== null && days > 0 && days > bal.remaining;
  }

  invalidDateRange(): boolean {
    return (
      !!this.leaveForm.startDate &&
      !!this.leaveForm.endDate &&
      parseDateOnly(this.leaveForm.endDate) < parseDateOnly(this.leaveForm.startDate)
    );
  }

  leaveDays(request: LeaveRequest): number {
    return this.countWorkingDays(parseDateOnly(request.startDate), parseDateOnly(request.endDate));
  }

  private countWorkingDays(start: Date, end: Date): number {
    const schedule = this.workSchedule();
    if (!schedule) return Math.round((end.getTime() - start.getTime()) / 86_400_000) + 1;
    let count = 0;
    const cursor = new Date(start);
    while (cursor <= end) {
      if (schedule.workingDays.includes(cursor.getDay())) count++;
      cursor.setDate(cursor.getDate() + 1);
    }
    return count;
  }

  balanceUsedPct(b: LeaveBalance): number {
    const total = b.entitlement + b.carriedForward;
    return total > 0 ? Math.min(100, Math.round((b.used / total) * 100)) : 0;
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  async submitLeave(): Promise<void> {
    this.formError.set('');
    if (!this.leaveForm.startDate || !this.leaveForm.endDate || !this.leaveForm.reason.trim()) {
      this.formError.set('Fill in start date, end date, and a reason.');
      return;
    }
    if (this.invalidDateRange()) {
      this.formError.set('End date must be on or after the start date.');
      return;
    }
    this.submitting.set(true);
    try {
      await this.ess.requestLeave({
        leaveType: this.leaveForm.leaveType,
        startDate: this.leaveForm.startDate,
        endDate: this.leaveForm.endDate,
        reason: this.leaveForm.reason.trim(),
      });
      const firstType = this.leaveTypeOptions()[0]?.value ?? '';
      this.leaveForm = { leaveType: firstType, startDate: '', endDate: '', reason: '' };
      await Promise.all([this.refreshLeave(), this.refreshBalance()]);
      this.showModal.set(false);
      this.toast.success('Leave request submitted.');
    } catch (err) {
      const msg = err instanceof HttpErrorResponse && typeof err.error?.error === 'string' ? err.error.error : null;
      this.formError.set(msg ?? 'Could not submit that leave request.');
    } finally {
      this.submitting.set(false);
    }
  }

  confirmCancel(request: LeaveRequest): void {
    this.cancelTarget.set(request);
  }

  dismissCancel(): void {
    this.cancelTarget.set(null);
  }

  async cancelLeave(): Promise<void> {
    const request = this.cancelTarget();
    if (!request) return;
    this.cancelTarget.set(null);
    this.cancellingId.set(request.id);
    try {
      await this.ess.cancelLeave(request.id);
      await Promise.all([this.refreshLeave(), this.refreshBalance()]);
      this.toast.success('Leave request cancelled.');
    } catch {
      this.toast.error('Could not cancel that request.');
    } finally {
      this.cancellingId.set(null);
    }
  }
}
