import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface SequenceStep {
  id: string;
  dayOffset: number;
  subject: string;
  body: string;
}

export interface EmailSequence {
  id: string;
  name: string;
  description: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
  steps: SequenceStep[];
}

export interface CreateSequenceRequest {
  name: string;
  description: string | null;
  steps: { dayOffset: number; subject: string; body: string }[];
}

@Injectable({ providedIn: 'root' })
export class EmailSequenceService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/crm/sequences`;

  getAll(): Promise<EmailSequence[]> {
    return firstValueFrom(this.http.get<EmailSequence[]>(this.baseUrl));
  }

  getById(id: string): Promise<EmailSequence> {
    return firstValueFrom(this.http.get<EmailSequence>(`${this.baseUrl}/${id}`));
  }

  create(request: CreateSequenceRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(this.baseUrl, request));
  }

  update(id: string, name: string, description: string | null, isActive: boolean): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, { name, description, isActive }));
  }

  addStep(sequenceId: string, dayOffset: number, subject: string, body: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${sequenceId}/steps`, { dayOffset, subject, body }));
  }

  removeStep(sequenceId: string, stepId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${sequenceId}/steps/${stepId}`));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
