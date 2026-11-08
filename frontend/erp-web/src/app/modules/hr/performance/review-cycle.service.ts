import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';
import { Review } from '../../ess/ess.service';

export interface LaunchReviewCycleRequest {
  periodStart: string;
  periodEnd: string;
}

export interface LaunchReviewCycleResult {
  created: number;
  skippedNoManager: number;
  skippedAlreadyExists: number;
}

export interface ReviewTemplate {
  id: string;
  name: string;
  questions: string[];
  createdAt: string;
}

export interface CreateReviewTemplateRequest {
  name: string;
  questions: string[];
}

export interface PeerReview {
  id: string;
  parentReviewId: string;
  peerEmployeeId: string;
  peerEmployeeName: string;
  status: string;
  rating: number | null;
  comments: string | null;
  nominatedAt: string;
  submittedAt: string | null;
}

@Injectable({ providedIn: 'root' })
export class ReviewCycleService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/review-cycles`;

  getAll(): Promise<Review[]> {
    return firstValueFrom(this.http.get<Review[]>(this.baseUrl));
  }

  launch(request: LaunchReviewCycleRequest): Promise<LaunchReviewCycleResult> {
    return firstValueFrom(this.http.post<LaunchReviewCycleResult>(this.baseUrl, request));
  }

  getTemplates(): Promise<ReviewTemplate[]> {
    return firstValueFrom(this.http.get<ReviewTemplate[]>(`${this.baseUrl}/templates`));
  }

  createTemplate(request: CreateReviewTemplateRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/templates`, request));
  }

  getPeerReviews(reviewId: string): Promise<PeerReview[]> {
    return firstValueFrom(this.http.get<PeerReview[]>(`${this.baseUrl}/${reviewId}/peer-reviews`));
  }

  nominatePeer(reviewId: string, peerEmployeeId: string): Promise<string> {
    return firstValueFrom(this.http.post<string>(`${this.baseUrl}/${reviewId}/peer-reviews`, { peerEmployeeId }));
  }

  submitPeerReview(peerReviewId: string, rating: number, comments: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/peer-reviews/${peerReviewId}/submit`, { rating, comments }));
  }
}
