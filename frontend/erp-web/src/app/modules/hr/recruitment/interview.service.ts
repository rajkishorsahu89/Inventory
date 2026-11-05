import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Interview {
  id: string;
  jobApplicationId: string;
  interviewerEmployeeId: string;
  interviewerName: string;
  scheduledAt: string;
  roundLabel: string | null;
  notes: string | null;
  rating: number | null;
  technicalRating: number | null;
  communicationRating: number | null;
  problemSolvingRating: number | null;
  cultureFitRating: number | null;
  feedback: string | null;
  feedbackSubmittedAt: string | null;
}

export interface ScheduleInterviewRequest {
  jobApplicationId: string;
  interviewerEmployeeId: string;
  scheduledAt: string;
  roundLabel: string | null;
  notes: string | null;
}

export interface FeedbackAreas {
  technicalRating: number | null;
  communicationRating: number | null;
  problemSolvingRating: number | null;
  cultureFitRating: number | null;
}

@Injectable({ providedIn: 'root' })
export class InterviewService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/interviews`;

  getForApplication(jobApplicationId: string): Promise<Interview[]> {
    return firstValueFrom(this.http.get<Interview[]>(`${this.baseUrl}/application/${jobApplicationId}`));
  }

  schedule(request: ScheduleInterviewRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  submitFeedback(interviewId: string, rating: number, feedback: string, areas: FeedbackAreas): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${interviewId}/feedback`, { rating, feedback, ...areas }));
  }
}
