import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export interface Subscription {
  planCode: string;
  status: string;
  startDate: string;
  trialEndsAt: string | null;
  convertedAt: string | null;
}

@Injectable({ providedIn: 'root' })
export class SubscriptionService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/organisation`;

  getSubscription(): Promise<Subscription> {
    return firstValueFrom(this.http.get<Subscription>(`${this.baseUrl}/subscription`));
  }
}
