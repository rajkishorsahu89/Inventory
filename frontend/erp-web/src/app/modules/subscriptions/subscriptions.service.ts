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
export interface SubscriptionHistoryEntry {
  id: string; event: string; description: string | null; createdAt: string; createdBy: string | null;
}
export interface SubscriptionPayment {
  id: string; subscriptionId: string; amount: number; billingPeriod: string;
  paidAt: string | null; status: string; method: string | null; notes: string | null; createdAt: string;
}
export interface RecordPaymentRequest {
  amount: number; billingPeriod: string; paidAt: string; method: string; notes: string | null;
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
  deletePlan(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/subscriptions/plans/${id}`)); }

  getSubscriptions() { return firstValueFrom(this.http.get<Subscription[]>(`${this.base}/api/subscriptions`)); }
  getById(id: string) { return firstValueFrom(this.http.get<Subscription>(`${this.base}/api/subscriptions/${id}`)); }
  createSubscription(r: CreateSubscriptionRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/subscriptions`, r)); }
  cancel(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/${id}/cancel`, {})); }
  pause(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/${id}/pause`, {})); }
  resume(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/${id}/resume`, {})); }

  getHistory(id: string) { return firstValueFrom(this.http.get<SubscriptionHistoryEntry[]>(`${this.base}/api/subscriptions/${id}/history`)); }

  getPayments(id: string) { return firstValueFrom(this.http.get<SubscriptionPayment[]>(`${this.base}/api/subscriptions/${id}/payments`)); }
  recordPayment(id: string, r: RecordPaymentRequest) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/${id}/payments`, r)); }
  sendPaymentReminder(id: string, email: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/${id}/send-reminder`, { email })); }
}
