import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type AttendanceSource = 'Web' | 'Mobile' | 'Biometric';

export interface AttendanceRecordAdmin {
  id: string;
  employeeId: string;
  employeeName: string;
  date: string;
  checkInAt: string;
  checkOutAt: string | null;
  source: string;
  sessionCount: number;
  lateByMinutes: number | null;
}

export interface AttendanceSession {
  checkInAt: string;
  checkOutAt: string | null;
}

export interface CreateManualAttendanceRequest {
  employeeId: string;
  date: string;
  checkInAt: string;
  checkOutAt: string | null;
  source: AttendanceSource;
}

export interface RegularizeAttendanceRequest {
  checkInAt: string;
  checkOutAt: string | null;
}

export interface AttendanceSummary {
  year: number;
  month: number;
  workingDaysElapsed: number;
  activeEmployeeCount: number;
  presentEmployeeDays: number;
  attendanceRatePercent: number;
}

@Injectable({ providedIn: 'root' })
export class AttendanceAdminService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/attendance`;

  getForDate(date: string): Promise<AttendanceRecordAdmin[]> {
    return firstValueFrom(this.http.get<AttendanceRecordAdmin[]>(this.baseUrl, { params: { date } }));
  }

  getSummary(year: number, month: number): Promise<AttendanceSummary> {
    return firstValueFrom(this.http.get<AttendanceSummary>(`${this.baseUrl}/summary`, { params: { year, month } }));
  }

  getForEmployee(employeeId: string): Promise<AttendanceRecordAdmin[]> {
    return firstValueFrom(this.http.get<AttendanceRecordAdmin[]>(`${this.baseUrl}/employee/${employeeId}`));
  }

  getById(id: string): Promise<AttendanceRecordAdmin> {
    return firstValueFrom(this.http.get<AttendanceRecordAdmin>(`${this.baseUrl}/${id}`));
  }

  getSessions(id: string): Promise<AttendanceSession[]> {
    return firstValueFrom(this.http.get<AttendanceSession[]>(`${this.baseUrl}/${id}/sessions`));
  }

  createManual(request: CreateManualAttendanceRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/manual`, request));
  }

  regularize(id: string, request: RegularizeAttendanceRequest): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/regularize`, request));
  }
}
