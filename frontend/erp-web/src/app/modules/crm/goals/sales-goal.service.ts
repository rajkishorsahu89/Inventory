import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface SalesGoal {
  id: string;
  userId: string | null;
  period: 'Monthly' | 'Quarterly';
  periodKey: string;
  targetAmount: number;
  createdAt: string;
  updatedAt: string;
}

export interface CreateGoalRequest {
  userId: string | null;
  period: string;
  periodKey: string;
  targetAmount: number;
}

@Injectable({ providedIn: 'root' })
export class SalesGoalService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/crm/goals`;

  getAll(): Promise<SalesGoal[]> {
    return firstValueFrom(this.http.get<SalesGoal[]>(this.baseUrl));
  }

  create(request: CreateGoalRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(this.baseUrl, request));
  }

  update(id: string, targetAmount: number): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, { targetAmount }));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
