import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { exportToCsv } from '../../../shared/utils/csv-export';
import { Holiday, HolidayService } from '../holidays/holiday.service';
import { LeaveAdminService, LeaveRequestAdmin } from '../leave/leave-admin.service';
import { BiometricDevice, BiometricDeviceService } from '../../organisation/biometric-devices/biometric-device.service';
import { AttendanceAdminService, AttendanceRecordAdmin, AttendanceSession } from './attendance-admin.service';

export interface WeekDayInfo {
  iso: string;
  label: string;
  dayNumber: number;
  isToday: boolean;
  isHoliday: boolean;
  holidayName: string | null;
  presentCount: number;
  leaveCount: number;
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

function toIso(d: Date): string {
  return d.toISOString().slice(0, 10);
}

// Monday-start week, independent of the browser locale's own week-start
// convention — this is an org-wide admin view, so it should look the same
// for every viewer regardless of their browser settings.
function mondayOf(dateIso: string): Date {
  const d = new Date(`${dateIso}T00:00:00`);
  const day = d.getDay();
  const diff = day === 0 ? -6 : 1 - day;
  d.setDate(d.getDate() + diff);
  return d;
}

const PAGE_SIZE = 20;

// Matches the "Still working"/"Checked out" stat-card tones (accent/success)
// above — a <canvas> chart can't resolve the app's CSS custom properties, so
// the same two colors are spelled out again here as hex.
const STATUS_CHART_COLORS = ['#7c3aed', '#16a34a'];

@Component({
  selector: 'app-attendance-admin',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    PageHeaderComponent,
    PaginationComponent,
    SkeletonComponent,
    StatCardComponent,
    BaseChartDirective,
  ],
  templateUrl: './attendance-admin.component.html',
})
export class AttendanceAdminComponent implements OnInit {
  private readonly attendanceAdminService = inject(AttendanceAdminService);
  private readonly holidayService = inject(HolidayService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly biometricDeviceService = inject(BiometricDeviceService);

  date = today();
  records = signal<AttendanceRecordAdmin[]>([]);
  loading = signal(true);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedRecords = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.records().slice(start, start + this.pageSize);
  });

  checkedInCount = computed(() => this.records().length);
  checkedOutCount = computed(() => this.records().filter((r) => r.checkOutAt).length);
  stillInCount = computed(() => this.records().filter((r) => !r.checkOutAt).length);
  lateCount = computed(() => this.records().filter((r) => r.lateByMinutes !== null).length);

  hasStatusChartData = computed(() => this.checkedInCount() > 0);

  statusChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: ['Still working', 'Checked out'],
    datasets: [{
      data: [this.stillInCount(), this.checkedOutCount()],
      backgroundColor: STATUS_CHART_COLORS,
      borderWidth: 0,
    }],
  }));

  doughnutChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12 } } },
  };

  expandedRecordId = signal<string | null>(null);
  sessions = signal<AttendanceSession[]>([]);
  sessionsLoading = signal(false);

  // Biometric sync status — an optional strip, hidden entirely for tenants
  // with no devices registered (attendance entirely web/manual) rather than
  // showing an empty or permission-denied section.
  devices = signal<BiometricDevice[]>([]);
  devicesAvailable = signal(true);
  showDeviceStatus = computed(() => this.devicesAvailable() && this.devices().length > 0);
  enabledDeviceCount = computed(() => this.devices().filter((d) => d.isEnabled).length);
  staleDeviceCount = computed(() => this.devices().filter((d) => d.isEnabled && d.isStale).length);
  lastSyncedAt = computed<string | null>(() => {
    const timestamps = this.devices().map((d) => d.lastSyncedAt).filter((t): t is string => !!t);
    return timestamps.length === 0 ? null : timestamps.reduce((latest, t) => (t > latest ? t : latest));
  });

  // The weekly calendar strip. Present counts come straight from a day's
  // attendance records; "on leave" from approved leave requests spanning that
  // day; holidays from the org holiday list. There's deliberately no "Absent"
  // count here — the backend has no per-employee working-day/week-off model,
  // so a naive (headcount - present - leave) figure would misreport every
  // Saturday/Sunday as mass absenteeism.
  private holidays = signal<Holiday[]>([]);
  private approvedLeave = signal<LeaveRequestAdmin[]>([]);
  weekDays = signal<WeekDayInfo[]>([]);
  weekLoading = signal(true);

  weekRangeLabel = computed(() => {
    const days = this.weekDays();
    if (days.length === 0) return '';
    const start = new Date(`${days[0].iso}T00:00:00`);
    const end = new Date(`${days[6].iso}T00:00:00`);
    const startLabel = start.toLocaleDateString(undefined, { month: 'short', day: 'numeric' });
    const endLabel = end.toLocaleDateString(undefined, { month: 'short', day: 'numeric' });
    return `${startLabel} – ${endLabel}, ${end.getFullYear()}`;
  });

  async ngOnInit(): Promise<void> {
    await Promise.all([
      this.refresh(),
      this.loadDevices(),
      this.loadStaticCalendarData().then(() => this.loadWeek()),
    ]);
  }

  private async loadDevices(): Promise<void> {
    try {
      this.devices.set(await this.biometricDeviceService.getAll());
    } catch {
      this.devicesAvailable.set(false);
    }
  }

  private async loadStaticCalendarData(): Promise<void> {
    try {
      const [holidays, leave] = await Promise.all([this.holidayService.getAll(), this.leaveAdminService.getAll()]);
      this.holidays.set(holidays);
      this.approvedLeave.set(leave.filter((l) => l.status === 'Approved'));
    } catch {
      this.holidays.set([]);
      this.approvedLeave.set([]);
    }
  }

  private isInLoadedWeek(iso: string): boolean {
    const days = this.weekDays();
    return days.length > 0 && iso >= days[0].iso && iso <= days[6].iso;
  }

  async loadWeek(): Promise<void> {
    this.weekLoading.set(true);
    try {
      const monday = mondayOf(this.date);
      const isoDates = Array.from({ length: 7 }, (_, i) => {
        const d = new Date(monday);
        d.setDate(monday.getDate() + i);
        return toIso(d);
      });

      const counts = await Promise.all(
        isoDates.map((iso) => this.attendanceAdminService.getForDate(iso).then((r) => r.length).catch(() => 0)),
      );

      const holidayByDate = new Map(this.holidays().map((h) => [h.date, h.name]));
      const leave = this.approvedLeave();
      const todayIso = today();

      this.weekDays.set(
        isoDates.map((iso, i) => {
          const dateObj = new Date(`${iso}T00:00:00`);
          return {
            iso,
            label: dateObj.toLocaleDateString(undefined, { weekday: 'short' }),
            dayNumber: dateObj.getDate(),
            isToday: iso === todayIso,
            isHoliday: holidayByDate.has(iso),
            holidayName: holidayByDate.get(iso) ?? null,
            presentCount: counts[i],
            leaveCount: leave.filter((l) => iso >= l.startDate && iso <= l.endDate).length,
          };
        }),
      );
    } finally {
      this.weekLoading.set(false);
    }
  }

  async goToDate(iso: string): Promise<void> {
    const needsWeekReload = !this.isInLoadedWeek(iso);
    this.date = iso;
    this.page.set(1);
    await Promise.all([this.refresh(), ...(needsWeekReload ? [this.loadWeek()] : [])]);
  }

  async goToPreviousWeek(): Promise<void> {
    await this.shiftWeek(-7);
  }

  async goToNextWeek(): Promise<void> {
    await this.shiftWeek(7);
  }

  async goToToday(): Promise<void> {
    await this.goToDate(today());
  }

  private async shiftWeek(deltaDays: number): Promise<void> {
    const base = new Date(`${this.date}T00:00:00`);
    base.setDate(base.getDate() + deltaDays);
    await this.goToDate(toIso(base));
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.records.set(await this.attendanceAdminService.getForDate(this.date));
    } finally {
      this.loading.set(false);
    }
  }

  // Lazily fetches the session breakdown only when a multi-session row is
  // expanded — a normal single-session day never needs this call.
  async toggleSessions(record: AttendanceRecordAdmin): Promise<void> {
    if (this.expandedRecordId() === record.id) {
      this.expandedRecordId.set(null);
      return;
    }

    this.expandedRecordId.set(record.id);
    this.sessionsLoading.set(true);
    try {
      this.sessions.set(await this.attendanceAdminService.getSessions(record.id));
    } finally {
      this.sessionsLoading.set(false);
    }
  }

  exportCsv(): void {
    const rows = this.records().map((r) => ({
      Employee: r.employeeName,
      Date: r.date,
      'Check in': r.checkInAt,
      'Check out': r.checkOutAt ?? '',
      Source: r.source,
      Sessions: r.sessionCount,
      'Late (min)': r.lateByMinutes ?? '',
    }));
    exportToCsv(`attendance-${this.date}.csv`, rows);
  }
}
