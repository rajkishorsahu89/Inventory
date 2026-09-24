import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface GratuityEstimate {
  employeeId: string;
  dateOfJoining: string;
  asOfDate: string;
  lastDrawnBasic: number;
  completedYears: number;
  eligible: boolean;
  amount: number;
}

export interface GratuityEstimateSummary {
  employeeId: string;
  employeeName: string;
  dateOfJoining: string;
  lastDrawnBasic: number;
  completedYears: number;
  eligible: boolean;
  amount: number;
}

@Injectable({ providedIn: 'root' })
export class GratuityService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/payroll/gratuity`;

  getEstimate(employeeId: string, asOfDate: string): Promise<GratuityEstimate> {
    return firstValueFrom(this.http.get<GratuityEstimate>(`${this.baseUrl}/${employeeId}`, { params: { asOfDate } }));
  }

  getAllEstimates(asOfDate: string): Promise<GratuityEstimateSummary[]> {
    return firstValueFrom(this.http.get<GratuityEstimateSummary[]>(this.baseUrl, { params: { asOfDate } }));
  }
}
