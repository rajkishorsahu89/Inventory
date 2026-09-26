import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { LeaveAdminService, LeaveRequestAdmin } from './leave-admin.service';

type LeaveFilter = 'pending' | 'all';
type ViewMode = 'list' | 'calendar';
const PAGE_SIZE = 20;

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

interface CalendarDay {
  date: Date;
  inMonth: boolean;
  isToday: boolean;
  entries: LeaveRequestAdmin[];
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

const WEEKDAY_LABELS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

@Component({
  selector: 'app-leave-admin',
  standalone: true,
  imports: [
    RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent,
    PaginationComponent, SkeletonComponent,
  ],
  templateUrl: './leave-admin.component.html',
})
export class LeaveAdminComponent implements OnInit {
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly toast = inject(ToastService);

  requests = signal<LeaveRequestAdmin[]>([]);
  loading = signal(true);
  filter = signal<LeaveFilter>('pending');
  actingId = signal<string | null>(null);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedRequests = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.requests().slice(start, start + this.pageSize);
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

  // Independent of the list view's pending/all filter — the calendar always shows
  // the full picture (it needs Approved leave regardless of what the list is
  // currently filtered to), fetched once, lazily, the first time Calendar is opened.
  viewMode = signal<ViewMode>('list');
  readonly weekdayLabels = WEEKDAY_LABELS;
  calendarRequests = signal<LeaveRequestAdmin[] | null>(null);
  calendarLoading = signal(false);
  currentMonth = signal(toDateOnly(new Date()));

  monthLabel = computed(() => this.currentMonth().toLocaleString('default', { month: 'long', year: 'numeric' }));

  calendarWeeks = computed<CalendarDay[][]>(() => {
    const month = this.currentMonth();
    const today = toDateOnly(new Date());
    const firstOfMonth = new Date(month.getFullYear(), month.getMonth(), 1);
    const gridStart = new Date(firstOfMonth);
    gridStart.setDate(gridStart.getDate() - firstOfMonth.getDay());

    // Only Approved/Pending leave shows on the calendar — Rejected/Cancelled
    // requests never actually took anyone out of the office, so they'd just be
    // noise here (the list view above is still where those are visible).
    const relevant = (this.calendarRequests() ?? []).filter((r) => r.status === 'Approved' || r.status === 'Pending');

    const days: CalendarDay[] = [];
    for (let i = 0; i < 42; i++) {
      const date = new Date(gridStart);
      date.setDate(gridStart.getDate() + i);
      const entries = relevant.filter((r) => date >= parseDateOnly(r.startDate) && date <= parseDateOnly(r.endDate));
      days.push({ date, inMonth: date.getMonth() === month.getMonth(), isToday: isSameDate(date, today), entries });
    }

    const weeks: CalendarDay[][] = [];
    for (let i = 0; i < days.length; i += 7) weeks.push(days.slice(i, i + 7));
    return weeks;
  });

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async setViewMode(mode: ViewMode): Promise<void> {
    this.viewMode.set(mode);
    if (mode === 'calendar' && this.calendarRequests() === null) {
      this.calendarLoading.set(true);
      try {
        this.calendarRequests.set(await this.leaveAdminService.getAll());
      } finally {
        this.calendarLoading.set(false);
      }
    }
  }

  changeMonth(delta: number): void {
    const month = this.currentMonth();
    this.currentMonth.set(toDateOnly(new Date(month.getFullYear(), month.getMonth() + delta, 1)));
  }

  goToCurrentMonth(): void {
    this.currentMonth.set(toDateOnly(new Date(new Date().getFullYear(), new Date().getMonth(), 1)));
  }

  async setFilter(filter: LeaveFilter): Promise<void> {
    this.filter.set(filter);
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.requests.set(
        this.filter() === 'pending' ? await this.leaveAdminService.getPending() : await this.leaveAdminService.getAll()
      );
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
      this.calendarRequests.set(null);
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
      this.calendarRequests.set(null);
      await this.refresh();
    } finally {
      this.bulkRejecting.set(false);
    }
  }

  async approve(request: LeaveRequestAdmin): Promise<void> {
    this.actingId.set(request.id);
    try {
      await this.leaveAdminService.approve(request.id);
      this.toast.success(`Approved ${request.employeeName}'s ${request.leaveType.toLowerCase()} leave.`);
      this.calendarRequests.set(null);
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
      this.calendarRequests.set(null);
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

  isSelected(request: LeaveRequestAdmin): boolean {
    return this.selectedIds().has(request.id);
  }
}
