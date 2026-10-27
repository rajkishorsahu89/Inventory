import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { AttendanceRecord, EssService } from './ess.service';

function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

function hoursLabel(checkInAt: string, checkOutAt: string | null): string {
  if (!checkOutAt) return '—';
  const diff = new Date(checkOutAt).getTime() - new Date(checkInAt).getTime();
  const h = Math.floor(diff / 3_600_000);
  const m = Math.floor((diff % 3_600_000) / 60_000);
  return h > 0 ? `${h}h ${m}m` : `${m}m`;
}

@Component({
  selector: 'app-my-attendance',
  standalone: true,
  imports: [
    DatePipe,
    ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './my-attendance.component.html',
})
export class MyAttendanceComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  actionLoading = signal(false);
  records = signal<AttendanceRecord[]>([]);

  readonly today = todayIso();

  readonly todayRecord = computed(() =>
    this.records().find((r) => r.date === this.today) ?? null,
  );

  readonly checkedIn = computed(() => {
    const r = this.todayRecord();
    return r !== null && r.checkOutAt === null;
  });

  readonly thisMonthCount = computed(() => {
    const [y, m] = this.today.split('-').map(Number);
    return this.records().filter((r) => {
      const [ry, rm] = r.date.split('-').map(Number);
      return ry === y && rm === m;
    }).length;
  });

  readonly avgHours = computed(() => {
    const completed = this.records().filter((r) => r.checkOutAt);
    if (completed.length === 0) return '—';
    const total = completed.reduce((sum, r) => {
      return sum + (new Date(r.checkOutAt!).getTime() - new Date(r.checkInAt).getTime());
    }, 0);
    const avg = total / completed.length;
    const h = Math.floor(avg / 3_600_000);
    const mins = Math.floor((avg % 3_600_000) / 60_000);
    return `${h}h ${mins}m`;
  });

  hoursLabel = hoursLabel;

  async ngOnInit(): Promise<void> {
    await this.refresh();
    this.loading.set(false);
  }

  private async refresh(): Promise<void> {
    this.records.set(await this.ess.getMyAttendance());
  }

  async checkIn(): Promise<void> {
    this.actionLoading.set(true);
    try {
      await this.ess.checkIn();
      await this.refresh();
      this.toast.success('Checked in.');
    } catch {
      this.toast.error('Could not check in.');
    } finally {
      this.actionLoading.set(false);
    }
  }

  async checkOut(): Promise<void> {
    this.actionLoading.set(true);
    try {
      await this.ess.checkOut();
      await this.refresh();
      this.toast.success('Checked out.');
    } catch {
      this.toast.error('Could not check out.');
    } finally {
      this.actionLoading.set(false);
    }
  }
}
