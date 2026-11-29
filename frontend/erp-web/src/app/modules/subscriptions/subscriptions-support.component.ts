import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { SubscriptionsService, SubscriptionSupportTicket } from './subscriptions.service';

@Component({
  selector: 'app-subscriptions-support',
  standalone: true,
  imports: [DatePipe, RouterLink, FormsModule, BadgeComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  template: `
<div class="space-y-6">
  <app-page-header title="Support Tickets" subtitle="All customer-raised tickets across subscriptions"
    [breadcrumbs]="[{ label: 'Subscriptions', routerLink: '/subscriptions' }, { label: 'Support Tickets' }]">
  </app-page-header>

  <!-- Filter bar -->
  <div class="flex flex-wrap items-center gap-3">
    @for (s of STATUS_FILTERS; track s.value) {
      <button (click)="activeStatus.set(s.value)"
        class="rounded-xl px-3 py-1.5 text-[12px] font-semibold transition-all"
        [class]="activeStatus() === s.value
          ? 'bg-primary text-white'
          : 'bg-surface-hover text-fg-muted hover:text-fg border border-border'">
        {{ s.label }}
        @if (s.value) {
          <span class="ml-1 opacity-70">({{ countByStatus(s.value) }})</span>
        } @else {
          <span class="ml-1 opacity-70">({{ tickets().length }})</span>
        }
      </button>
    }
    <div class="ml-auto flex items-center gap-2 rounded-xl border border-border bg-surface px-3 py-1.5">
      <app-icon name="search" [size]="3.5" class="text-fg-muted" />
      <input [(ngModel)]="searchQuery" placeholder="Search subject or customer…"
        class="bg-transparent text-[13px] text-fg outline-none placeholder:text-fg-muted w-48" />
    </div>
  </div>

  @if (loading()) {
    <app-card>
      <div class="divide-y divide-border">
        @for (i of [1,2,3,4,5]; track i) { <app-skeleton class="mx-5 my-3 h-10 rounded-xl" /> }
      </div>
    </app-card>
  } @else {
    <app-card>
      @if (filtered().length === 0) {
        <div class="px-5 py-12 text-center text-[13px] text-fg-muted">No tickets found</div>
      } @else {
        <div class="divide-y divide-border">
          @for (t of filtered(); track t.id) {
            <a [routerLink]="['/subscriptions/support', t.id]"
              class="flex items-center gap-3 px-5 py-3.5 hover:bg-surface-hover transition-colors no-underline">
              <!-- Priority dot -->
              <span class="size-2 rounded-full shrink-0 mt-0.5"
                [class]="t.priority === 'High' ? 'bg-danger' : t.priority === 'Medium' ? 'bg-warning' : 'bg-fg-subtle'"></span>
              <div class="min-w-0 flex-1">
                <p class="truncate text-[13px] font-medium text-fg">{{ t.subject }}</p>
                <p class="text-[11px] text-fg-muted">{{ t.customerName }} · {{ t.customerEmail }}</p>
              </div>
              <app-badge [tone]="ticketStatusTone(t.status)" class="shrink-0 text-[10px]">
                {{ t.status === 'InProgress' ? 'In Progress' : t.status }}
              </app-badge>
              <app-badge [tone]="t.priority === 'High' ? 'danger' : t.priority === 'Medium' ? 'warning' : 'neutral'" class="shrink-0 text-[10px]">
                {{ t.priority }}
              </app-badge>
              <span class="text-[11px] text-fg-muted shrink-0 w-28 text-right">{{ t.createdAt | date:'mediumDate' }}</span>
              <app-icon name="chevron-right" [size]="3.5" class="text-fg-subtle shrink-0" />
            </a>
          }
        </div>
      }
    </app-card>
  }
</div>
  `,
})
export class SubscriptionsSupportComponent implements OnInit {
  private svc = inject(SubscriptionsService);

  tickets = signal<SubscriptionSupportTicket[]>([]);
  loading = signal(true);
  activeStatus = signal('');
  searchQuery = '';

  readonly STATUS_FILTERS = [
    { label: 'All', value: '' },
    { label: 'Open', value: 'Open' },
    { label: 'In Progress', value: 'InProgress' },
    { label: 'Resolved', value: 'Resolved' },
    { label: 'Closed', value: 'Closed' },
  ];

  countByStatus(status: string) {
    return this.tickets().filter(t => t.status === status).length;
  }

  readonly filtered = computed(() => {
    let list = this.tickets();
    if (this.activeStatus()) list = list.filter(t => t.status === this.activeStatus());
    const q = this.searchQuery.toLowerCase().trim();
    if (q) list = list.filter(t =>
      t.subject.toLowerCase().includes(q) || t.customerName.toLowerCase().includes(q) || t.customerEmail.toLowerCase().includes(q)
    );
    return list;
  });

  async ngOnInit() {
    try { this.tickets.set(await this.svc.getAllSupportTickets()); }
    finally { this.loading.set(false); }
  }

  ticketStatusTone(s: string): 'warning' | 'primary' | 'success' | 'neutral' {
    if (s === 'Open') return 'warning';
    if (s === 'InProgress') return 'primary';
    if (s === 'Resolved') return 'success';
    return 'neutral';
  }
}
