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
export interface CreateSupportTicketRequest { subject: string; description: string; priority: 'Low' | 'Medium' | 'High'; }
export interface UpdateTicketStatusRequest { status: string; resolution?: string | null; }
export interface AddCommentRequest { body: string; }
export interface TicketComment { id: string; ticketId: string; body: string; authorName: string; authorType: string; createdAt: string; }
export interface TicketDetail { ticket: SubscriptionSupportTicket; comments: TicketComment[]; }
export interface SubscriptionSupportTicket {
  id: string; subscriptionId: string; customerName: string; customerEmail: string;
  subject: string; description: string; status: string; priority: string;
  resolution: string | null; createdAt: string; updatedAt: string;
}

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

  // Admin support tickets
  getAllSupportTickets() { return firstValueFrom(this.http.get<SubscriptionSupportTicket[]>(`${this.base}/api/subscriptions/support`)); }
  getSubscriptionTickets(id: string) { return firstValueFrom(this.http.get<SubscriptionSupportTicket[]>(`${this.base}/api/subscriptions/${id}/support`)); }
  getTicketDetail(ticketId: string) { return firstValueFrom(this.http.get<TicketDetail>(`${this.base}/api/subscriptions/support/${ticketId}`)); }
  addAdminComment(ticketId: string, body: string) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/subscriptions/support/${ticketId}/comments`, { body })); }
  updateTicketStatus(ticketId: string, r: UpdateTicketStatusRequest) { return firstValueFrom(this.http.patch(`${this.base}/api/subscriptions/support/${ticketId}/status`, r)); }
  // Portal ticket detail
  portalGetTicketDetail(token: string, ticketId: string) { return firstValueFrom(this.http.get<TicketDetail>(`${this.base}/api/subscriptions/portal/${token}/support/${ticketId}`)); }
  portalAddComment(token: string, ticketId: string, body: string) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/subscriptions/portal/${token}/support/${ticketId}/comments`, { body })); }

  // Self-service portal
  getPortal(token: string) { return firstValueFrom(this.http.get<Partial<Subscription> & { orgName: string; orgLogoUrl: string | null; orgEmail: string | null; planId: string; plans: SubscriptionPlan[]; payments: SubscriptionPayment[]; quotations: any[]; contracts: any[]; supportTickets: SubscriptionSupportTicket[] }>(`${this.base}/api/subscriptions/portal/${token}`)); }
  requestPortalAccess(email: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/portal/request-access`, { email })); }
  portalCancel(token: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/portal/${token}/cancel`, {})); }
  portalSignOut(token: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/portal/${token}/signout`, {})); }
  portalCreateTicket(token: string, r: CreateSupportTicketRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/subscriptions/portal/${token}/support`, r)); }
  portalUpdateTicket(token: string, ticketId: string, r: CreateSupportTicketRequest) { return firstValueFrom(this.http.put(`${this.base}/api/subscriptions/portal/${token}/support/${ticketId}`, r)); }
  portalAcceptQuotation(token: string, id: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/portal/${token}/quotations/${id}/accept`, {})); }
  portalRejectQuotation(token: string, id: string) { return firstValueFrom(this.http.post(`${this.base}/api/subscriptions/portal/${token}/quotations/${id}/reject`, {})); }
}
