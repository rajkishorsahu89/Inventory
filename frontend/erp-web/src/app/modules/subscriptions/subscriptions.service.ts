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
  previousPlanId: string | null; previousPlanName: string | null; planChangedAt: string | null;
  selfServiceToken: string | null;
}
export interface SubscriptionHistoryEntry {
  id: string; event: string; description: string | null; createdAt: string; createdBy: string | null;
}
export interface SubscriptionPayment {
  id: string; subscriptionId: string; amount: number; billingPeriod: string;
  paidAt: string | null; status: string; method: string | null; notes: string | null; createdAt: string;
  failedAttempts: number; nextRetryAt: string | null; dunningStatus: string | null;
  gatewayPaymentId: string | null; gatewayProvider: string | null;
}
export interface SubscriptionDunningLog {
  id: string; paymentId: string; attemptNumber: number; attemptedAt: string;
  status: string; errorMessage: string | null; gatewayProvider: string | null;
}
export interface SubscriptionRevenueEntry {
  id: string; subscriptionId: string; periodStart: string; periodEnd: string;
  totalAmount: number; recognizedAmount: number; deferredAmount: number;
  status: string; recognizedAt: string | null; postedAt: string | null; createdAt: string;
}
export interface RecordPaymentRequest {
  amount: number; billingPeriod: string; paidAt: string; method: string; notes: string | null;
}
export interface ChangePlanRequest { newPlanId: string; effective: 'Immediate' | 'NextCycle'; }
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

  changePlan(id: string, r: ChangePlanRequest) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/${id}/change-plan`, r)); }

  getHistory(id: string) { return firstValueFrom(this.http.get<SubscriptionHistoryEntry[]>(`${this.base}/api/subscriptions/${id}/history`)); }

  getPayments(id: string) { return firstValueFrom(this.http.get<SubscriptionPayment[]>(`${this.base}/api/subscriptions/${id}/payments`)); }
  recordPayment(id: string, r: RecordPaymentRequest) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/${id}/payments`, r)); }
  sendPaymentReminder(id: string, email: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/${id}/send-reminder`, { email })); }

  // Dunning
  retryPayment(paymentId: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/payments/${paymentId}/retry`, {})); }
  getDunningQueue() { return firstValueFrom(this.http.get<SubscriptionPayment[]>(`${this.base}/api/subscriptions/dunning/queue`)); }
  getDunningLogs(subscriptionId: string) { return firstValueFrom(this.http.get<SubscriptionDunningLog[]>(`${this.base}/api/subscriptions/${subscriptionId}/dunning`)); }

  // Revenue recognition
  getRevenueEntries(id: string) { return firstValueFrom(this.http.get<SubscriptionRevenueEntry[]>(`${this.base}/api/subscriptions/${id}/revenue`)); }
  generateRevenueEntries() { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/revenue/generate`, {})); }

  // Self-service portal
  getPortal(token: string) { return firstValueFrom(this.http.get<Partial<Subscription>>(`${this.base}/api/subscriptions/portal/${token}`)); }
  portalCancel(token: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/portal/${token}/cancel`, {})); }
}
