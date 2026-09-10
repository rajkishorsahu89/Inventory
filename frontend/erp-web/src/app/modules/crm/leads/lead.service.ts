import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type LeadSource = 'Website' | 'Referral' | 'ColdCall' | 'Other';

export interface Lead {
  id: string;
  firstName: string;
  lastName: string;
  company: string;
  email: string;
  phone: string | null;
  source: LeadSource;
  status: string;
  createdAt: string;
}

export interface CreateLeadRequest {
  firstName: string;
  lastName: string;
  company: string;
  email: string;
  phone: string | null;
  source: LeadSource;
}

export interface ConvertLeadRequest {
  opportunityTitle: string;
  estimatedValue: number;
  expectedCloseDate: string | null;
}

export interface ConvertLeadResult {
  contactId: string;
  opportunityId: string;
}

@Injectable({ providedIn: 'root' })
export class LeadService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/crm/leads`;

  getAll(): Promise<Lead[]> {
    return firstValueFrom(this.http.get<Lead[]>(this.baseUrl));
  }

  create(request: CreateLeadRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: CreateLeadRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  qualify(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/qualify`, {}));
  }

  disqualify(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/disqualify`, {}));
  }

  convert(id: string, request: ConvertLeadRequest): Promise<ConvertLeadResult> {
    return firstValueFrom(this.http.post<ConvertLeadResult>(`${this.baseUrl}/${id}/convert`, request));
  }
}
