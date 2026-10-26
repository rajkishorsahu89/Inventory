import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface SubscriptionPlan {
  id: string; name: string; description: string | null; billingCycle: string;
  price: number; trialDays: number; isActive: boolean; createdAt: string;
}
export interface Subscription {
  id: string; customerId: string | null; customerName: string; customerEmail: string;
  planId: string; planName: string; billingCycle: string; price: number;
  status: string; startDate: string; currentPeriodEnd: string;
  trialEndsAt: string | null; cancelledAt: string | null; createdAt: string;
}
export interface CreatePlanRequest { name: string; description: string | null; billingCycle: string; price: number; trialDays: number; }
export interface CreateSubscriptionRequest { customerId: string | null; customerName: string; customerEmail: string; planId: string; }

@Injectable({ providedIn: 'root' })
export class SubscriptionsService {
  private http = inject(HttpClient);
  private base = API_BASE_URL;

  getPlans() { return firstValueFrom(this.http.get<SubscriptionPlan[]>(`${this.base}/api/subscriptions/plans`)); }
  createPlan(r: CreatePlanRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/subscriptions/plans`, r)); }
  updatePlan(id: string, r: CreatePlanRequest) { return firstValueFrom(this.http.put(`${this.base}/api/subscriptions/plans/${id}`, r)); }
  togglePlan(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/plans/${id}/toggle`, {})); }
  getSubscriptions() { return firstValueFrom(this.http.get<Subscription[]>(`${this.base}/api/subscriptions`)); }
  createSubscription(r: CreateSubscriptionRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/subscriptions`, r)); }
  cancel(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/${id}/cancel`, {})); }
}
