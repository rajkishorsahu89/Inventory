import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Holiday, HolidayService } from '../holidays/holiday.service';
import { LeaveAdminService, LeaveRequestAdmin } from '../leave/leave-admin.service';
import { Training, TrainingService } from '../training/training.service';

function parseDateOnly(s: string): Date {
  const [y, m, d] = s.split('-').map(Number);
  return new Date(y, m - 1, d);
}

function isoDate(d: Date): string {
  return (
    d.getFullYear() +
    '-' + String(d.getMonth() + 1).padStart(2, '0') +
    '-' + String(d.getDate()).padStart(2, '0')
  );
}

interface CalendarDay {
  iso: string;
  day: number;
  currentMonth: boolean;
  isToday: boolean;
  holiday: Holiday | null;
  approvedCount: number;
  pendingCount: number;
  trainingCount: number;
}

interface DayDetail {
  holiday: Holiday | null;
  approved: LeaveRequestAdmin[];
  pending: LeaveRequestAdmin[];
  trainings: Training[];
}

@Component({
  selector: 'app-hr-calendar',
  standalone: true,
  imports: [
    DatePipe,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './hr-calendar.component.html',
})
export class HrCalendarComponent implements OnInit {
  private readonly holidayService = inject(HolidayService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly trainingService = inject(TrainingService);

  loading = signal(true);
  holidays = signal<Holiday[]>([]);
  leave = signal<LeaveRequestAdmin[]>([]);
  trainings = signal<Training[]>([]);

  calendarYear = signal(new Date().getFullYear());
  calendarMonth = signal(new Date().getMonth());
  selectedIso = signal<string | null>(null);

  readonly todayIso = isoDate(new Date());

  readonly calendarTitle = computed(() => {
    const d = new Date(this.calendarYear(), this.calendarMonth(), 1);
    return d.toLocaleString('en-US', { month: 'long', year: 'numeric' });
  });

  private readonly eventMap = computed(() => {
    const map = new Map<string, DayDetail>();

    const entry = (iso: string): DayDetail => {
      if (!map.has(iso)) map.set(iso, { holiday: null, approved: [], pending: [], trainings: [] });
      return map.get(iso)!;
    };

    for (const h of this.holidays()) {
      entry(h.date).holiday = h;
    }

    for (const l of this.leave()) {
      if (l.status !== 'Approved' && l.status !== 'Pending') continue;
      const cursor = parseDateOnly(l.startDate);
      const end = parseDateOnly(l.endDate);
      while (cursor <= end) {
        const e = entry(isoDate(cursor));
        if (l.status === 'Approved') e.approved.push(l);
        else e.pending.push(l);
        cursor.setDate(cursor.getDate() + 1);
      }
    }

    for (const t of this.trainings()) {
      if (t.scheduledDate) entry(t.scheduledDate).trainings.push(t);
    }

    return map;
  });

  readonly calendarWeeks = computed<CalendarDay[][]>(() => {
    const year = this.calendarYear();
    const month = this.calendarMonth();
    const map = this.eventMap();
    const startOffset = new Date(year, month, 1).getDay();
    const cursor = new Date(year, month, 1 - startOffset);
    const weeks: CalendarDay[][] = [];

    for (let w = 0; w < 6; w++) {
      const week: CalendarDay[] = [];
      for (let d = 0; d < 7; d++) {
        const iso = isoDate(cursor);
        const detail = map.get(iso);
        week.push({
          iso,
          day: cursor.getDate(),
          currentMonth: cursor.getMonth() === month,
          isToday: iso === this.todayIso,
          holiday: detail?.holiday ?? null,
          approvedCount: detail?.approved.length ?? 0,
          pendingCount: detail?.pending.length ?? 0,
          trainingCount: detail?.trainings.length ?? 0,
        });
        cursor.setDate(cursor.getDate() + 1);
      }
      weeks.push(week);
    }
    return weeks;
  });

  readonly selectedDetail = computed<DayDetail | null>(() => {
    const iso = this.selectedIso();
    return iso ? (this.eventMap().get(iso) ?? null) : null;
  });

  readonly totalHolidays = computed(() =>
    this.holidays().filter((h) => {
      const d = parseDateOnly(h.date);
      return d.getFullYear() === this.calendarYear() && d.getMonth() === this.calendarMonth();
    }).length,
  );

  readonly totalOnLeave = computed(() => {
    const year = this.calendarYear();
    const month = this.calendarMonth();
    const monthStart = new Date(year, month, 1);
    const monthEnd = new Date(year, month + 1, 0);
    return new Set(
      this.leave()
        .filter((l) => l.status === 'Approved')
        .filter((l) => parseDateOnly(l.endDate) >= monthStart && parseDateOnly(l.startDate) <= monthEnd)
        .map((l) => l.employeeId),
    ).size;
  });

  readonly totalTrainingThisMonth = computed(() => {
    const year = this.calendarYear();
    const month = this.calendarMonth();
    return this.trainings().filter((t) => {
      if (!t.scheduledDate) return false;
      const d = parseDateOnly(t.scheduledDate);
      return d.getFullYear() === year && d.getMonth() === month;
    }).length;
  });

  prevMonth(): void {
    if (this.calendarMonth() === 0) {
      this.calendarMonth.set(11);
      this.calendarYear.update((y) => y - 1);
    } else {
      this.calendarMonth.update((m) => m - 1);
    }
    this.selectedIso.set(null);
  }

  nextMonth(): void {
    if (this.calendarMonth() === 11) {
      this.calendarMonth.set(0);
      this.calendarYear.update((y) => y + 1);
    } else {
      this.calendarMonth.update((m) => m + 1);
    }
    this.selectedIso.set(null);
  }

  goToToday(): void {
    this.calendarYear.set(new Date().getFullYear());
    this.calendarMonth.set(new Date().getMonth());
    this.selectedIso.set(this.todayIso);
  }

  selectDay(iso: string): void {
    this.selectedIso.set(this.selectedIso() === iso ? null : iso);
  }

  leaveTone(status: string): BadgeTone {
    return status === 'Approved' ? 'success' : 'warning';
  }

  async ngOnInit(): Promise<void> {
    const [holidays, leave, trainings] = await Promise.allSettled([
      this.holidayService.getAll(),
      this.leaveAdminService.getAll(),
      this.trainingService.getAll(),
    ]);
    if (holidays.status === 'fulfilled') this.holidays.set(holidays.value);
    if (leave.status === 'fulfilled') this.leave.set(leave.value);
    if (trainings.status === 'fulfilled') this.trainings.set(trainings.value);
    this.loading.set(false);
  }
}
