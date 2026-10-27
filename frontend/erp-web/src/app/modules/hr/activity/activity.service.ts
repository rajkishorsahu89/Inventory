import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface EmployeeActivityDto {
  employeeId: string;
  employeeName: string;
  photoUrl: string | null;
  department: string | null;
  designation: string | null;
  isOnline: boolean;
  isActive: boolean;
  currentPage: string | null;
  appName: string | null;
  windowTitle: string | null;
  lastSeenAt: string | null;
  activeSecondsToday: number;
  idleSecondsToday: number;
}

export interface AppActivityDto {
  appName: string;
  activeSeconds: number;
}

export interface ActivitySummaryDto {
  employeeId: string;
  employeeName: string;
  date: string;
  activeSeconds: number;
  idleSeconds: number;
  lastSeenAt: string | null;
}

export interface DashboardResponse {
  enabled: boolean;
  employees: EmployeeActivityDto[];
}

export interface MyActivityResponse {
  enabled: boolean;
  records: ActivitySummaryDto[];
  appActivitiesToday: AppActivityDto[];
}

export interface DayDetailDto {
  date: string;
  activeSeconds: number;
  idleSeconds: number;
  apps: AppActivityDto[];
}

export interface EmployeeDetailResponse {
  employeeId: string;
  employeeName: string;
  designation: string | null;
  department: string | null;
  photoUrl: string | null;
  isOnline: boolean;
  isActive: boolean;
  lastSeenAt: string | null;
  currentPage: string | null;
  appName: string | null;
  windowTitle: string | null;
  activeSecondsToday: number;
  idleSecondsToday: number;
  records: ActivitySummaryDto[];
  appActivitiesToday: AppActivityDto[];
}

@Injectable({ providedIn: 'root' })
export class ActivityService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/hr/activity`;

  sendHeartbeat(isActive: boolean, pageRoute: string, appName?: string | null, windowTitle?: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/heartbeat`, { isActive, pageRoute, appName, windowTitle }));
  }

  async getCurrentWindowActivity(): Promise<{ appName: string; windowTitle: string } | null> {
    try {
      const AW = '/aw-proxy';
      const bucketsResp = await fetch(`${AW}/api/0/buckets/`);
      if (!bucketsResp.ok) return null;
      const buckets: Record<string, unknown> = await bucketsResp.json();
      const winBucket = Object.keys(buckets).find(k => k.startsWith('aw-watcher-window_'));
      if (!winBucket) return null;
      const eventsResp = await fetch(`${AW}/api/0/buckets/${winBucket}/events?limit=1`);
      if (!eventsResp.ok) return null;
      const events: { data: { app: string; title: string } }[] = await eventsResp.json();
      if (!events.length) return null;
      return { appName: events[0].data.app, windowTitle: events[0].data.title };
    } catch {
      return null;
    }
  }

  async syncFromActivityWatch(): Promise<void> {
    // Fetch last 2h of AFK events from the local ActivityWatch daemon.
    // In dev the Angular proxy forwards /aw-proxy → http://localhost:5600, avoiding CORS.
    const AW = '/aw-proxy';
    const bucketsResp = await fetch(`${AW}/api/0/buckets/`);
    if (!bucketsResp.ok) return;
    const buckets: Record<string, unknown> = await bucketsResp.json();
    const afkBucket = Object.keys(buckets).find(k => k.startsWith('aw-watcher-afk_'));
    if (!afkBucket) return;

    const start = new Date(Date.now() - 2 * 60 * 60 * 1000).toISOString();
    const end = new Date().toISOString();
    const eventsResp = await fetch(
      `${AW}/api/0/buckets/${afkBucket}/events?start=${start}&end=${end}&limit=10000`
    );
    if (!eventsResp.ok) return;
    const events: { timestamp: string; duration: number; data: { status: string } }[] = await eventsResp.json();
    if (!events.length) return;

    await firstValueFrom(this.http.post(`${this.base}/aw-sync`, { events }));
  }

  getDashboard(): Promise<DashboardResponse> {
    return firstValueFrom(this.http.get<DashboardResponse>(`${this.base}/dashboard`));
  }

  getEmployeeDetail(employeeId: string): Promise<EmployeeDetailResponse> {
    return firstValueFrom(this.http.get<EmployeeDetailResponse>(`${this.base}/${employeeId}`));
  }

  getMy(): Promise<MyActivityResponse> {
    return firstValueFrom(this.http.get<MyActivityResponse>(`${this.base}/my`));
  }

  getMyDayDetail(date: string): Promise<DayDetailDto> {
    const d = date.split('T')[0]; // ensure yyyy-MM-dd
    return firstValueFrom(this.http.get<DayDetailDto>(`${this.base}/my/day/${d}`));
  }

  getEmployeeDayDetail(employeeId: string, date: string): Promise<DayDetailDto> {
    const d = date.split('T')[0];
    return firstValueFrom(this.http.get<DayDetailDto>(`${this.base}/${employeeId}/day/${d}`));
  }
}
