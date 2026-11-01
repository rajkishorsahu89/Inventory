import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { AttendanceRecord, EssService, MyShiftEntry } from './ess.service';

function toIso(d: Date): string {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

function todayIso(): string {
  return toIso(new Date());
}

function weekBounds(): { from: string; to: string } {
  const now = new Date();
  const day = now.getDay(); // 0 = Sun
  const mon = new Date(now);
  mon.setDate(now.getDate() - ((day + 6) % 7)); // Monday
  const sun = new Date(mon);
  sun.setDate(mon.getDate() + 6); // Sunday
  return { from: toIso(mon), to: toIso(sun) };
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
  shiftEntries = signal<MyShiftEntry[]>([]);
  confirmAction = signal<'check-in' | 'check-out' | null>(null);
  locationPermission = signal<'granted' | 'denied' | 'prompt' | 'unavailable'>('prompt');

  readonly weekDays: Date[] = (() => {
    const { from } = weekBounds();
    return Array.from({ length: 7 }, (_, i) => {
      const d = new Date(from);
      d.setDate(d.getDate() + i);
      return d;
    });
  })();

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

  readonly liveHours = computed(() => {
    const r = this.todayRecord();
    if (!r) return '—';
    const diff = Date.now() - new Date(r.checkInAt).getTime();
    const h = Math.floor(diff / 3_600_000);
    const m = Math.floor((diff % 3_600_000) / 60_000);
    return h > 0 ? `${h}h ${m}m` : `${m}m`;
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
    const { from, to } = weekBounds();
    const [, shifts] = await Promise.all([
      this.refresh(),
      this.ess.getMyShiftRota(from, to),
    ]);
    this.shiftEntries.set(shifts);
    this.loading.set(false);
    this.checkLocationPermission();
  }

  private checkLocationPermission(): void {
    if (!navigator.geolocation) { this.locationPermission.set('unavailable'); return; }
    if (!navigator.permissions) return;
    navigator.permissions.query({ name: 'geolocation' }).then(status => {
      this.locationPermission.set(status.state as 'granted' | 'denied' | 'prompt');
      status.onchange = () => this.locationPermission.set(status.state as 'granted' | 'denied' | 'prompt');
    }).catch(() => {});
  }

  private async refresh(): Promise<void> {
    this.records.set(await this.ess.getMyAttendance());
  }

  getShiftForDay(day: Date): MyShiftEntry | null {
    const iso = toIso(day);
    return this.shiftEntries().find(e => e.date === iso) ?? null;
  }

  isToday(day: Date): boolean {
    return toIso(day) === this.today;
  }

  promptCheckIn(): void { this.confirmAction.set('check-in'); }
  promptCheckOut(): void { this.confirmAction.set('check-out'); }
  cancelConfirm(): void { this.confirmAction.set(null); }

  async confirmCheckIn(): Promise<void> {
    this.confirmAction.set(null);
    this.actionLoading.set(true);
    try {
      const coords = await this.getGpsCoords();
      await this.ess.checkIn(coords ?? undefined);
      await this.refresh();
      this.toast.success('Checked in.');
    } catch (err) {
      if (err instanceof Error && err.message === 'location_denied') {
        this.toast.error('Location access is blocked. To enable it: click the lock icon in your browser address bar → Site settings → Allow Location.');
      } else {
        const msg = err instanceof HttpErrorResponse && typeof err.error?.error === 'string'
          ? err.error.error
          : 'Could not check in.';
        this.toast.error(msg);
      }
    } finally {
      this.actionLoading.set(false);
    }
  }

  private getGpsCoords(): Promise<{ latitude: number; longitude: number } | null> {
    return new Promise((resolve, reject) => {
      if (!navigator.geolocation) { resolve(null); return; }
      navigator.geolocation.getCurrentPosition(
        (pos) => {
          this.locationPermission.set('granted');
          resolve({ latitude: pos.coords.latitude, longitude: pos.coords.longitude });
        },
        (err) => {
          if (err.code === GeolocationPositionError.PERMISSION_DENIED) {
            this.locationPermission.set('denied');
            reject(new Error('location_denied'));
          } else {
            resolve(null);
          }
        },
        { timeout: 8000, maximumAge: 60_000 },
      );
    });
  }

  async confirmCheckOut(): Promise<void> {
    this.confirmAction.set(null);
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
