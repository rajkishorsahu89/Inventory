import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface EmployeeCase {
  id: string;
  employeeId: string;
  type: string;
  description: string;
  relatedParty: string | null;
  raisedByUserId: string;
  status: string;
  resolutionNotes: string | null;
  resolvedByUserId: string | null;
  resolvedAt: string | null;
  createdAt: string;
}

export interface CreateEmployeeCaseRequest {
  employeeId: string;
  type: string;
  description: string;
  relatedParty: string | null;
}

@Injectable({ providedIn: 'root' })
export class EmployeeCaseService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/employee-cases`;

  getAll(): Promise<EmployeeCase[]> {
    return firstValueFrom(this.http.get<EmployeeCase[]>(this.baseUrl));
  }

  create(request: CreateEmployeeCaseRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  resolve(id: string, resolutionNotes: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/resolve`, { resolutionNotes }));
  }

  dismiss(id: string, resolutionNotes: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/dismiss`, { resolutionNotes }));
  }
}
