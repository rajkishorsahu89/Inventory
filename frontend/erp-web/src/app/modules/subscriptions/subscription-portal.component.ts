import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { SubscriptionsService } from './subscriptions.service';
import { CardComponent } from '../../shared/components/card.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ModalComponent } from '../../shared/components/modal.component';

@Component({
  selector: 'app-subscription-portal',
  standalone: true,
  imports: [CommonModule, DatePipe, CurrencyPipe, CardComponent, ButtonComponent, BadgeComponent, ModalComponent],
  template: `
    <div class="min-h-screen bg-gray-50 dark:bg-gray-900 flex items-center justify-center p-4">
      @if (loading()) {
        <div class="text-gray-500 dark:text-gray-400">Loading your subscription…</div>
      } @else if (error()) {
        <div class="text-center">
          <p class="text-red-500 font-medium">{{ error() }}</p>
          <p class="text-sm text-gray-500 mt-1">Please check the link and try again.</p>
        </div>
      } @else if (sub()) {
        <div class="w-full max-w-md space-y-4">
          <div class="text-center mb-6">
            <h1 class="text-2xl font-bold text-gray-900 dark:text-white">Manage Your Subscription</h1>
            <p class="text-sm text-gray-500 dark:text-gray-400 mt-1">{{ sub()!.customerName }}</p>
          </div>
          <app-card>
            <div class="space-y-3">
              <div class="flex justify-between items-center">
                <span class="text-sm text-gray-500">Plan</span>
                <span class="font-semibold">{{ sub()!.planName }}</span>
              </div>
              <div class="flex justify-between items-center">
                <span class="text-sm text-gray-500">Billing</span>
                <span class="font-semibold">{{ sub()!.billingCycle }}</span>
              </div>
              <div class="flex justify-between items-center">
                <span class="text-sm text-gray-500">Amount</span>
                <span class="font-semibold">{{ sub()!.price | currency:'INR':'symbol-narrow':'1.0-0' }}</span>
              </div>
              <div class="flex justify-between items-center">
                <span class="text-sm text-gray-500">Status</span>
                <app-badge [tone]="statusTone(sub()!.status)">{{ sub()!.status }}</app-badge>
              </div>
              <div class="flex justify-between items-center">
                <span class="text-sm text-gray-500">Next Renewal</span>
                <span class="font-semibold">{{ sub()!.currentPeriodEnd | date:'mediumDate' }}</span>
              </div>
            </div>
          </app-card>

          @if (sub()!.status !== 'Cancelled') {
            <app-button variant="secondary" class="w-full" (click)="showCancelModal.set(true)">
              Cancel Subscription
            </app-button>
          }

          @if (cancelled()) {
            <div class="rounded-lg bg-green-50 dark:bg-green-900/20 border border-green-200 dark:border-green-800 p-4 text-center">
              <p class="text-green-700 dark:text-green-400 font-medium">Subscription cancelled successfully.</p>
              <p class="text-sm text-gray-500 mt-1">Your access remains until {{ sub()!.currentPeriodEnd | date:'mediumDate' }}.</p>
            </div>
          }
        </div>
      }
    </div>

    @if (showCancelModal()) {
      <app-modal title="Cancel Subscription" (close)="showCancelModal.set(false)">
        <p class="text-sm text-gray-600 dark:text-gray-400">
          Are you sure you want to cancel your <strong>{{ sub()?.planName }}</strong> subscription?
          You will retain access until <strong>{{ sub()?.currentPeriodEnd | date:'mediumDate' }}</strong>.
        </p>
        <div class="flex gap-2 mt-4 justify-end">
          <app-button variant="secondary" (click)="showCancelModal.set(false)">Keep Subscription</app-button>
          <app-button variant="danger" [loading]="cancelling()" (click)="doCancel()">Yes, Cancel</app-button>
        </div>
      </app-modal>
    }
  `,
})
export class SubscriptionPortalComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private svc = inject(SubscriptionsService);

  sub = signal<any>(null);
  loading = signal(true);
  error = signal<string | null>(null);
  showCancelModal = signal(false);
  cancelling = signal(false);
  cancelled = signal(false);

  async ngOnInit() {
    const token = this.route.snapshot.paramMap.get('token')!;
    try {
      this.sub.set(await this.svc.getPortal(token));
    } catch {
      this.error.set('Subscription not found or the link has expired.');
    } finally {
      this.loading.set(false);
    }
  }

  async doCancel() {
    const token = this.route.snapshot.paramMap.get('token')!;
    this.cancelling.set(true);
    try {
      await this.svc.portalCancel(token);
      this.cancelled.set(true);
      this.showCancelModal.set(false);
      const updated = { ...this.sub(), status: 'Cancelled' };
      this.sub.set(updated);
    } catch {
      // keep modal open
    } finally {
      this.cancelling.set(false);
    }
  }

  statusTone(s: string) {
    if (s === 'Active') return 'success';
    if (s === 'Trial') return 'primary';
    if (s === 'Cancelled') return 'neutral';
    return 'warning';
  }
}
