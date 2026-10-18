import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

export interface BillingPlan {
  planCode: string;
  displayName: string;
  description: string;
  monthlyPrice: number;
  annualMonthlyPrice: number;
  includedSeats: number;
  extraSeatMonthlyPrice: number;
  moduleCodes: string[];
  isCurrentPlan: boolean;
}

export interface AddOn {
  moduleCode: string;
  displayName: string;
  monthlyPrice: number;
  isSubscribed: boolean;
}

export interface BillingInvoice {
  id: string;
  invoiceNumber: string;
  status: string;
  amountDue: number;
  amountPaid: number;
  periodStart: string;
  periodEnd: string;
  paidAt: string | null;
  createdAt: string;
}

export interface BillingOverview {
  planCode: string;
  planDisplayName: string;
  subscriptionStatus: string;
  trialEndsAt: string | null;
  nextBillingDate: string | null;
  monthlyAmount: number;
  activeAddOns: number;
  lastInvoice: BillingInvoice | null;
}

export interface RazorpayOrder {
  orderId: string;
  amountPaise: number;
  currency: string;
  keyId: string;
}

@Injectable({ providedIn: 'root' })
export class BillingService {
  private readonly http = inject(HttpClient);

  getOverview(): Promise<BillingOverview> {
    return firstValueFrom(this.http.get<BillingOverview>('/api/billing/overview'));
  }

  getPlans(): Promise<BillingPlan[]> {
    return firstValueFrom(this.http.get<BillingPlan[]>('/api/billing/plans'));
  }

  createPlanOrder(planCode: string, billingCycle: 'Monthly' | 'Annual'): Promise<RazorpayOrder> {
    return firstValueFrom(this.http.post<RazorpayOrder>('/api/billing/plans/order', { planCode, billingCycle }));
  }

  confirmPlanPayment(orderId: string, paymentId: string, signature: string, planCode: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>('/api/billing/plans/confirm', {
        razorpayOrderId: orderId,
        razorpayPaymentId: paymentId,
        razorpaySignature: signature,
        planCode,
      }),
    );
  }

  getAddOns(): Promise<AddOn[]> {
    return firstValueFrom(this.http.get<AddOn[]>('/api/billing/addons'));
  }

  createAddOnOrder(moduleCode: string): Promise<RazorpayOrder> {
    return firstValueFrom(this.http.post<RazorpayOrder>(`/api/billing/addons/${moduleCode}/order`, {}));
  }

  confirmAddOnPayment(moduleCode: string, orderId: string, paymentId: string, signature: string): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`/api/billing/addons/${moduleCode}/confirm`, {
        razorpayOrderId: orderId,
        razorpayPaymentId: paymentId,
        razorpaySignature: signature,
      }),
    );
  }

  deactivateAddOn(moduleCode: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`/api/billing/addons/${moduleCode}`));
  }

  getInvoices(): Promise<BillingInvoice[]> {
    return firstValueFrom(this.http.get<BillingInvoice[]>('/api/billing/invoices'));
  }

  cancelSubscription(): Promise<void> {
    return firstValueFrom(this.http.post<void>('/api/billing/cancel', {}));
  }
}
