import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface LeaveRequestAdmin {
  id: string;
  employeeId: string;
  employeeName: string;
  leaveType: string;
  startDate: string;
  endDate: string;
  reason: string;
  status: string;
  requestedAt: string;
}

export interface LeaveBalance {
  leaveType: string;
  entitlement: number;
  carriedForward: number;
  used: number;
  remaining: number;
}

export interface EncashmentRequest {
  id: string;
  employeeId: string;
  employeeName: string;
  leaveType: string;
  days: number;
  status: string;
  requestedAt: string;
  processedAt: string | null;
}

@Injectable({ providedIn: 'root' })
export class LeaveAdminService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/leave`;

  getPending(): Promise<LeaveRequestAdmin[]> {
    return firstValueFrom(this.http.get<LeaveRequestAdmin[]>(`${this.baseUrl}/pending`));
  }

  getAll(): Promise<LeaveRequestAdmin[]> {
    return firstValueFrom(this.http.get<LeaveRequestAdmin[]>(this.baseUrl));
  }

  getForEmployee(employeeId: string): Promise<LeaveRequestAdmin[]> {
    return firstValueFrom(this.http.get<LeaveRequestAdmin[]>(`${this.baseUrl}/employee/${employeeId}`));
  }

  getBalance(employeeId: string, year?: number): Promise<LeaveBalance[]> {
    const params = year ? `?year=${year}` : '';
    return firstValueFrom(this.http.get<LeaveBalance[]>(`${this.baseUrl}/employee/${employeeId}/balance${params}`));
  }

  create(dto: {
    employeeId: string;
    leaveType: string;
    startDate: string;
    endDate: string;
    reason: string;
  }): Promise<LeaveRequestAdmin> {
    return firstValueFrom(this.http.post<LeaveRequestAdmin>(this.baseUrl, dto));
  }

  approve(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/approve`, {}));
  }

  reject(id: string, notes?: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/reject`, { notes }));
  }

  cancel(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }

  getAllEncashmentRequests(): Promise<EncashmentRequest[]> {
    return firstValueFrom(this.http.get<EncashmentRequest[]>(`${this.baseUrl}/encashment-requests`));
  }

  processEncashmentRequest(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/encashment-requests/${id}/process`, {}));
  }

  rejectEncashmentRequest(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/encashment-requests/${id}/reject`, {}));
  }

  getEncashmentBalance(employeeId: string): Promise<{ leaveType: string; remainingDays: number; eligibleDays: number }[]> {
    return firstValueFrom(this.http.get<{ leaveType: string; remainingDays: number; eligibleDays: number }[]>(
      `${this.baseUrl}/employee/${employeeId}/encashment-balance`
    ));
  }

  encash(employeeId: string, leaveType: string, days: number): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/employee/${employeeId}/encash`, { leaveType, days }));
  }
}
