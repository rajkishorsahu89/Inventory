import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface ShiftSwapRequest {
  id: string;
  requestingEmployeeId: string;
  requestingEmployeeName: string;
  targetEmployeeId: string;
  targetEmployeeName: string;
  requestingDate: string;
  targetDate: string;
  note: string | null;
  status: 'Pending' | 'PeerApproved' | 'Approved' | 'Rejected' | 'Cancelled';
  createdAt: string;
  peerApprovedAt: string | null;
  resolvedAt: string | null;
  rejectionReason: string | null;
}

@Injectable({ providedIn: 'root' })
export class ShiftSwapService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/hr/shift-swap`;

  getAll(employeeId?: string, managerView = false): Promise<ShiftSwapRequest[]> {
    const params: Record<string, string> = {};
    if (employeeId) params['employeeId'] = employeeId;
    if (managerView) params['managerView'] = 'true';
    return firstValueFrom(this.http.get<ShiftSwapRequest[]>(this.base, { params }));
  }

  request(body: {
    requestingEmployeeId: string;
    targetEmployeeId: string;
    requestingDate: string;
    targetDate: string;
    note: string | null;
  }): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.base, body));
  }

  peerApprove(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/${id}/peer-approve`, {}));
  }

  managerApprove(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/${id}/manager-approve`, {}));
  }

  reject(id: string, reason: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/${id}/reject`, { reason }));
  }
}
