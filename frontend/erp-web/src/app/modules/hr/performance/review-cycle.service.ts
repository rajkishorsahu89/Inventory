import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface LaunchReviewCycleRequest {
  periodStart: string;
  periodEnd: string;
}

export interface LaunchReviewCycleResult {
  created: number;
  skippedNoManager: number;
  skippedAlreadyExists: number;
}

@Injectable({ providedIn: 'root' })
export class ReviewCycleService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/review-cycles`;

  launch(request: LaunchReviewCycleRequest): Promise<LaunchReviewCycleResult> {
    return firstValueFrom(this.http.post<LaunchReviewCycleResult>(this.baseUrl, request));
  }
}
