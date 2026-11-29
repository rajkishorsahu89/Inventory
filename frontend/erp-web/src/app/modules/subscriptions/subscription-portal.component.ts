import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { SubscriptionsService, SubscriptionSupportTicket, CreateSupportTicketRequest } from './subscriptions.service';
import { CardComponent } from '../../shared/components/card.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ModalComponent } from '../../shared/components/modal.component';

type Tab = 'overview' | 'payments' | 'quotations' | 'documents' | 'support';

@Component({
  selector: 'app-subscription-portal',
  standalone: true,
  imports: [CommonModule, DatePipe, CurrencyPipe, FormsModule,
    CardComponent, ButtonComponent, BadgeComponent, ModalComponent],
  template: `
    <div class="min-h-screen flex flex-col bg-surface">

      <!-- Header -->
      <header class="border-b border-border bg-surface-raised">
        <div class="mx-auto max-w-5xl px-4 lg:px-6 h-14 flex items-center justify-between">
          <div class="flex items-center gap-2.5">
            @if (orgLogoUrl()) {
              <img [src]="orgLogoUrl()" [alt]="orgName()" class="h-7 w-auto object-contain rounded" />
            } @else {
              <span class="flex size-7 items-center justify-center rounded-lg bg-primary text-white font-bold text-[13px]">
                {{ orgName().charAt(0).toUpperCase() }}
              </span>
            }
            <span class="text-[14px] font-semibold text-fg">{{ orgName() }}</span>
          </div>
          <span class="text-[12px] text-fg-muted">Customer Portal</span>
        </div>
      </header>

      <!-- Main Content -->
      <main class="flex-1 py-8 px-4 lg:px-6">
        <div class="mx-auto w-full max-w-5xl">

          @if (loading()) {
            <div class="flex flex-col items-center justify-center gap-3 py-24 text-fg-muted">
              <div class="size-6 rounded-full border-2 border-primary border-t-transparent animate-spin"></div>
              <span class="text-[13px]">Loading your subscription…</span>
            </div>

          } @else if (error()) {
            <div class="rounded-2xl border border-border bg-surface-raised p-10 text-center">
              <div class="mx-auto mb-4 flex size-12 items-center justify-center rounded-full bg-danger/10 text-danger">
                <svg class="size-6" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"/><line x1="12" x2="12" y1="8" y2="12"/><line x1="12" x2="12.01" y1="16" y2="16"/></svg>
              </div>
              <p class="text-[15px] font-semibold text-fg">Link not valid</p>
              <p class="mt-1 text-[13px] text-fg-muted">{{ error() }}</p>
            </div>

          } @else if (sub()) {
            <!-- Customer greeting -->
            <div class="mb-6 text-center">
              <div class="mx-auto mb-3 flex size-14 items-center justify-center rounded-full bg-primary/10 text-primary font-bold text-[18px]">
                {{ initials(sub()!.customerName) }}
              </div>
              <h1 class="text-[20px] font-bold text-fg">{{ sub()!.customerName }}</h1>
              <p class="mt-0.5 text-[13px] text-fg-muted">{{ sub()!.customerEmail }}</p>
            </div>

            <!-- Tabs -->
            <div class="mb-6 flex gap-1 overflow-x-auto border-b border-border pb-0">
              @for (t of tabs; track t.id) {
                <button (click)="activeTab.set(t.id)"
                  class="relative shrink-0 px-4 py-2.5 text-[13px] font-medium transition-colors"
                  [class.text-primary]="activeTab() === t.id"
                  [class.text-fg-muted]="activeTab() !== t.id"
                  [class.hover:text-fg]="activeTab() !== t.id">
                  {{ t.label }}
                  @if (t.badge && t.badge() > 0) {
                    <span class="ml-1.5 rounded-full bg-primary px-1.5 py-0.5 text-[10px] font-semibold text-white">{{ t.badge() }}</span>
                  }
                  @if (activeTab() === t.id) {
                    <span class="absolute bottom-0 left-0 right-0 h-0.5 rounded-t bg-primary"></span>
                  }
                </button>
              }
            </div>

            <!-- ── Overview Tab ───────────────────────────────────────────── -->
            @if (activeTab() === 'overview') {
              <div class="grid gap-6" [class.lg:grid-cols-2]="plans().length >= 1">

                <!-- Left: Subscription details + actions -->
                <div class="space-y-4">
                  <app-card>
                    <div class="border-b border-border px-5 py-3.5 flex items-center justify-between">
                      <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Subscription Details</h2>
                      <app-badge [tone]="statusTone(sub()!.status)">{{ sub()!.status }}</app-badge>
                    </div>
                    <div class="divide-y divide-border">
                      <div class="flex items-center justify-between px-5 py-3.5">
                        <span class="text-[13px] text-fg-muted">Plan</span>
                        <span class="text-[13px] font-semibold text-fg">{{ sub()!.planName }}</span>
                      </div>
                      <div class="flex items-center justify-between px-5 py-3.5">
                        <span class="text-[13px] text-fg-muted">Billing Cycle</span>
                        <span class="text-[13px] font-semibold text-fg">{{ sub()!.billingCycle }}</span>
                      </div>
                      <div class="flex items-center justify-between px-5 py-3.5">
                        <span class="text-[13px] text-fg-muted">Amount</span>
                        <span class="text-[13px] font-semibold text-fg">{{ sub()!.price | currency:'INR':'symbol-narrow':'1.0-0' }}
                          <span class="text-[11px] text-fg-muted font-normal">/ {{ sub()!.billingCycle === 'Monthly' ? 'mo' : sub()!.billingCycle === 'Annual' ? 'yr' : 'qtr' }}</span>
                        </span>
                      </div>
                      @if (sub()!.trialEndsAt && sub()!.status === 'Trial') {
                        <div class="flex items-center justify-between px-5 py-3.5">
                          <span class="text-[13px] text-fg-muted">Trial Ends</span>
                          <span class="text-[13px] font-semibold text-warning">{{ sub()!.trialEndsAt | date:'mediumDate' }}</span>
                        </div>
                      }
                      <div class="flex items-center justify-between px-5 py-3.5">
                        <span class="text-[13px] text-fg-muted">Next Renewal</span>
                        <span class="text-[13px] font-semibold text-fg">{{ sub()!.currentPeriodEnd | date:'mediumDate' }}</span>
                      </div>
                      <div class="flex items-center justify-between px-5 py-3.5">
                        <span class="text-[13px] text-fg-muted">Member Since</span>
                        <span class="text-[13px] text-fg">{{ sub()!.createdAt | date:'mediumDate' }}</span>
                      </div>
                    </div>
                  </app-card>

                  @if (cancelled()) {
                    <div class="rounded-xl border border-success/30 bg-success/8 px-5 py-4">
                      <p class="text-[13px] font-semibold text-success">Subscription cancelled successfully.</p>
                      <p class="mt-0.5 text-[12px] text-fg-muted">Your access continues until {{ sub()!.currentPeriodEnd | date:'mediumDate' }}.</p>
                    </div>
                  }

                  @if (sub()!.status !== 'Cancelled') {
                    <app-button variant="danger" (click)="showCancelModal.set(true)">
                      Cancel Subscription
                    </app-button>
                  }
                </div>

                <!-- Right: Available Plans -->
                @if (plans().length >= 1) {
                  <div>
                    <h2 class="mb-3 text-[13px] font-bold uppercase tracking-[.8px] text-fg-muted">Available Plans</h2>
                    <div class="space-y-3">
                      @for (plan of plans(); track plan.id) {
                        <div class="relative rounded-xl border p-4 transition-all"
                          [class.border-primary]="plan.id === sub()!.planId"
                          [class.ring-1]="plan.id === sub()!.planId"
                          [class.ring-primary]="plan.id === sub()!.planId"
                          [class.border-border]="plan.id !== sub()!.planId"
                          [class.bg-surface-raised]="plan.id !== sub()!.planId">
                          @if (plan.id === sub()!.planId) {
                            <span class="absolute right-3 top-3 rounded-full bg-primary px-2 py-0.5 text-[10px] font-semibold text-white">Current</span>
                          }
                          <p class="text-[14px] font-semibold text-fg pr-16">{{ plan.name }}</p>
                          @if (plan.description) {
                            <p class="mt-0.5 text-[12px] text-fg-muted line-clamp-2">{{ plan.description }}</p>
                          }
                          <div class="mt-2 flex items-end gap-1">
                            <span class="text-[20px] font-bold text-fg tabular-nums">{{ plan.price | currency:'INR':'symbol-narrow':'1.0-0' }}</span>
                            <span class="mb-0.5 text-[12px] text-fg-muted">/ {{ plan.billingCycle === 'Monthly' ? 'mo' : plan.billingCycle === 'Annual' ? 'yr' : 'qtr' }}</span>
                          </div>
                          @if (plan.trialDays > 0 && plan.id !== sub()!.planId) {
                            <p class="mt-1 text-[11px] text-primary">{{ plan.trialDays }}-day free trial</p>
                          }
                          @if (plan.id !== sub()!.planId) {
                            <div class="mt-3">
                              @if (orgEmail()) {
                                <a [href]="'mailto:' + orgEmail() + '?subject=Plan Change Request – ' + plan.name"
                                  class="inline-flex items-center rounded-lg bg-primary px-3 py-1.5 text-[12px] font-medium text-white hover:bg-primary/90 transition-colors">
                                  Contact to Switch
                                </a>
                              } @else {
                                <span class="text-[12px] text-fg-muted italic">Contact support to switch</span>
                              }
                            </div>
                          }
                        </div>
                      }
                    </div>
                  </div>
                }
              </div>
            }

            <!-- ── Payments Tab ───────────────────────────────────────────── -->
            @if (activeTab() === 'payments') {
              <app-card>
                <div class="border-b border-border px-5 py-3.5">
                  <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Payment History</h2>
                </div>
                @if (payments().length === 0) {
                  <div class="px-5 py-10 text-center text-[13px] text-fg-muted">No payments recorded yet.</div>
                } @else {
                  <div class="divide-y divide-border">
                    @for (p of payments(); track p.id) {
                      <div class="flex items-center justify-between gap-4 px-5 py-3.5">
                        <div class="min-w-0 flex-1">
                          <p class="text-[13px] font-medium text-fg">{{ p.billingPeriod }}</p>
                          <p class="mt-0.5 text-[11px] text-fg-muted">
                            {{ p.paidAt ? (p.paidAt | date:'mediumDate') : 'Pending' }}
                            @if (p.method) { · {{ p.method }} }
                          </p>
                        </div>
                        <div class="shrink-0 text-right">
                          <p class="text-[13px] font-semibold text-fg tabular-nums">{{ p.amount | currency:'INR':'symbol-narrow':'1.0-0' }}</p>
                          <app-badge [tone]="paymentTone(p.status)" class="mt-0.5">{{ p.status }}</app-badge>
                        </div>
                      </div>
                    }
                  </div>
                }
              </app-card>
            }

            <!-- ── Quotations Tab ─────────────────────────────────────────── -->
            @if (activeTab() === 'quotations') {
              <div class="space-y-3">
                @if (quotations().length === 0) {
                  <app-card>
                    <div class="px-5 py-10 text-center text-[13px] text-fg-muted">No pending quotations.</div>
                  </app-card>
                } @else {
                  @for (q of quotations(); track q.id) {
                    <app-card>
                      <div class="px-5 py-4">
                        <div class="flex items-start justify-between gap-4">
                          <div class="min-w-0 flex-1">
                            <div class="flex items-center gap-2">
                              <p class="text-[14px] font-semibold text-fg">{{ q.quoteNumber }}</p>
                              <app-badge [tone]="q.status === 'Sent' ? 'primary' : 'neutral'">{{ q.status }}</app-badge>
                            </div>
                            <p class="mt-1 text-[12px] text-fg-muted">{{ q.quoteDate | date:'mediumDate' }}
                              @if (q.expiryDate) { · Expires {{ q.expiryDate | date:'mediumDate' }} }
                            </p>
                            @if (q.notes) { <p class="mt-1.5 text-[12px] text-fg-muted">{{ q.notes }}</p> }
                            <div class="mt-2 space-y-1">
                              @for (line of q.lines; track line.id) {
                                <div class="flex justify-between text-[12px]">
                                  <span class="text-fg-muted">{{ line.description }} × {{ line.quantity }}</span>
                                  <span class="text-fg tabular-nums">{{ (line.unitPrice * line.quantity) | currency:'INR':'symbol-narrow':'1.0-0' }}</span>
                                </div>
                              }
                            </div>
                          </div>
                          <div class="shrink-0 text-right">
                            <p class="text-[18px] font-bold text-fg tabular-nums">{{ q.lines?.reduce(lineTotal, 0) | currency:'INR':'symbol-narrow':'1.0-0' }}</p>
                          </div>
                        </div>
                        @if (q.status === 'Sent') {
                          <div class="mt-4 flex gap-2">
                            <app-button variant="primary" [loading]="actingQuotation() === q.id" (click)="acceptQuotation(q.id)">Accept</app-button>
                            <app-button variant="danger" [loading]="actingQuotation() === q.id" (click)="rejectQuotation(q.id)">Decline</app-button>
                          </div>
                        }
                      </div>
                    </app-card>
                  }
                }
              </div>
            }

            <!-- ── Documents Tab ──────────────────────────────────────────── -->
            @if (activeTab() === 'documents') {
              <div class="space-y-4">
                <!-- Contracts -->
                @if (contracts().length > 0) {
                  <app-card>
                    <div class="border-b border-border px-5 py-3.5">
                      <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Contracts</h2>
                    </div>
                    <div class="divide-y divide-border">
                      @for (c of contracts(); track c.id) {
                        <div class="flex items-center justify-between gap-4 px-5 py-3.5">
                          <div class="min-w-0 flex-1">
                            <p class="text-[13px] font-medium text-fg truncate">{{ c.title }}</p>
                            <p class="mt-0.5 text-[11px] text-fg-muted">{{ c.contractNumber }} · {{ c.contractType }} · {{ c.startDate | date:'mediumDate' }}</p>
                          </div>
                          <div class="flex items-center gap-2 shrink-0">
                            <app-badge [tone]="contractTone(c.status)">{{ c.status }}</app-badge>
                            @if (c.signingToken) {
                              <a [href]="'/api/public/contracts/sign/' + c.signingToken + '/pdf'" target="_blank"
                                class="inline-flex items-center gap-1 rounded-lg border border-border px-2.5 py-1 text-[12px] text-fg-muted hover:bg-surface-hover transition-colors">
                                Download PDF
                              </a>
                              @if (c.status === 'PendingSigning') {
                                <a [href]="'/api/public/contracts/sign/' + c.signingToken" target="_blank"
                                  class="inline-flex items-center gap-1 rounded-lg bg-primary px-2.5 py-1 text-[12px] font-medium text-white hover:bg-primary/90 transition-colors">
                                  Sign
                                </a>
                              }
                            }
                          </div>
                        </div>
                      }
                    </div>
                  </app-card>
                }

                <!-- Payments as receipts -->
                @if (payments().length > 0) {
                  <app-card>
                    <div class="border-b border-border px-5 py-3.5">
                      <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Payment Receipts</h2>
                    </div>
                    <div class="divide-y divide-border">
                      @for (p of payments(); track p.id) {
                        @if (p.status === 'Paid') {
                          <div class="flex items-center justify-between gap-4 px-5 py-3.5">
                            <div>
                              <p class="text-[13px] font-medium text-fg">Receipt — {{ p.billingPeriod }}</p>
                              <p class="mt-0.5 text-[11px] text-fg-muted">Paid {{ p.paidAt | date:'mediumDate' }} · {{ p.amount | currency:'INR':'symbol-narrow':'1.0-0' }}</p>
                            </div>
                            <a [href]="portalPdfUrl(p.id)" target="_blank"
                              class="shrink-0 inline-flex items-center gap-1 rounded-lg border border-border px-2.5 py-1 text-[12px] text-fg-muted hover:bg-surface-hover transition-colors">
                              Download PDF
                            </a>
                          </div>
                        }
                      }
                    </div>
                  </app-card>
                }

                @if (contracts().length === 0 && payments().filter(p => p.status === 'Paid').length === 0) {
                  <app-card>
                    <div class="px-5 py-10 text-center text-[13px] text-fg-muted">No documents available yet.</div>
                  </app-card>
                }
              </div>
            }

            <!-- ── Support Tab ────────────────────────────────────────────── -->
            @if (activeTab() === 'support') {
              <div class="space-y-4">
                <!-- New ticket form -->
                <app-card>
                  <div class="border-b border-border px-5 py-3.5">
                    <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">New Support Request</h2>
                  </div>
                  <div class="px-5 py-4 space-y-3">
                    <div>
                      <label class="block text-[12px] font-medium text-fg-muted mb-1">Subject</label>
                      <input [(ngModel)]="ticketForm.subject" placeholder="Describe your issue in one line"
                        class="w-full rounded-lg border border-border bg-surface px-3 py-2 text-[13px] text-fg placeholder:text-fg-muted focus:outline-none focus:ring-2 focus:ring-primary/30" />
                    </div>
                    <div>
                      <label class="block text-[12px] font-medium text-fg-muted mb-1">Description</label>
                      <textarea [(ngModel)]="ticketForm.description" rows="4" placeholder="Provide more details about the issue…"
                        class="w-full rounded-lg border border-border bg-surface px-3 py-2 text-[13px] text-fg placeholder:text-fg-muted focus:outline-none focus:ring-2 focus:ring-primary/30 resize-none"></textarea>
                    </div>
                    <div>
                      <label class="block text-[12px] font-medium text-fg-muted mb-1">Priority</label>
                      <select [(ngModel)]="ticketForm.priority"
                        class="rounded-lg border border-border bg-surface px-3 py-2 text-[13px] text-fg focus:outline-none focus:ring-2 focus:ring-primary/30">
                        <option value="Low">Low</option>
                        <option value="Medium">Medium</option>
                        <option value="High">High</option>
                      </select>
                    </div>
                    <app-button variant="primary" [loading]="submittingTicket()" [disabled]="!ticketForm.subject || !ticketForm.description" (click)="submitTicket()">
                      Submit Request
                    </app-button>
                  </div>
                </app-card>

                <!-- Existing tickets -->
                @if (supportTickets().length > 0) {
                  <app-card>
                    <div class="border-b border-border px-5 py-3.5">
                      <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Your Requests</h2>
                    </div>
                    <div class="divide-y divide-border">
                      @for (t of supportTickets(); track t.id) {
                        <div class="px-5 py-4">
                          <div class="flex items-start justify-between gap-3">
                            <div class="min-w-0 flex-1">
                              <p class="text-[13px] font-medium text-fg">{{ t.subject }}</p>
                              <p class="mt-0.5 text-[11px] text-fg-muted">{{ t.createdAt | date:'mediumDate' }} · Priority: {{ t.priority }}</p>
                              <p class="mt-1.5 text-[12px] text-fg-muted line-clamp-2">{{ t.description }}</p>
                              @if (t.resolution) {
                                <div class="mt-2 rounded-lg bg-success/8 border border-success/20 px-3 py-2">
                                  <p class="text-[11px] font-semibold text-success">Resolution</p>
                                  <p class="mt-0.5 text-[12px] text-fg">{{ t.resolution }}</p>
                                </div>
                              }
                            </div>
                            <app-badge [tone]="ticketTone(t.status)">{{ t.status }}</app-badge>
                          </div>
                        </div>
                      }
                    </div>
                  </app-card>
                }
              </div>
            }
          }
        </div>
      </main>

      <!-- Footer -->
      <footer class="border-t border-border bg-surface-raised">
        <div class="mx-auto max-w-5xl px-4 lg:px-6 py-4 flex flex-col sm:flex-row items-center justify-between gap-2">
          <span class="text-[11px] text-fg-muted">&copy; {{ year }} {{ orgName() }}. All rights reserved.</span>
          <span class="text-[11px] text-fg-muted">Powered by <strong class="font-medium text-fg">StackKit Labs</strong></span>
        </div>
      </footer>
    </div>

    @if (showCancelModal()) {
      <app-modal title="Cancel Subscription" (close)="showCancelModal.set(false)">
        <p class="text-[13px] text-fg-muted">
          Are you sure you want to cancel your <strong class="text-fg">{{ sub()?.planName }}</strong> subscription?
          You will retain access until <strong class="text-fg">{{ sub()?.currentPeriodEnd | date:'mediumDate' }}</strong>.
        </p>
        <div class="flex gap-2 mt-5 justify-end">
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
  orgName = signal('');
  orgLogoUrl = signal<string | null>(null);
  orgEmail = signal<string | null>(null);
  plans = signal<any[]>([]);
  payments = signal<any[]>([]);
  quotations = signal<any[]>([]);
  contracts = signal<any[]>([]);
  supportTickets = signal<SubscriptionSupportTicket[]>([]);

  loading = signal(true);
  error = signal<string | null>(null);
  showCancelModal = signal(false);
  cancelling = signal(false);
  cancelled = signal(false);
  activeTab = signal<Tab>('overview');
  actingQuotation = signal<string | null>(null);
  submittingTicket = signal(false);

  ticketForm: CreateSupportTicketRequest = { subject: '', description: '', priority: 'Medium' };

  readonly year = new Date().getFullYear();

  readonly tabs = [
    { id: 'overview' as Tab, label: 'Overview', badge: null },
    { id: 'payments' as Tab, label: 'Payments', badge: computed(() => this.payments().length) },
    { id: 'quotations' as Tab, label: 'Quotations', badge: computed(() => this.quotations().filter((q: any) => q.status === 'Sent').length) },
    { id: 'documents' as Tab, label: 'Documents', badge: computed(() => this.contracts().length + this.payments().filter((p: any) => p.status === 'Paid').length) },
    { id: 'support' as Tab, label: 'Support', badge: computed(() => this.supportTickets().filter(t => t.status === 'Open' || t.status === 'InProgress').length) },
  ];

  async ngOnInit() {
    const token = this.route.snapshot.paramMap.get('token')!;
    try {
      const data = await this.svc.getPortal(token);
      this.orgName.set(data.orgName ?? 'StackKit Labs | ERP Platform');
      this.orgLogoUrl.set(data.orgLogoUrl ?? null);
      this.orgEmail.set(data.orgEmail ?? null);
      this.plans.set(data.plans ?? []);
      this.payments.set(data.payments ?? []);
      this.quotations.set(data.quotations ?? []);
      this.contracts.set(data.contracts ?? []);
      this.supportTickets.set(data.supportTickets ?? []);
      this.sub.set(data);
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
      this.sub.set({ ...this.sub(), status: 'Cancelled' });
    } catch { /* keep modal open */ }
    finally { this.cancelling.set(false); }
  }

  async acceptQuotation(id: string) {
    const token = this.route.snapshot.paramMap.get('token')!;
    this.actingQuotation.set(id);
    try {
      await this.svc.portalAcceptQuotation(token, id);
      this.quotations.update(qs => qs.map(q => q.id === id ? { ...q, status: 'Accepted' } : q));
    } catch { /* ignore */ }
    finally { this.actingQuotation.set(null); }
  }

  async rejectQuotation(id: string) {
    const token = this.route.snapshot.paramMap.get('token')!;
    this.actingQuotation.set(id);
    try {
      await this.svc.portalRejectQuotation(token, id);
      this.quotations.update(qs => qs.map(q => q.id === id ? { ...q, status: 'Rejected' } : q));
    } catch { /* ignore */ }
    finally { this.actingQuotation.set(null); }
  }

  async submitTicket() {
    const token = this.route.snapshot.paramMap.get('token')!;
    if (!this.ticketForm.subject || !this.ticketForm.description) return;
    this.submittingTicket.set(true);
    try {
      await this.svc.portalCreateTicket(token, this.ticketForm);
      const newTicket: SubscriptionSupportTicket = {
        id: crypto.randomUUID(), subscriptionId: this.sub()?.id,
        customerName: this.sub()?.customerName, customerEmail: this.sub()?.customerEmail,
        subject: this.ticketForm.subject, description: this.ticketForm.description,
        priority: this.ticketForm.priority, status: 'Open', resolution: null,
        createdAt: new Date().toISOString(), updatedAt: new Date().toISOString(),
      };
      this.supportTickets.update(ts => [newTicket, ...ts]);
      this.ticketForm = { subject: '', description: '', priority: 'Medium' };
    } catch { /* ignore */ }
    finally { this.submittingTicket.set(false); }
  }

  portalPdfUrl(paymentId: string): string {
    const token = this.route.snapshot.paramMap.get('token')!;
    return `/api/subscriptions/portal/${token}/payments/${paymentId}/receipt`;
  }

  statusTone(s: string) {
    if (s === 'Active') return 'success';
    if (s === 'Trial') return 'primary';
    if (s === 'Cancelled') return 'neutral';
    return 'warning';
  }

  paymentTone(s: string): 'success' | 'danger' | 'warning' | 'neutral' {
    if (s === 'Paid') return 'success';
    if (s === 'Failed') return 'danger';
    if (s === 'Overdue') return 'warning';
    return 'neutral';
  }

  contractTone(s: string): 'success' | 'primary' | 'warning' | 'neutral' {
    if (s === 'Active') return 'success';
    if (s === 'PendingSigning') return 'primary';
    if (s === 'Expired') return 'warning';
    return 'neutral';
  }

  ticketTone(s: string): 'danger' | 'warning' | 'success' | 'neutral' {
    if (s === 'Open') return 'danger';
    if (s === 'InProgress') return 'warning';
    if (s === 'Resolved') return 'success';
    return 'neutral';
  }

  lineTotal = (sum: number, l: any) => sum + l.unitPrice * l.quantity;

  initials(name: string): string {
    return name.split(' ').map((p: string) => p[0]).join('').slice(0, 2).toUpperCase();
  }
}
