import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Opportunity {
  id: string;
  contactId: string;
  title: string;
  estimatedValue: number;
  stage: string;
  expectedCloseDate: string | null;
  createdAt: string;
}

export interface CreateOpportunityRequest {
  contactId: string;
  title: string;
  estimatedValue: number;
  expectedCloseDate: string | null;
}

export interface UpdateOpportunityRequest {
  title: string;
  estimatedValue: number;
  expectedCloseDate: string | null;
}

@Injectable({ providedIn: 'root' })
export class OpportunityService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/crm/opportunities`;

  getAll(): Promise<Opportunity[]> {
    return firstValueFrom(this.http.get<Opportunity[]>(this.baseUrl));
  }

  create(request: CreateOpportunityRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: UpdateOpportunityRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  advanceStage(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/advance-stage`, {}));
  }

  markWon(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/mark-won`, {}));
  }

  markLost(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/mark-lost`, {}));
  }
}
