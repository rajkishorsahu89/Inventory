import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Survey {
  id: string;
  title: string;
  description: string | null;
  status: string;
  createdAt: string;
  publishedAt: string | null;
  closedAt: string | null;
  question: string | null;
  departmentId: string | null;
  departmentName: string | null;
  branchId: string | null;
  branchName: string | null;
  scheduledCloseDate: string | null;
}

export interface SurveyResults {
  surveyId: string;
  title: string;
  responseCount: number;
  averageScore: number;
  promoterCount: number;
  passiveCount: number;
  detractorCount: number;
  npsScore: number;
  comments: string[];
}

export interface CreateSurveyRequest {
  title: string;
  description: string | null;
  question: string | null;
  departmentId: string | null;
  branchId: string | null;
  scheduledCloseDate: string | null;
}

@Injectable({ providedIn: 'root' })
export class SurveyService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/surveys`;

  getAll(): Promise<Survey[]> {
    return firstValueFrom(this.http.get<Survey[]>(this.baseUrl));
  }

  getResults(id: string): Promise<SurveyResults> {
    return firstValueFrom(this.http.get<SurveyResults>(`${this.baseUrl}/${id}/results`));
  }

  create(request: CreateSurveyRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  publish(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/publish`, {}));
  }

  close(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/close`, {}));
  }
}
