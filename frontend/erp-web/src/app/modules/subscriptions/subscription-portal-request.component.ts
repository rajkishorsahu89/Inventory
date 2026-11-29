import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SubscriptionsService } from './subscriptions.service';

@Component({
  selector: 'app-subscription-portal-request',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="min-h-screen flex flex-col items-center justify-center bg-surface px-4">

      <!-- Card -->
      <div class="w-full max-w-sm rounded-2xl border border-border bg-surface-raised p-8 shadow-sm">

        <!-- Logo / icon -->
        <div class="mb-6 flex flex-col items-center gap-3">
          <div class="flex size-12 items-center justify-center rounded-full bg-primary/10 text-primary">
            <svg class="size-6" fill="none" stroke="currentColor" stroke-width="1.5" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round"
                d="M21.75 6.75v10.5a2.25 2.25 0 01-2.25 2.25h-15a2.25 2.25 0 01-2.25-2.25V6.75m19.5 0A2.25 2.25 0 0019.5 4.5h-15a2.25 2.25 0 00-2.25 2.25m19.5 0v.243a2.25 2.25 0 01-1.07 1.916l-7.5 4.615a2.25 2.25 0 01-2.36 0L3.32 8.91a2.25 2.25 0 01-1.07-1.916V6.75" />
            </svg>
          </div>
          <div class="text-center">
            <h1 class="text-[18px] font-bold text-fg">Access Your Portal</h1>
            <p class="mt-1 text-[13px] text-fg-muted">Enter your email and we'll send you a link</p>
          </div>
        </div>

        @if (!sent()) {
          <!-- Form -->
          <form (ngSubmit)="submit()" class="space-y-4">
            <div>
              <label class="block text-[12px] font-medium text-fg-muted mb-1.5">Email address</label>
              <input
                [(ngModel)]="email" name="email" type="email" required
                placeholder="you@example.com"
                class="w-full rounded-lg border border-border bg-surface px-3.5 py-2.5 text-[13px] text-fg placeholder:text-fg-muted focus:outline-none focus:ring-2 focus:ring-primary/30" />
            </div>

            @if (error()) {
              <p class="text-[12px] text-danger">{{ error() }}</p>
            }

            <button type="submit" [disabled]="loading() || !email"
              class="w-full rounded-lg bg-primary px-4 py-2.5 text-[13px] font-semibold text-white transition-colors hover:bg-primary/90 disabled:opacity-50 disabled:cursor-not-allowed">
              @if (loading()) {
                <span class="flex items-center justify-center gap-2">
                  <span class="size-3.5 rounded-full border-2 border-white border-t-transparent animate-spin"></span>
                  Sending…
                </span>
              } @else {
                Send Me My Portal Link
              }
            </button>
          </form>

        } @else {
          <!-- Success state -->
          <div class="flex flex-col items-center gap-3 text-center py-2">
            <div class="flex size-10 items-center justify-center rounded-full bg-success/10 text-success">
              <svg class="size-5" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" d="M4.5 12.75l6 6 9-13.5" />
              </svg>
            </div>
            <p class="text-[14px] font-semibold text-fg">Check your inbox</p>
            <p class="text-[13px] text-fg-muted">
              If we found a subscription for <strong class="text-fg">{{ email }}</strong>,
              we've sent the portal link to that address.
            </p>
            <button (click)="reset()" class="mt-2 text-[12px] text-primary hover:underline">
              Try a different email
            </button>
          </div>
        }
      </div>

      <!-- Footer -->
      <p class="mt-6 text-[11px] text-fg-muted">
        Powered by <strong class="font-medium text-fg">StackKit Labs</strong>
      </p>
    </div>
  `,
})
export class SubscriptionPortalRequestComponent {
  private svc = inject(SubscriptionsService);

  email = '';
  loading = signal(false);
  sent = signal(false);
  error = signal<string | null>(null);

  async submit() {
    if (!this.email) return;
    this.loading.set(true);
    this.error.set(null);
    try {
      await this.svc.requestPortalAccess(this.email);
      this.sent.set(true);
    } catch {
      this.error.set('Something went wrong. Please try again.');
    } finally {
      this.loading.set(false);
    }
  }

  reset() {
    this.sent.set(false);
    this.email = '';
  }
}
