import { Component, OnInit, inject, signal } from '@angular/core';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { BillingService, AddOn } from './billing.service';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';

declare const Razorpay: new (options: Record<string, unknown>) => { open(): void };

@Component({
  selector: 'app-billing-addons',
  standalone: true,
  imports: [PageHeaderComponent, SkeletonComponent, BadgeComponent],
  templateUrl: './billing-addons.component.html',
})
export class BillingAddonsComponent implements OnInit {
  private readonly billing = inject(BillingService);
  readonly orgCurrency = inject(OrgCurrencyService);

  loading = signal(true);
  addOns = signal<AddOn[]>([]);
  processing = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      this.addOns.set(await this.billing.getAddOns());
    } finally {
      this.loading.set(false);
    }
  }

  async subscribe(addOn: AddOn): Promise<void> {
    if (this.processing()) return;
    this.processing.set(addOn.moduleCode);
    try {
      const order = await this.billing.createAddOnOrder(addOn.moduleCode);
      await this.openRazorpay(order.orderId, order.amountPaise, order.keyId, async (paymentId, sig) => {
        await this.billing.confirmAddOnPayment(addOn.moduleCode, order.orderId, paymentId, sig);
        this.addOns.set(await this.billing.getAddOns());
      });
    } catch (e) {
      console.error(e);
    } finally {
      this.processing.set(null);
    }
  }

  async deactivate(addOn: AddOn): Promise<void> {
    if (this.processing()) return;
    this.processing.set(addOn.moduleCode);
    try {
      await this.billing.deactivateAddOn(addOn.moduleCode);
      this.addOns.set(await this.billing.getAddOns());
    } finally {
      this.processing.set(null);
    }
  }

  formatAmount(v: number): string {
    return this.orgCurrency.symbol() + Math.round(v).toLocaleString();
  }

  private openRazorpay(
    orderId: string,
    amountPaise: number,
    keyId: string,
    onSuccess: (paymentId: string, signature: string) => Promise<void>,
  ): Promise<void> {
    return new Promise((resolve) => {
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
          description: 'Add-on module subscription',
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
