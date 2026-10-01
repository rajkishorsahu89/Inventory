import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Holiday, HolidayService } from './holiday.service';

const PAGE_SIZE = 20;

type ViewMode = 'list' | 'calendar';

interface CalendarDay {
  date: Date;
  inMonth: boolean;
  isToday: boolean;
  entries: Holiday[];
}

function toDateOnly(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate());
}

function isSameDate(a: Date, b: Date): boolean {
  return a.getTime() === b.getTime();
}

// "2026-09-18" parsed as local-calendar y/m/d, not through Date's UTC-based string
// parsing — same reasoning as leave-admin.component.ts's parseDateOnly. A holiday
// date is a pure calendar date with no time-of-day meaning, so it should never
// round-trip through UTC.
function parseDateOnly(value: string): Date {
  const [year, month, day] = value.split('-').map(Number);
  return new Date(year, month - 1, day);
}

const WEEKDAY_LABELS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];

@Component({
  selector: 'app-holidays',
  standalone: true,
  imports: [
    DatePipe, FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './holidays.component.html',
})
export class HolidaysComponent implements OnInit {
  private readonly holidayService = inject(HolidayService);
  private readonly toast = inject(ToastService);

  holidays = signal<Holiday[]>([]);
  loading = signal(true);

  addingHoliday = signal(false);
  addForm = { date: '', name: '' };
  addSaving = signal(false);

  editingId = signal<string | null>(null);
  readonly editingHoliday = computed(() => this.holidays().find(h => h.id === this.editingId()) ?? null);
  editingDate = '';
  editingName = '';
  saving = signal(false);
  deletingId = signal<string | null>(null);

  private readonly todayIso = new Date().toISOString().slice(0, 10);

  // Sorted client-side rather than assumed from the API, so the "next holiday"
  // summary and the past/upcoming split below are correct regardless of insertion
  // order.
  sortedHolidays = computed(() => [...this.holidays()].sort((a, b) => a.date.localeCompare(b.date)));

  nextHoliday = computed(() => this.sortedHolidays().find((h) => h.date >= this.todayIso) ?? null);
  upcomingCount = computed(() => this.sortedHolidays().filter((h) => h.date >= this.todayIso).length);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedHolidays = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedHolidays().slice(start, start + this.pageSize);
  });

  viewMode = signal<ViewMode>('list');
  readonly weekdayLabels = WEEKDAY_LABELS;
  currentMonth = signal(toDateOnly(new Date()));

  monthLabel = computed(() => this.currentMonth().toLocaleString('default', { month: 'long', year: 'numeric' }));

  calendarWeeks = computed<CalendarDay[][]>(() => {
    const month = this.currentMonth();
    const today = toDateOnly(new Date());
    const firstOfMonth = new Date(month.getFullYear(), month.getMonth(), 1);
    const gridStart = new Date(firstOfMonth);
    gridStart.setDate(gridStart.getDate() - firstOfMonth.getDay());

    const holidays = this.holidays();

    const days: CalendarDay[] = [];
    for (let i = 0; i < 42; i++) {
      const date = new Date(gridStart);
      date.setDate(gridStart.getDate() + i);
      const entries = holidays.filter((h) => isSameDate(parseDateOnly(h.date), date));
      days.push({ date, inMonth: date.getMonth() === month.getMonth(), isToday: isSameDate(date, today), entries });
    }

    const weeks: CalendarDay[][] = [];
    for (let i = 0; i < days.length; i += 7) weeks.push(days.slice(i, i + 7));
    return weeks;
  });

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

  daysUntil(dateIso: string): number {
    const oneDayMs = 24 * 60 * 60 * 1000;
    return Math.round((new Date(dateIso).getTime() - new Date(this.todayIso).getTime()) / oneDayMs);
  }

  isPast(dateIso: string): boolean {
    return dateIso < this.todayIso;
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.holidays.set(await this.holidayService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startAdd(): void {
    this.addForm = { date: '', name: '' };
    this.addingHoliday.set(true);
  }

  cancelAdd(): void {
    this.addingHoliday.set(false);
  }

  async add(): Promise<void> {
    if (!this.addForm.name.trim() || !this.addForm.date) return;
    this.addSaving.set(true);
    try {
      const id = await this.holidayService.add({ date: this.addForm.date, name: this.addForm.name.trim() });
      this.holidays.update((list) => [...list, { id, date: this.addForm.date, name: this.addForm.name.trim() }]);
      this.addingHoliday.set(false);
      this.toast.success('Holiday added.');
    } catch {
      this.toast.error('Could not add this holiday — a holiday may already exist on that date.');
    } finally {
      this.addSaving.set(false);
    }
  }

  startEdit(holiday: Holiday): void {
    this.editingId.set(holiday.id);
    this.editingDate = holiday.date;
    this.editingName = holiday.name;
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  async saveEdit(holiday: Holiday): Promise<void> {
    if (!this.editingName.trim() || !this.editingDate) return;

    this.saving.set(true);
    try {
      await this.holidayService.update(holiday.id, { date: this.editingDate, name: this.editingName.trim() });
      this.holidays.update((list) =>
        list.map((h) => (h.id === holiday.id ? { ...h, date: this.editingDate, name: this.editingName.trim() } : h)),
      );
      this.editingId.set(null);
      this.toast.success('Holiday updated.');
    } catch {
      this.toast.error('Could not update this holiday.');
    } finally {
      this.saving.set(false);
    }
  }

  async remove(holiday: Holiday): Promise<void> {
    this.deletingId.set(holiday.id);
    try {
      await this.holidayService.delete(holiday.id);
      this.holidays.update((list) => list.filter((h) => h.id !== holiday.id));
      this.toast.success('Holiday deleted.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not delete this holiday.');
    } finally {
      this.deletingId.set(null);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
