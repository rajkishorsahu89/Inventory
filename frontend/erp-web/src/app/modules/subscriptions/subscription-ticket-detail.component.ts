import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { SubscriptionsService, SubscriptionSupportTicket, TicketComment, UpdateTicketStatusRequest } from './subscriptions.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';

@Component({
  selector: 'app-subscription-ticket-detail',
  standalone: true,
  imports: [CommonModule, DatePipe, FormsModule, RouterLink,
    PageHeaderComponent, ButtonComponent, CardComponent, BadgeComponent,
    SkeletonComponent, IconComponent],
  template: `
<div class="space-y-6">
  @if (loading()) {
    <app-skeleton class="h-10 w-64 rounded-xl" />
    <app-skeleton class="h-40 rounded-2xl" />
    <app-skeleton class="h-80 rounded-2xl" />
  } @else if (ticket(); as t) {
    <app-page-header [title]="t.subject"
      [subtitle]="t.customerName + ' · ' + t.customerEmail"
      [breadcrumbs]="[
        { label: 'Subscribers', routerLink: '/subscriptions/list' },
        { label: t.customerName, routerLink: '/subscriptions/' + t.subscriptionId },
        { label: 'Ticket' }
      ]">
      <!-- Jira-style status picker -->
      <div class="relative">
        <button (click)="statusOpen.set(!statusOpen())"
          [class]="statusPillClass(statusForm.status)"
          class="inline-flex items-center gap-1.5 rounded-xl px-3 py-1 text-[11px] font-bold uppercase tracking-[.6px] transition-all hover:brightness-95 active:scale-95">
          {{ statusLabel(statusForm.status) }}
          <svg class="size-3 opacity-70 transition-transform" [class.rotate-180]="statusOpen()"
            fill="none" stroke="currentColor" stroke-width="2.5" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" d="M19.5 8.25l-7.5 7.5-7.5-7.5"/>
          </svg>
        </button>
        @if (statusOpen()) {
          <div class="fixed inset-0 z-40" (click)="statusOpen.set(false)"></div>
          <div class="absolute left-0 top-full z-50 mt-1.5 w-44 rounded-xl border border-border bg-surface shadow-lg shadow-black/10 overflow-hidden">
            <div class="px-3 py-2 border-b border-border">
              <p class="text-[10px] font-semibold uppercase tracking-[.6px] text-fg-muted">Change status</p>
            </div>
            @for (s of TICKET_STATUSES; track s) {
              <button (click)="pickStatus(s)"
                class="flex w-full items-center gap-2.5 px-3 py-2.5 text-left text-[12px] hover:bg-surface-hover transition-colors"
                [class.bg-surface-hover]="statusForm.status === s">
                <span [class]="statusDotClass(s)" class="size-2 rounded-full shrink-0"></span>
                <span class="font-medium text-fg">{{ statusLabel(s) }}</span>
                @if (statusForm.status === s) {
                  <svg class="ml-auto size-3.5 text-primary" fill="none" stroke="currentColor" stroke-width="2.5" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M4.5 12.75l6 6 9-13.5"/>
                  </svg>
                }
              </button>
            }
          </div>
        }
      </div>
      <app-button variant="secondary" [loading]="savingStatus()" [disabled]="savingStatus() || !statusChanged()" (click)="saveStatus()">
        Save
      </app-button>
    </app-page-header>

    <!-- Ticket info card -->
    <app-card>
      <div class="border-b border-border px-5 py-3.5 flex items-center gap-3">
        <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Ticket Details</h2>
        <app-badge [tone]="statusTone(t.status)">{{ t.status }}</app-badge>
        <app-badge [tone]="t.priority === 'High' ? 'danger' : t.priority === 'Medium' ? 'warning' : 'neutral'">{{ t.priority }}</app-badge>
      </div>
      <div class="px-5 py-4 space-y-3">
        <div>
          <p class="text-[11px] text-fg-muted">Subject</p>
          <p class="text-[14px] font-medium text-fg">{{ t.subject }}</p>
        </div>
        <div>
          <p class="text-[11px] text-fg-muted">Description</p>
          <p class="text-[13px] text-fg whitespace-pre-wrap">{{ t.description }}</p>
        </div>
        @if (t.resolution) {
          <div class="rounded-xl border border-success/30 bg-success/5 px-4 py-3">
            <p class="text-[11px] font-medium text-success mb-1">Resolution</p>
            <p class="text-[13px] text-fg whitespace-pre-wrap">{{ t.resolution }}</p>
          </div>
        }
        <div class="flex items-center gap-6 pt-1">
          <div>
            <p class="text-[11px] text-fg-muted">Submitted</p>
            <p class="text-[12px] text-fg">{{ t.createdAt | date:'medium' }}</p>
          </div>
          <div>
            <p class="text-[11px] text-fg-muted">Last Updated</p>
            <p class="text-[12px] text-fg">{{ t.updatedAt | date:'medium' }}</p>
          </div>
        </div>
      </div>
    </app-card>

    <!-- Resolution note (shown when resolving) -->
    @if (statusForm.status === 'Resolved' || statusForm.status === 'Closed') {
      <app-card>
        <div class="border-b border-border px-5 py-3.5">
          <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Resolution Note</h2>
        </div>
        <div class="px-5 py-4">
          <textarea [(ngModel)]="statusForm.resolution" rows="3" placeholder="Describe how the issue was resolved…"
            class="w-full rounded-xl border border-border bg-surface-hover px-3 py-2 text-[13px] text-fg transition-all focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"></textarea>
        </div>
      </app-card>
    }

    <!-- Conversation -->
    <app-card>
      <div class="border-b border-border px-5 py-3.5">
        <h2 class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Conversation ({{ comments().length }})</h2>
      </div>

      <!-- Thread -->
      <div class="px-5 py-4 space-y-4 max-h-[520px] overflow-y-auto scrollbar-thin-light">
        @if (comments().length === 0) {
          <p class="py-6 text-center text-[13px] text-fg-muted">No messages yet. Reply below to start the conversation.</p>
        }
        @for (c of comments(); track c.id) {
          <div [class]="c.authorType === 'Staff' ? 'flex justify-end' : 'flex justify-start'">
            <div [class]="c.authorType === 'Staff'
              ? 'max-w-[72%] rounded-2xl rounded-tr-sm bg-primary px-4 py-2.5 text-white'
              : 'max-w-[72%] rounded-2xl rounded-tl-sm border border-border bg-surface px-4 py-2.5'">
              <div class="mb-1 flex items-center gap-2">
                <span class="text-[11px] font-semibold" [class]="c.authorType === 'Staff' ? 'text-white/80' : 'text-fg-muted'">
                  {{ c.authorName }}
                </span>
                <span class="text-[10px]" [class]="c.authorType === 'Staff' ? 'text-white/60' : 'text-fg-subtle'">
                  {{ c.createdAt | date:'shortTime' }} · {{ c.createdAt | date:'mediumDate' }}
                </span>
              </div>
              <p class="text-[13px] whitespace-pre-wrap leading-relaxed" [class]="c.authorType === 'Staff' ? 'text-white' : 'text-fg'">{{ c.body }}</p>
            </div>
          </div>
        }
      </div>

      <!-- Reply box -->
      <div class="border-t border-border px-5 py-4">
        <textarea [(ngModel)]="replyText" rows="3" placeholder="Type your reply…"
          class="w-full rounded-xl border border-border bg-surface-hover px-3 py-2 text-[13px] text-fg transition-all focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10 resize-none"></textarea>
        <div class="mt-2 flex justify-end">
          <app-button [loading]="sendingReply()" [disabled]="sendingReply() || !replyText.trim()" (click)="sendReply()">
            <app-icon name="paper-airplane" [size]="3.5" />
            Send Reply
          </app-button>
        </div>
      </div>
    </app-card>
  }
</div>
  `,
})
export class SubscriptionTicketDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private svc = inject(SubscriptionsService);
  private toast = inject(ToastService);

  ticket = signal<SubscriptionSupportTicket | null>(null);
  comments = signal<TicketComment[]>([]);
  loading = signal(true);
  savingStatus = signal(false);
  sendingReply = signal(false);
  statusOpen = signal(false);
  replyText = '';
  statusForm: UpdateTicketStatusRequest = { status: 'Open', resolution: null };
  private _originalStatus = 'Open';
  statusChanged = () => this.statusForm.status !== this._originalStatus || !!this.statusForm.resolution;

  readonly TICKET_STATUSES = ['Open', 'InProgress', 'Resolved', 'Closed'];

  async ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    try {
      const { ticket, comments } = await this.svc.getTicketDetail(id);
      this.ticket.set(ticket);
      this.comments.set(comments);
      this.statusForm = { status: ticket.status, resolution: ticket.resolution };
      this._originalStatus = ticket.status;
    } catch {
      this.toast.error('Failed to load ticket.');
    } finally {
      this.loading.set(false);
    }
  }

  pickStatus(s: string) {
    this.statusForm = { ...this.statusForm, status: s };
    this.statusOpen.set(false);
  }

  async saveStatus() {
    const id = this.ticket()?.id;
    if (!id) return;
    this.savingStatus.set(true);
    try {
      await this.svc.updateTicketStatus(id, this.statusForm);
      this.toast.success('Status updated.');
      const { ticket, comments } = await this.svc.getTicketDetail(id);
      this.ticket.set(ticket);
      this.comments.set(comments);
      this._originalStatus = ticket.status;
    } catch {
      this.toast.error('Failed to update status.');
    } finally {
      this.savingStatus.set(false);
    }
  }

  async sendReply() {
    const id = this.ticket()?.id;
    const body = this.replyText.trim();
    if (!id || !body) return;
    this.sendingReply.set(true);
    try {
      await this.svc.addAdminComment(id, body);
      this.replyText = '';
      const { ticket, comments } = await this.svc.getTicketDetail(id);
      this.ticket.set(ticket);
      this.comments.set(comments);
    } catch {
      this.toast.error('Failed to send reply.');
    } finally {
      this.sendingReply.set(false);
    }
  }

  statusTone(s: string): 'warning' | 'primary' | 'success' | 'neutral' {
    if (s === 'Open') return 'warning';
    if (s === 'InProgress') return 'primary';
    if (s === 'Resolved') return 'success';
    return 'neutral';
  }

  statusLabel(s: string): string {
    if (s === 'InProgress') return 'In Progress';
    return s;
  }

  statusPillClass(s: string): string {
    const base = 'ring-1 ';
    if (s === 'Open')       return base + 'bg-amber-100 text-amber-700 ring-amber-300 dark:bg-amber-900/30 dark:text-amber-400 dark:ring-amber-700';
    if (s === 'InProgress') return base + 'bg-blue-100 text-blue-700 ring-blue-300 dark:bg-blue-900/30 dark:text-blue-400 dark:ring-blue-700';
    if (s === 'Resolved')   return base + 'bg-green-100 text-green-700 ring-green-300 dark:bg-green-900/30 dark:text-green-400 dark:ring-green-700';
    return base + 'bg-slate-100 text-slate-600 ring-slate-300 dark:bg-slate-800 dark:text-slate-400 dark:ring-slate-600';
  }

  statusDotClass(s: string): string {
    if (s === 'Open')       return 'bg-amber-500';
    if (s === 'InProgress') return 'bg-blue-500';
    if (s === 'Resolved')   return 'bg-green-500';
    return 'bg-slate-400';
  }
}
