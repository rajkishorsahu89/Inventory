import { Component, inject, signal, computed, OnInit } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ConversationService, ConversationDto } from '../crm/inbox/conversation.service';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';

@Component({
  selector: 'app-marketing-inbox',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Marketing Inbox" subtitle="Conversations started from broadcast campaigns." />

      <!-- Filters -->
      <div class="flex flex-wrap gap-2">
        <div class="relative min-w-[180px] flex-1">
          <app-icon name="search" [size]="4" class="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-fg-muted" />
          <input
            class="w-full rounded-[5px] border border-border bg-surface py-2 pl-9 pr-3 text-[13px] text-fg placeholder:text-fg-muted focus:border-primary focus:outline-none"
            placeholder="Search conversations…"
            [(ngModel)]="searchQuery"
            (ngModelChange)="onSearch()" />
        </div>
        <select
          class="rounded-[5px] border border-border bg-surface px-3 py-2 text-[13px] text-fg focus:border-primary focus:outline-none"
          [(ngModel)]="statusFilter"
          (ngModelChange)="applyFilters()">
          <option value="">All statuses</option>
          <option value="Open">Open</option>
          <option value="Pending">Pending</option>
          <option value="Closed">Closed</option>
        </select>
        <select
          class="rounded-[5px] border border-border bg-surface px-3 py-2 text-[13px] text-fg focus:border-primary focus:outline-none"
          [(ngModel)]="channelFilter"
          (ngModelChange)="applyFilters()">
          <option value="">All channels</option>
          <option value="WhatsApp">WhatsApp</option>
          <option value="Instagram">Instagram</option>
          <option value="Email">Email</option>
        </select>
      </div>

      @if (loading()) {
        <app-card><div class="p-5"><app-skeleton [rows]="5" /></div></app-card>
      } @else if (filtered().length === 0) {
        <app-card>
          <div class="p-12">
            <app-empty-state
              icon="inbox"
              title="No conversations found"
              description="Replies to broadcast campaigns will appear here." />
          </div>
        </app-card>
      } @else {
        <app-card>
          <div class="divide-y divide-border">
            @for (c of filtered(); track c.id) {
              <a [routerLink]="['/crm/inbox']" [queryParams]="{ conversation: c.id }"
                 class="flex items-start gap-4 px-4 py-3.5 transition-colors hover:bg-surface-hover">
                <div class="flex h-9 w-9 flex-shrink-0 items-center justify-center rounded-full"
                     [class]="channelBg(c.channel)">
                  <app-icon [name]="$any(channelIcon(c.channel))" [size]="4.5" class="text-white" />
                </div>
                <div class="min-w-0 flex-1">
                  <div class="flex items-center justify-between gap-2">
                    <span class="truncate text-[13px] font-medium text-fg">{{ c.contactName }}</span>
                    <span class="shrink-0 text-[11px] text-fg-muted">{{ c.lastMessageAt | date:'MMM d' }}</span>
                  </div>
                  <p class="mt-0.5 truncate text-[12px] text-fg-muted">{{ c.lastMessagePreview }}</p>
                </div>
                <div class="flex shrink-0 items-center gap-2">
                  @if (c.unreadCount > 0) {
                    <span class="flex h-5 w-5 items-center justify-center rounded-full bg-primary text-[11px] font-semibold text-white">
                      {{ c.unreadCount > 9 ? '9+' : c.unreadCount }}
                    </span>
                  }
                  <app-badge [tone]="statusTone(c.status)">{{ c.status }}</app-badge>
                </div>
              </a>
            }
          </div>
        </app-card>
        <p class="text-center text-[12px] text-fg-muted">{{ filtered().length }} conversation{{ filtered().length === 1 ? '' : 's' }}</p>
      }
    </div>
  `,
})
export class MarketingInboxComponent implements OnInit {
  private readonly convSvc = inject(ConversationService);

  all = signal<ConversationDto[]>([]);
  filtered = signal<ConversationDto[]>([]);
  loading = signal(true);
  searchQuery = '';
  statusFilter = '';
  channelFilter = '';

  async ngOnInit() {
    const all = await this.convSvc.getAll();
    // Show only WhatsApp/Instagram conversations — marketing channels
    const marketing = all.filter((c) => c.channel === 'WhatsApp' || c.channel === 'Instagram');
    this.all.set(marketing);
    this.filtered.set(marketing);
    this.loading.set(false);
  }

  onSearch() {
    this.applyFilters();
  }

  applyFilters() {
    let items = this.all();
    const q = this.searchQuery.toLowerCase().trim();
    if (q) {
      items = items.filter(
        (c) => c.contactName.toLowerCase().includes(q) || c.lastMessagePreview.toLowerCase().includes(q),
      );
    }
    if (this.statusFilter) {
      items = items.filter((c) => c.status === this.statusFilter);
    }
    if (this.channelFilter) {
      items = items.filter((c) => c.channel === this.channelFilter);
    }
    this.filtered.set(items);
  }

  channelIcon(ch: string): string {
    if (ch === 'WhatsApp') return 'chat-bubble-left-right';
    if (ch === 'Instagram') return 'photo';
    return 'mail';
  }

  channelBg(ch: string): string {
    if (ch === 'WhatsApp') return 'bg-green-500';
    if (ch === 'Instagram') return 'bg-pink-500';
    return 'bg-blue-500';
  }

  statusTone(status: string): BadgeTone {
    if (status === 'Open') return 'success';
    if (status === 'Pending') return 'warning';
    return 'neutral';
  }
}
