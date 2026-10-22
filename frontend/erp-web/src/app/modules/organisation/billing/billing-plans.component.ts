import { DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { BillingService, BillingPlan } from './billing.service';

declare const Razorpay: new (options: Record<string, unknown>) => { open(): void };

import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';
@Component({
  selector: 'app-billing-plans',
  standalone: true,
  imports: [DecimalPipe, IconComponent, PageHeaderComponent, SkeletonComponent, OrgCurrencyPipe],
  templateUrl: './billing-plans.component.html',
})
export class BillingPlansComponent implements OnInit {
  private readonly billing = inject(BillingService);
  readonly orgCurrency = inject(OrgCurrencyService);

  loading = signal(true);
  plans = signal<BillingPlan[]>([]);
  billingCycle = signal<'Monthly' | 'Annual'>('Monthly');
  processing = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      this.plans.set(await this.billing.getPlans());
    } finally {
      this.loading.set(false);
    }
  }

  price(plan: BillingPlan): number {
    return this.billingCycle() === 'Annual' ? plan.annualMonthlyPrice : plan.monthlyPrice;
  }

  annualSaving(plan: BillingPlan): number {
    return Math.round((plan.monthlyPrice - plan.annualMonthlyPrice) * 12);
  }

  async selectPlan(plan: BillingPlan): Promise<void> {
    if (plan.isCurrentPlan || this.processing()) return;
    this.processing.set(plan.planCode);
    try {
      const order = await this.billing.createPlanOrder(plan.planCode, this.billingCycle());
      await this.openRazorpay(order.orderId, order.amountPaise, order.keyId, async (paymentId, sig) => {
        await this.billing.confirmPlanPayment(order.orderId, paymentId, sig, plan.planCode);
        window.location.href = '/organisation/billing';
      });
    } catch (e) {
      console.error(e);
    } finally {
      this.processing.set(null);
    }
  }

  private openRazorpay(
    orderId: string,
    amountPaise: number,
    keyId: string,
    onSuccess: (paymentId: string, signature: string) => Promise<void>,
  ): Promise<void> {
    return new Promise((resolve) => {
      // Dynamically load Razorpay checkout script
      if (!document.getElementById('rzp-script')) {
        const s = document.createElement('script');
        s.id = 'rzp-script';
        s.src = 'https://checkout.razorpay.com/v1/checkout.js';
        document.head.appendChild(s);
        s.onload = () => init();
      } else {
        init();
      }

      function init() {
        const rzp = new Razorpay({
          key: keyId,
          amount: amountPaise,
          currency: 'INR',
          order_id: orderId,
          name: 'ERP Platform',
          description: 'Subscription payment',
          handler: async (response: { razorpay_payment_id: string; razorpay_signature: string }) => {
            await onSuccess(response.razorpay_payment_id, response.razorpay_signature);
            resolve();
          },
          modal: { ondismiss: () => resolve() },
        });
        rzp.open();
      }
    });
  }
}
