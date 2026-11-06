import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { exportToCsv } from '../../../shared/utils/csv-export';
import { WorkSchedule, WorkScheduleService } from '../../organisation/work-schedule/work-schedule.service';
import { LeaveAdminService, LeaveRequestAdmin } from './leave-admin.service';

export type LeaveStatusFilter = 'all' | 'Pending' | 'Approved' | 'Rejected' | 'Cancelled';
type ViewMode = 'list' | 'calendar';
const PAGE_SIZE = 20;

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

const STATUS_FILTER_OPTIONS: { value: LeaveStatusFilter; label: string }[] = [
  { value: 'Pending', label: 'Pending' },
  { value: 'all', label: 'All' },
  { value: 'Approved', label: 'Approved' },
  { value: 'Rejected', label: 'Rejected' },
  { value: 'Cancelled', label: 'Cancelled' },
];

interface CalendarDay {
  date: Date;
  inMonth: boolean;
  isToday: boolean;
  isWorkingDay: boolean;
  entries: LeaveRequestAdmin[];
}

interface LeaveTypeBar {
  label: string;
  value: number;
  pct: number;
}

function toDateOnly(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate());
}

function isSameDate(a: Date, b: Date): boolean {
  return a.getTime() === b.getTime();
}

// "2026-09-18" parsed as local-calendar y/m/d, not through Date's UTC-based string
// parsing — new Date("2026-09-18") is midnight UTC, which .getDate() can read back
// as the previous day in a timezone behind UTC. A leave date is a pure calendar
// date with no time-of-day meaning, so it should never round-trip through UTC.
function parseDateOnly(value: string): Date {
  const [year, month, day] = value.split('-').map(Number);
  return new Date(year, month - 1, day);
}

function leaveDaysCount(request: LeaveRequestAdmin, schedule?: WorkSchedule | null): number {
  const start = parseDateOnly(request.startDate);
  const end = parseDateOnly(request.endDate);
  if (!schedule) return Math.round((end.getTime() - start.getTime()) / 86_400_000) + 1;
  let count = 0;
  const cursor = new Date(start);
  while (cursor <= end) {
    if (schedule.workingDays.includes(cursor.getDay())) count++;
    cursor.setDate(cursor.getDate() + 1);
  }
  return count;
}

const WEEKDAY_LABELS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

@Component({
  selector: 'app-leave-admin',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, TableToolbarComponent, BaseChartDirective,
  ],
  templateUrl: './leave-admin.component.html',
})
export class LeaveAdminComponent implements OnInit {
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly workScheduleService = inject(WorkScheduleService);
  private readonly toast = inject(ToastService);

  workSchedule = signal<WorkSchedule | null>(null);

  readonly statusFilterOptions = STATUS_FILTER_OPTIONS;
  readonly breadcrumbs = [{ label: 'HR' }];

  private readonly STATUS_COLORS: Record<string, string> = {
    Pending: '#d97706',
    Approved: '#16a34a',
    Rejected: '#dc2626',
    Cancelled: '#6b7280',
  };

  requestStatusBreakdown = computed(() => {
    const total = this.requests().length;
    if (total === 0) return [];
    const counts = new Map<string, number>();
    for (const r of this.requests()) counts.set(r.status, (counts.get(r.status) ?? 0) + 1);
    return Array.from(counts.entries()).map(([status, count]) => ({
      status,
      count,
      pct: Math.round((count / total) * 100),
      color: this.STATUS_COLORS[status] ?? '#6b7280',
    }));
  });

  statusChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: this.requestStatusBreakdown().map((b) => b.status),
    datasets: [{
      data: this.requestStatusBreakdown().map((b) => b.count),
      backgroundColor: this.requestStatusBreakdown().map((b) => b.color),
      borderWidth: 0,
      hoverOffset: 4,
    }],
  }));

  readonly statusChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '65%',
    plugins: { legend: { position: 'bottom', labels: { boxWidth: 10, padding: 10, font: { size: 11 } } } },
  };

  // Fetched once, filtered client-side from here on — the list, the bulk
  // actions, the calendar, and the stat cards/type breakdown all read off the
  // same array, so an approve/reject only ever needs one refetch to keep
  // every view in sync (previously the calendar kept its own separate fetch
  // and had to be manually invalidated after every action).
  requests = signal<LeaveRequestAdmin[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  approveTarget = signal<LeaveRequestAdmin | null>(null);

  statusFilter = signal<LeaveStatusFilter>('Pending');
  search = signal('');

  filteredRequests = computed(() => {
    const status = this.statusFilter();
    const term = this.search().trim().toLowerCase();
    return this.requests()
      .filter((r) => status === 'all' || r.status === status)
      .filter((r) => !term || r.employeeName.toLowerCase().includes(term) || r.leaveType.toLowerCase().includes(term));
  });

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedRequests = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredRequests().slice(start, start + this.pageSize);
  });

  pendingCount = computed(() => this.requests().filter((r) => r.status === 'Pending').length);
  pendingRequests = computed(() => this.requests().filter((r) => r.status === 'Pending'));

  selectedIds = signal<ReadonlySet<string>>(new Set());
  selectedCount = computed(() => this.selectedIds().size);
  allPendingSelected = computed(() => {
    const pending = this.pendingRequests();
    return pending.length > 0 && pending.every((r) => this.selectedIds().has(r.id));
  });
  bulkApproving = signal(false);
  bulkRejecting = signal(false);

  viewMode = signal<ViewMode>('list');
  readonly weekdayLabels = WEEKDAY_LABELS;
  currentMonth = signal(toDateOnly(new Date()));

  monthLabel = computed(() => this.currentMonth().toLocaleString('default', { month: 'long', year: 'numeric' }));

  // The stat cards and type breakdown below track whatever month the
  // prev/next controls are pointed at (defaulting to the current month) —
  // reuses the same month navigation the calendar already has instead of a
  // second, separate month picker.
  approvedRequestsInMonth = computed(() => {
    const month = this.currentMonth();
    const monthStart = new Date(month.getFullYear(), month.getMonth(), 1);
    const monthEnd = new Date(month.getFullYear(), month.getMonth() + 1, 0);
    return this.requests().filter(
      (r) => r.status === 'Approved' && parseDateOnly(r.startDate) <= monthEnd && parseDateOnly(r.endDate) >= monthStart,
    );
  });

  leaveDaysThisMonth = computed(() => this.approvedRequestsInMonth().reduce((sum, r) => sum + leaveDaysCount(r, this.workSchedule()), 0));

  onLeaveTodayCount = computed(() => {
    const today = toDateOnly(new Date());
    return new Set(
      this.requests()
        .filter((r) => r.status === 'Approved' && parseDateOnly(r.startDate) <= today && parseDateOnly(r.endDate) >= today)
        .map((r) => r.employeeId),
    ).size;
  });

  leaveTypeBars = computed<LeaveTypeBar[]>(() => {
    const byType = new Map<string, number>();
    const schedule = this.workSchedule();
    for (const r of this.approvedRequestsInMonth()) {
      byType.set(r.leaveType, (byType.get(r.leaveType) ?? 0) + leaveDaysCount(r, schedule));
    }
    const max = Math.max(1, ...byType.values());
    return Array.from(byType.entries())
      .sort((a, b) => b[1] - a[1])
      .map(([label, value]) => ({ label, value, pct: Math.round((value / max) * 100) }));
  });

  calendarWeeks = computed<CalendarDay[][]>(() => {
    const month = this.currentMonth();
    const today = toDateOnly(new Date());
    const schedule = this.workSchedule();
    const firstOfMonth = new Date(month.getFullYear(), month.getMonth(), 1);
    const gridStart = new Date(firstOfMonth);
    gridStart.setDate(gridStart.getDate() - firstOfMonth.getDay());

    // Only Approved/Pending leave shows on the calendar — Rejected/Cancelled
    // requests never actually took anyone out of the office, so they'd just be
    // noise here (the list view above is still where those are visible).
    const relevant = this.requests().filter((r) => r.status === 'Approved' || r.status === 'Pending');

    const days: CalendarDay[] = [];
    for (let i = 0; i < 42; i++) {
      const date = new Date(gridStart);
      date.setDate(gridStart.getDate() + i);
      const isWorkingDay = !schedule || schedule.workingDays.includes(date.getDay());
      const entries = isWorkingDay
        ? relevant.filter((r) => date >= parseDateOnly(r.startDate) && date <= parseDateOnly(r.endDate))
        : [];
      days.push({ date, inMonth: date.getMonth() === month.getMonth(), isToday: isSameDate(date, today), isWorkingDay, entries });
    }

    const weeks: CalendarDay[][] = [];
    for (let i = 0; i < days.length; i += 7) weeks.push(days.slice(i, i + 7));
    return weeks;
  });

  async ngOnInit(): Promise<void> {
    this.workScheduleService.getCached().then((s) => this.workSchedule.set(s)).catch(() => {});
    await this.refresh();
  }

  setViewMode(mode: ViewMode): void {
    this.viewMode.set(mode);
  }

  changeMonth(delta: number): void {
    const month = this.currentMonth();
    this.currentMonth.set(toDateOnly(new Date(month.getFullYear(), month.getMonth() + delta, 1)));
  }

  goToCurrentMonth(): void {
    this.currentMonth.set(toDateOnly(new Date(new Date().getFullYear(), new Date().getMonth(), 1)));
  }

  setStatusFilter(status: LeaveStatusFilter): void {
    this.statusFilter.set(status);
    this.page.set(1);
  }

  setSearch(term: string): void {
    this.search.set(term);
    this.page.set(1);
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.requests.set(await this.leaveAdminService.getAll());
    } finally {
      this.loading.set(false);
    }
    this.selectedIds.set(new Set());
    this.page.set(1);
  }

  toggleSelected(request: LeaveRequestAdmin): void {
    this.selectedIds.update((ids) => {
      const next = new Set(ids);
      if (next.has(request.id)) next.delete(request.id);
      else next.add(request.id);
      return next;
    });
  }

  toggleSelectAllPending(): void {
    this.selectedIds.set(this.allPendingSelected() ? new Set() : new Set(this.pendingRequests().map((r) => r.id)));
  }

  clearSelection(): void {
    this.selectedIds.set(new Set());
  }

  async bulkApprove(): Promise<void> {
    const ids = [...this.selectedIds()];
    if (ids.length === 0) return;

    this.bulkApproving.set(true);
    try {
      const results = await Promise.allSettled(ids.map((id) => this.leaveAdminService.approve(id)));
      const failed = results.filter((r) => r.status === 'rejected').length;
      if (failed === 0) this.toast.success(`Approved ${ids.length} leave request${ids.length === 1 ? '' : 's'}.`);
      else this.toast.error(`Approved ${ids.length - failed} of ${ids.length} — ${failed} failed.`);
      await this.refresh();
    } finally {
      this.bulkApproving.set(false);
    }
  }

  async bulkReject(): Promise<void> {
    const ids = [...this.selectedIds()];
    if (ids.length === 0) return;

    this.bulkRejecting.set(true);
    try {
      const results = await Promise.allSettled(ids.map((id) => this.leaveAdminService.reject(id)));
      const failed = results.filter((r) => r.status === 'rejected').length;
      if (failed === 0) this.toast.info(`Rejected ${ids.length} leave request${ids.length === 1 ? '' : 's'}.`);
      else this.toast.error(`Rejected ${ids.length - failed} of ${ids.length} — ${failed} failed.`);
      await this.refresh();
    } finally {
      this.bulkRejecting.set(false);
    }
  }

  confirmApprove(request: LeaveRequestAdmin): void {
    this.approveTarget.set(request);
  }

  dismissApprove(): void {
    this.approveTarget.set(null);
  }

  async approve(): Promise<void> {
    const request = this.approveTarget();
    if (!request) return;
    this.approveTarget.set(null);
    this.actingId.set(request.id);
    try {
      await this.leaveAdminService.approve(request.id);
      this.toast.success(`Approved ${request.employeeName}'s ${request.leaveType.toLowerCase()} leave.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not approve this request.');
    } finally {
      this.actingId.set(null);
    }
  }

  async reject(request: LeaveRequestAdmin): Promise<void> {
    this.actingId.set(request.id);
    try {
      await this.leaveAdminService.reject(request.id);
      this.toast.info(`Rejected ${request.employeeName}'s ${request.leaveType.toLowerCase()} leave.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not reject this request.');
    } finally {
      this.actingId.set(null);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  leaveDaysCount(request: LeaveRequestAdmin): number {
    return leaveDaysCount(request, this.workSchedule());
  }

  isSelected(request: LeaveRequestAdmin): boolean {
    return this.selectedIds().has(request.id);
  }

  exportCsv(): void {
    exportToCsv('leave-requests.csv', this.filteredRequests().map(r => ({
      Employee: r.employeeName,
      'Leave Type': r.leaveType,
      'Start Date': r.startDate.slice(0, 10),
      'End Date': r.endDate.slice(0, 10),
      Reason: r.reason ?? '',
      Status: r.status,
      'Requested At': r.requestedAt.slice(0, 10),
    })));
  }
}
