import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { LeaveAdminService, LeaveRequestAdmin } from './leave-admin.service';

function toDateOnly(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate());
}

function parseDateOnly(s: string): Date {
  const [y, m, d] = s.split('-').map(Number);
  return new Date(y, m - 1, d);
}

function isSameDate(a: Date, b: Date): boolean {
  return a.getTime() === b.getTime();
}

const TYPE_COLORS: Record<string, string> = {
  Annual: '#4f46e5',
  Sick: '#16a34a',
  Casual: '#d97706',
  Maternity: '#db2777',
  Paternity: '#0ea5e9',
  Unpaid: '#7c3aed',
};

const WEEKDAY_LABELS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

export interface CalendarDay {
  date: Date;
  inMonth: boolean;
  isToday: boolean;
  entries: LeaveRequestAdmin[];
}

@Component({
  selector: 'app-leave-calendar',
  standalone: true,
  imports: [DatePipe, RouterLink, ButtonComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './leave-calendar.component.html',
})
export class LeaveCalendarComponent implements OnInit {
  private readonly leaveAdmin = inject(LeaveAdminService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Leave', routerLink: '/hr/leave' }, { label: 'Calendar' }];
  readonly weekdayLabels = WEEKDAY_LABELS;

  loading = signal(true);
  requests = signal<LeaveRequestAdmin[]>([]);
  currentMonth = signal(toDateOnly(new Date()));
  selectedDay = signal<CalendarDay | null>(null);

  readonly monthLabel = computed(() =>
    this.currentMonth().toLocaleString('default', { month: 'long', year: 'numeric' }),
  );

  readonly leaveTypes = computed(() => {
    const types = new Set(this.requests().map((r) => r.leaveType));
    return [...types];
  });

  readonly visibleRequests = computed(() =>
    this.requests().filter((r) => r.status === 'Approved' || r.status === 'Pending'),
  );

  readonly calendarWeeks = computed<CalendarDay[][]>(() => {
    const month = this.currentMonth();
    const today = toDateOnly(new Date());
    const firstOfMonth = new Date(month.getFullYear(), month.getMonth(), 1);
    const gridStart = new Date(firstOfMonth);
    gridStart.setDate(gridStart.getDate() - firstOfMonth.getDay());

    const relevant = this.visibleRequests();
    const days: CalendarDay[] = [];

    for (let i = 0; i < 42; i++) {
      const date = new Date(gridStart);
      date.setDate(gridStart.getDate() + i);
      const entries = relevant.filter(
        (r) => date >= parseDateOnly(r.startDate) && date <= parseDateOnly(r.endDate),
      );
      days.push({ date, inMonth: date.getMonth() === month.getMonth(), isToday: isSameDate(date, today), entries });
    }

    const weeks: CalendarDay[][] = [];
    for (let i = 0; i < days.length; i += 7) weeks.push(days.slice(i, i + 7));
    return weeks;
  });

  readonly onLeaveToday = computed(() => {
    const today = toDateOnly(new Date());
    return this.visibleRequests().filter(
      (r) => parseDateOnly(r.startDate) <= today && parseDateOnly(r.endDate) >= today,
    );
  });

  async ngOnInit(): Promise<void> {
    try {
      this.requests.set(await this.leaveAdmin.getAll());
    } catch {
      this.toast.error('Could not load leave requests.');
    }
    this.loading.set(false);
  }

  changeMonth(delta: number): void {
    const m = this.currentMonth();
    this.currentMonth.set(toDateOnly(new Date(m.getFullYear(), m.getMonth() + delta, 1)));
  }

  goToToday(): void {
    this.currentMonth.set(toDateOnly(new Date(new Date().getFullYear(), new Date().getMonth(), 1)));
  }

  selectDay(day: CalendarDay): void {
    if (day.entries.length === 0) { this.selectedDay.set(null); return; }
    const cur = this.selectedDay();
    this.selectedDay.set(cur && isSameDate(cur.date, day.date) ? null : day);
  }

  colorForType(type: string): string {
    return TYPE_COLORS[type] ?? '#6b7280';
  }

  statusTone(status: string): BadgeTone {
    if (status === 'Approved') return 'success';
    if (status === 'Pending') return 'warning';
    return 'neutral';
  }
}
