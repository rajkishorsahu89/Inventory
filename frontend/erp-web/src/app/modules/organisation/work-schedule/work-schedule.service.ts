import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface WorkSchedule {
  workingDays: number[]; // DayOfWeek: 0=Sun, 1=Mon … 6=Sat
}

@Injectable({ providedIn: 'root' })
export class WorkScheduleService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation/work-schedule`;

  private _cache: WorkSchedule | null = null;

  get(): Promise<WorkSchedule> {
    return firstValueFrom(this.http.get<WorkSchedule>(this.baseUrl));
  }

  /** Cached for use across modules — call once at app bootstrap or module init. */
  async getCached(): Promise<WorkSchedule> {
    if (!this._cache) this._cache = await this.get();
    return this._cache;
  }

  invalidateCache(): void {
    this._cache = null;
  }

  update(schedule: WorkSchedule): Promise<void> {
    this.invalidateCache();
    return firstValueFrom(this.http.put<void>(this.baseUrl, schedule));
  }

  /** Returns true if the given JS Date falls on a working day. */
  isWorkingDay(schedule: WorkSchedule, date: Date): boolean {
    return schedule.workingDays.includes(date.getDay());
  }
}
