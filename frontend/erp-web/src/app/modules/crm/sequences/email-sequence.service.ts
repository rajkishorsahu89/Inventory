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

export interface SequenceEnrollment {
  id: string;
  sequenceId: string;
  contactType: 'Lead' | 'Contact';
  contactId: string;
  status: 'Active' | 'Completed' | 'Paused' | 'Stopped';
  currentStepIndex: number;
  enrolledAt: string;
  completedAt: string | null;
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

  updateStep(sequenceId: string, stepId: string, subject: string, body: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${sequenceId}/steps/${stepId}`, { subject, body }));
  }

  reorderSteps(sequenceId: string, stepIds: string[]): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${sequenceId}/steps/reorder`, { stepIds }));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }

  getEnrollments(sequenceId: string): Promise<SequenceEnrollment[]> {
    return firstValueFrom(this.http.get<SequenceEnrollment[]>(`${this.baseUrl}/${sequenceId}/enrollments`));
  }

  enroll(sequenceId: string, contactType: 'Lead' | 'Contact', contactId: string): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.baseUrl}/${sequenceId}/enrollments`, { contactType, contactId }));
  }

  updateEnrollmentStatus(sequenceId: string, enrollmentId: string, status: string): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${this.baseUrl}/${sequenceId}/enrollments/${enrollmentId}`, { status }));
  }

  unenroll(sequenceId: string, enrollmentId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${sequenceId}/enrollments/${enrollmentId}`));
  }

  getContactEnrollments(contactType: 'Lead' | 'Contact', contactId: string): Promise<SequenceEnrollment[]> {
    return firstValueFrom(this.http.get<SequenceEnrollment[]>(`${this.baseUrl}/contact-enrollments`, {
      params: { contactType, contactId },
    }));
  }
}
