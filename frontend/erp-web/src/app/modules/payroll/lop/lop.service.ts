import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface LopEntry {
  id: string;
  employeeId: string;
  month: number;
  year: number;
  lopDays: number;
  reason: string | null;
  createdAt: string;
}

export interface CreateLopRequest {
  employeeId: string;
  month: number;
  year: number;
  lopDays: number;
  reason: string | null;
}

export interface LopGenerationResult {
  employeeId: string;
  employeeName: string;
  absentDays: number;
  lopCreated: boolean;
}

@Injectable({ providedIn: 'root' })
export class LopService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/payroll/lop`;

  getAll(month?: number, year?: number): Promise<LopEntry[]> {
    const params: Record<string, string> = {};
    if (month !== undefined) params['month'] = String(month);
    if (year !== undefined) params['year'] = String(year);
    return firstValueFrom(this.http.get<LopEntry[]>(this.baseUrl, { params }));
  }

  create(request: CreateLopRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, lopDays: number, reason: string | null): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, { lopDays, reason }));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }

  autoGenerate(month: number, year: number): Promise<LopGenerationResult[]> {
    return firstValueFrom(
      this.http.post<LopGenerationResult[]>(`${this.baseUrl}/auto-generate`, null, { params: { month: String(month), year: String(year) } })
    );
  }
}
