import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { SubscriptionsService, Subscription, SubscriptionPlan, SubscriptionHistoryEntry, SubscriptionPayment, SubscriptionRevenueEntry, SubscriptionSupportTicket, RecordPaymentRequest, ChangePlanRequest, UpdateTicketStatusRequest } from './subscriptions.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { InputComponent } from '../../shared/components/input.component';
import { IconComponent } from '../../shared/components/icon.component';

@Component({
  selector: 'app-subscription-detail',
  standalone: true,
  imports: [CommonModule, DatePipe, CurrencyPipe, FormsModule, RouterLink,
    PageHeaderComponent, ButtonComponent, CardComponent, BadgeComponent,
    SkeletonComponent, ModalComponent, InputComponent, IconComponent],
  templateUrl: './subscription-detail.component.html',
})
export class SubscriptionDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private svc = inject(SubscriptionsService);
  private toast = inject(ToastService);

  sub = signal<Subscription | null>(null);
  history = signal<SubscriptionHistoryEntry[]>([]);
  payments = signal<SubscriptionPayment[]>([]);
  revenueEntries = signal<SubscriptionRevenueEntry[]>([]);
  supportTickets = signal<SubscriptionSupportTicket[]>([]);
  loading = signal(true);
  acting = signal(false);

  // Support ticket status modal
  showTicketStatusModal = signal(false);
  selectedTicket = signal<SubscriptionSupportTicket | null>(null);
  ticketStatusForm: UpdateTicketStatusRequest = { status: 'Open', resolution: null };
  savingTicketStatus = signal(false);

  // Record payment modal
  showPaymentModal = signal(false);
  savingPayment = signal(false);
  paymentForm: RecordPaymentRequest = { amount: 0, billingPeriod: '', paidAt: '', method: 'Bank Transfer', notes: null };

  // Send reminder modal
  showReminderModal = signal(false);
  reminderEmail = signal('');
  sendingReminder = signal(false);

  // Cancel / Pause confirm
  showCancelModal = signal(false);
  showPauseModal = signal(false);

  // Change plan modal
  showChangePlanModal = signal(false);
  availablePlans = signal<SubscriptionPlan[]>([]);
  changePlanForm: ChangePlanRequest = { newPlanId: '', effective: 'Immediate' };
  changingPlan = signal(false);

  readonly METHODS = ['Bank Transfer', 'UPI', 'Credit Card', 'Cheque', 'Cash', 'Other'];

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id')!;
    try {
      const [sub, history, payments, revenue, tickets] = await Promise.all([
        this.svc.getById(id),
        this.svc.getHistory(id),
        this.svc.getPayments(id),
        this.svc.getRevenueEntries(id),
        this.svc.getSubscriptionTickets(id).catch(() => [] as SubscriptionSupportTicket[]),
      ]);
      this.sub.set(sub);
      this.history.set(history);
      this.payments.set(payments);
      this.revenueEntries.set(revenue);
      this.supportTickets.set(tickets);
      this.reminderEmail.set(sub.customerEmail);
    } catch {
      this.toast.error('Failed to load subscription.');
    } finally {
      this.loading.set(false);
    }
  }

  openPaymentModal() {
    const s = this.sub();
    this.paymentForm = {
      amount: s?.price ?? 0,
      billingPeriod: new Date().toISOString().slice(0, 7),
      paidAt: new Date().toISOString().slice(0, 10),
      method: 'Bank Transfer',
      notes: null,
    };
    this.showPaymentModal.set(true);
  }

  async savePayment() {
    const id = this.sub()?.id;
    if (!id) return;
    this.savingPayment.set(true);
    try {
      await this.svc.recordPayment(id, this.paymentForm);
      this.toast.success('Payment recorded.');
      this.showPaymentModal.set(false);
      const [payments, history] = await Promise.all([
        this.svc.getPayments(id),
        this.svc.getHistory(id),
      ]);
      this.payments.set(payments);
      this.history.set(history);
    } catch {
      this.toast.error('Failed to record payment.');
    } finally {
      this.savingPayment.set(false);
    }
  }

  async sendReminder() {
    const id = this.sub()?.id;
    const email = this.reminderEmail().trim();
    if (!id || !email) return;
    this.sendingReminder.set(true);
    try {
      await this.svc.sendPaymentReminder(id, email);
      this.toast.success('Payment reminder sent to ' + email);
      this.showReminderModal.set(false);
    } catch {
      this.toast.error('Failed to send reminder.');
    } finally {
      this.sendingReminder.set(false);
    }
  }

  async doCancel() {
    const id = this.sub()?.id;
    if (!id) return;
    this.acting.set(true);
    try {
      await this.svc.cancel(id);
      this.toast.info('Subscription cancelled.');
      this.showCancelModal.set(false);
      this.sub.set(await this.svc.getById(id));
      this.history.set(await this.svc.getHistory(id));
    } catch {
      this.toast.error('Failed to cancel subscription.');
    } finally {
      this.acting.set(false);
    }
  }

  async doPause() {
    const id = this.sub()?.id;
    if (!id) return;
    this.acting.set(true);
    try {
      await this.svc.pause(id);
      this.toast.info('Subscription paused.');
      this.showPauseModal.set(false);
      this.sub.set(await this.svc.getById(id));
      this.history.set(await this.svc.getHistory(id));
    } catch {
      this.toast.error('Failed to pause subscription.');
    } finally {
      this.acting.set(false);
    }
  }

  async openChangePlan() {
    if (!this.availablePlans().length) {
      try { this.availablePlans.set(await this.svc.getPlans()); } catch { /* non-critical */ }
    }
    this.changePlanForm = { newPlanId: '', effective: 'Immediate' };
    this.showChangePlanModal.set(true);
  }

  async doChangePlan() {
    const id = this.sub()?.id;
    if (!id || !this.changePlanForm.newPlanId) return;
    this.changingPlan.set(true);
    try {
      await this.svc.changePlan(id, this.changePlanForm);
      this.toast.success('Plan changed successfully.');
      this.showChangePlanModal.set(false);
      const [sub, history, payments] = await Promise.all([
        this.svc.getById(id), this.svc.getHistory(id), this.svc.getPayments(id),
      ]);
      this.sub.set(sub); this.history.set(history); this.payments.set(payments);
    } catch {
      this.toast.error('Failed to change plan.');
    } finally {
      this.changingPlan.set(false);
    }
  }

  async doResume() {
    const id = this.sub()?.id;
    if (!id) return;
    this.acting.set(true);
    try {
      await this.svc.resume(id);
      this.toast.success('Subscription resumed.');
      this.sub.set(await this.svc.getById(id));
      this.history.set(await this.svc.getHistory(id));
    } catch {
      this.toast.error('Failed to resume subscription.');
    } finally {
      this.acting.set(false);
    }
  }

  statusTone(s: string): 'success' | 'primary' | 'warning' | 'neutral' {
    if (s === 'Active') return 'success';
    if (s === 'Trial') return 'primary';
    if (s === 'Paused') return 'warning';
    return 'neutral';
  }

  copied = signal(false);

  async copyPortalLink(token: string) {
    try {
      await navigator.clipboard.writeText(`${window.location.origin}/subscriptions/portal/${token}`);
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), 2000);
    } catch {
      this.toast.error('Could not copy to clipboard.');
    }
  }

  retryingPaymentId = signal<string | null>(null);

  async retryPayment(paymentId: string) {
    this.retryingPaymentId.set(paymentId);
    try {
      await this.svc.retryPayment(paymentId);
      this.toast.success('Payment retry initiated.');
      const id = this.sub()?.id;
      if (id) this.payments.set(await this.svc.getPayments(id));
    } catch {
      this.toast.error('Failed to retry payment.');
    } finally {
      this.retryingPaymentId.set(null);
    }
  }

  paymentStatusTone(s: string): 'success' | 'danger' | 'warning' | 'neutral' {
    if (s === 'Paid') return 'success';
    if (s === 'Failed') return 'danger';
    if (s === 'Overdue') return 'warning';
    return 'neutral';
  }

  historyIcon(event: string): string {
    const map: Record<string, string> = {
      Created: '📄', Activated: '✅', TrialStarted: '🕐', TrialConverted: '🔄',
      Paused: '⏸', Resumed: '▶', Cancelled: '🚫', PlanChanged: '🔄',
      PaymentReceived: '💰', ReminderSent: '📧',
    };
    return map[event] ?? '•';
  }

  initials(name: string): string {
    return name.split(' ').map(p => p[0]).join('').slice(0, 2).toUpperCase();
  }

  openTicketStatus(t: SubscriptionSupportTicket) {
    this.selectedTicket.set(t);
    this.ticketStatusForm = { status: t.status, resolution: t.resolution };
    this.showTicketStatusModal.set(true);
  }

  async saveTicketStatus() {
    const ticket = this.selectedTicket();
    if (!ticket) return;
    this.savingTicketStatus.set(true);
    try {
      await this.svc.updateTicketStatus(ticket.id, this.ticketStatusForm);
      this.toast.success('Ticket updated.');
      this.showTicketStatusModal.set(false);
      const id = this.sub()?.id;
      if (id) this.supportTickets.set(await this.svc.getSubscriptionTickets(id));
    } catch {
      this.toast.error('Failed to update ticket.');
    } finally {
      this.savingTicketStatus.set(false);
    }
  }

  ticketStatusTone(s: string): 'warning' | 'primary' | 'success' | 'neutral' {
    if (s === 'Open') return 'warning';
    if (s === 'InProgress') return 'primary';
    if (s === 'Resolved') return 'success';
    return 'neutral';
  }

  readonly TICKET_STATUSES = ['Open', 'InProgress', 'Resolved', 'Closed'];
}
