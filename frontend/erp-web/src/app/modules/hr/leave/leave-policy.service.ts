import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface LeavePolicy {
  id: string;
  code: string;
  name: string;
  annualDays: number;
  carryForwardLimit: number;
  isActive: boolean;
}

export interface CreateLeavePolicyRequest {
  code: string;
  name: string;
  annualDays: number;
  carryForwardLimit: number;
}

export interface UpdateLeavePolicyRequest {
  name: string;
  annualDays: number;
  carryForwardLimit: number;
  isActive: boolean;
}

@Injectable({ providedIn: 'root' })
export class LeavePolicyService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/leave-policies`;

  getAll(): Promise<LeavePolicy[]> {
    return firstValueFrom(this.http.get<LeavePolicy[]>(this.baseUrl));
  }

  create(request: CreateLeavePolicyRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: UpdateLeavePolicyRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }
}
