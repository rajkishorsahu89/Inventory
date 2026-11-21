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
  ownerId: string | null;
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

export interface Activity {
  id: string;
  opportunityId: string | null;
  leadId: string | null;
  contactId: string | null;
  type: string;
  notes: string;
  subject: string | null;
  occurredAt: string;
  createdAt: string;
  authorId: string | null;
}

export interface LogActivityRequest {
  type: string;
  notes: string;
  occurredAt: string;
}

export interface PipelineStageSummary {
  stage: string;
  count: number;
  totalValue: number;
}

export interface StageExitCriteriaItem {
  id: string;
  stage: string;
  itemText: string;
  isRequired: boolean;
  sortOrder: number;
}

@Injectable({ providedIn: 'root' })
export class OpportunityService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/crm/opportunities`;
  private readonly pipelineUrl = `${API_BASE_URL}/api/crm/pipeline`;

  getAll(): Promise<Opportunity[]> {
    return firstValueFrom(this.http.get<Opportunity[]>(this.baseUrl));
  }

  getById(id: string): Promise<Opportunity> {
    return firstValueFrom(this.http.get<Opportunity>(`${this.baseUrl}/${id}`));
  }

  getPipelineByStage(): Promise<PipelineStageSummary[]> {
    return firstValueFrom(this.http.get<PipelineStageSummary[]>(`${this.baseUrl}/pipeline-by-stage`));
  }

  getActivities(id: string): Promise<Activity[]> {
    return firstValueFrom(this.http.get<Activity[]>(`${this.baseUrl}/${id}/activities`));
  }

  logActivity(id: string, request: LogActivityRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${id}/activities`, request));
  }

  updateNote(opportunityId: string, activityId: string, notes: string): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${this.baseUrl}/${opportunityId}/activities/${activityId}`, { notes }));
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

  reassign(id: string, newOwnerId: string | null): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}/owner`, { newOwnerId }));
  }

  getStageExitCriteria(stage: string): Promise<StageExitCriteriaItem[]> {
    return firstValueFrom(this.http.get<StageExitCriteriaItem[]>(`${this.pipelineUrl}/stage-exit-criteria`, { params: { stage } }));
  }
}
