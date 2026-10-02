import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type InsurancePlanType = 'Health' | 'Life' | 'Accident';

export interface InsurancePlan {
  id: string;
  name: string;
  provider: string;
  type: InsurancePlanType;
  coverageAmount: number;
  monthlyPremium: number;
  isActive: boolean;
}

export interface InsurancePlanRequest {
  name: string;
  provider: string;
  type: InsurancePlanType;
  coverageAmount: number;
  monthlyPremium: number;
}

export interface InsuranceEnrollment {
  id: string;
  employeeId: string;
  planId: string;
  planName: string;
  planType: string;
  monthlyPremium: number;
  status: string;
  enrolledAt: string;
  cancelledAt: string | null;
}

export interface InsuranceEnrolRequest {
  employeeId: string;
  planId: string;
}

@Injectable({ providedIn: 'root' })
export class InsurancePlanService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/benefits/insurance-plans`;

  getAll(): Promise<InsurancePlan[]> {
    return firstValueFrom(this.http.get<InsurancePlan[]>(this.baseUrl));
  }

  create(request: InsurancePlanRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: InsurancePlanRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  deactivate(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/deactivate`, {}));
  }

  activate(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/activate`, {}));
  }

  getAllEnrollments(): Promise<InsuranceEnrollment[]> {
    return firstValueFrom(this.http.get<InsuranceEnrollment[]>(`${this.baseUrl}/enrollments`));
  }

  enrolEmployee(request: InsuranceEnrolRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/enrollments`, request));
  }

  cancelEnrollment(enrollmentId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/enrollments/${enrollmentId}/cancel`, {}));
  }
}
