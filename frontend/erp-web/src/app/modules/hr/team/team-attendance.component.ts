import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { MyTeamService, TeamAttendanceRecord, DirectReport } from './my-team.service';

function toIso(d: Date): string {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

function addDays(d: Date, n: number): Date {
  const r = new Date(d);
  r.setDate(r.getDate() + n);
  return r;
}

function startOfWeek(d: Date): Date {
  const r = new Date(d);
  r.setDate(r.getDate() - r.getDay() + 1); // Monday
  return r;
}

@Component({
  selector: 'app-team-attendance',
  standalone: true,
  imports: [DatePipe, BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './team-attendance.component.html',
})
export class TeamAttendanceComponent implements OnInit {
  private readonly teamSvc = inject(MyTeamService);

  loading = signal(true);
  members = signal<DirectReport[]>([]);
  weekStart = signal(startOfWeek(new Date()));

  // date → records map
  attendanceByDate = signal<Record<string, TeamAttendanceRecord[]>>({});

  weekDays = computed(() =>
    Array.from({ length: 5 }, (_, i) => addDays(this.weekStart(), i))
  );

  weekLabel = computed(() => {
    const days = this.weekDays();
    const opts: Intl.DateTimeFormatOptions = { month: 'short', day: 'numeric' };
    return `${days[0].toLocaleDateString('en-IN', opts)} – ${days[4].toLocaleDateString('en-IN', opts)}`;
  });

  presentToday = computed(() => {
    const today = toIso(new Date());
    return (this.attendanceByDate()[today] ?? []).length;
  });

  async ngOnInit(): Promise<void> {
    this.members.set(await this.teamSvc.getDirectReports().catch(() => []));
    await this.loadWeek();
  }

  async loadWeek(): Promise<void> {
    this.loading.set(true);
    const days = this.weekDays();
    const results = await Promise.all(
      days.map(d => this.teamSvc.getAttendance(toIso(d)).catch(() => []))
    );
    const map: Record<string, TeamAttendanceRecord[]> = {};
    days.forEach((d, i) => { map[toIso(d)] = results[i]; });
    this.attendanceByDate.set(map);
    this.loading.set(false);
  }

  prevWeek(): void {
    this.weekStart.set(addDays(this.weekStart(), -7));
    this.loadWeek();
  }

  nextWeek(): void {
    this.weekStart.set(addDays(this.weekStart(), 7));
    this.loadWeek();
  }

  recordFor(employeeId: string, date: Date): TeamAttendanceRecord | null {
    const iso = toIso(date);
    return (this.attendanceByDate()[iso] ?? []).find(r => r.employeeId === employeeId) ?? null;
  }

  cellTone(record: TeamAttendanceRecord | null, date: Date): BadgeTone {
    if (date > new Date()) return 'neutral';
    if (!record) return 'danger';
    if ((record.lateByMinutes ?? 0) > 0) return 'warning';
    return 'success';
  }

  cellLabel(record: TeamAttendanceRecord | null, date: Date): string {
    if (date > new Date()) return '—';
    if (!record) return 'Absent';
    if ((record.lateByMinutes ?? 0) > 0) return `Late ${record.lateByMinutes}m`;
    return 'Present';
  }
}
