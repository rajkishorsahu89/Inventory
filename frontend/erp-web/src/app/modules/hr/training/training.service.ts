import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

export interface Training {
  id: string;
  title: string;
  description: string | null;
  category: string | null;
  durationHours: number | null;
  status: 'Draft' | 'Published' | 'Archived';
  scheduledDate: string | null;
  createdAt: string;
  enrollmentCount: number;
  completedCount: number;
}

export interface TrainingEnrollment {
  id: string;
  trainingId: string;
  trainingTitle: string;
  trainingCategory: string | null;
  durationHours: number | null;
  employeeId: string;
  employeeName: string;
  status: 'Enrolled' | 'Completed' | 'Dropped';
  enrolledAt: string;
  completedAt: string | null;
  score: number | null;
  notes: string | null;
}

@Injectable({ providedIn: 'root' })
export class TrainingService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/hr/training';

  getAll(): Promise<Training[]> {
    return firstValueFrom(this.http.get<Training[]>(this.baseUrl));
  }

  create(data: { title: string; description: string | null; category: string | null; durationHours: number | null; scheduledDate: string | null }): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, data));
  }

  publish(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/publish`, {}));
  }

  archive(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/archive`, {}));
  }

  getEnrollments(trainingId: string): Promise<TrainingEnrollment[]> {
    return firstValueFrom(this.http.get<TrainingEnrollment[]>(`${this.baseUrl}/${trainingId}/enrollments`));
  }

  enroll(trainingId: string, employeeId: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${trainingId}/enroll`, { employeeId }));
  }

  completeEnrollment(enrollmentId: string, score: number | null, notes: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/enrollments/${enrollmentId}/complete`, { score, notes }));
  }
}
