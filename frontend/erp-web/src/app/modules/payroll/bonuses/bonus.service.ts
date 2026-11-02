import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Bonus {
  id: string;
  employeeId: string;
  amount: number;
  reason: string;
  grantedBy: string;
  grantedAt: string;
  status: string;
}

export interface GrantBonusRequest {
  employeeId: string;
  amount: number;
  reason: string;
}

@Injectable({ providedIn: 'root' })
export class BonusService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/payroll/bonuses`;

  getAll(): Promise<Bonus[]> {
    return firstValueFrom(this.http.get<Bonus[]>(this.baseUrl));
  }

  getForEmployee(employeeId: string): Promise<Bonus[]> {
    return firstValueFrom(this.http.get<Bonus[]>(`${this.baseUrl}/employee/${employeeId}`));
  }

  grant(request: GrantBonusRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, amount: number, reason: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, { amount, reason }));
  }

  cancel(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
