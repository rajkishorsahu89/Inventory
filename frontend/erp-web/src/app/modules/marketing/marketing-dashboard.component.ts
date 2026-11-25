import { DatePipe, DecimalPipe, NgClass } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { MarketingCampaign, MarketingService } from './marketing.service';
import { MarketingCreateCampaignModalComponent } from './marketing-create-campaign-modal.component';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral',
  Sending: 'primary',
  Completed: 'success',
  Failed: 'danger',
};

@Component({
  selector: 'app-marketing-dashboard',
  standalone: true,
  imports: [
    DatePipe, DecimalPipe, NgClass, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, MarketingCreateCampaignModalComponent,
    EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './marketing-dashboard.component.html',
})
export class MarketingDashboardComponent implements OnInit {
  private readonly service = inject(MarketingService);
  private readonly toast = inject(ToastService);

  readonly Math = Math;

  campaigns = signal<MarketingCampaign[]>([]);
  loading = signal(true);
  showCreate = signal(false);

  readonly stats = computed(() => {
    const list = this.campaigns();
    const totalSent = list.reduce((s, c) => s + c.sentCount, 0);
    const totalMsgs = list.reduce((s, c) => s + c.totalCount, 0);
    return {
      total: list.length,
      completed: list.filter((c) => c.status === 'Completed').length,
      sending: list.filter((c) => c.status === 'Sending').length,
      totalSent,
      deliveryRate: totalMsgs > 0 ? Math.round((totalSent / totalMsgs) * 100) : 0,
    };
  });

  readonly recentCampaigns = computed(() =>
    [...this.campaigns()]
      .sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime())
      .slice(0, 8),
  );

  readonly failedCampaigns = computed(() =>
    this.campaigns().filter((c) => c.status === 'Failed' || c.failedCount > 0).slice(0, 5)
  );

  readonly topPerformers = computed(() =>
    this.campaigns()
      .filter((c) => c.totalCount > 0)
      .map((c) => ({ ...c, rate: Math.round((c.sentCount / c.totalCount) * 100) }))
      .sort((a, b) => b.rate - a.rate)
      .slice(0, 5)
  );

  readonly channelBreakdown = computed(() => {
    const map = new Map<string, { channel: string; count: number; sent: number; total: number }>();
    for (const c of this.campaigns()) {
      const ch = c.channel || 'Unknown';
      const existing = map.get(ch) ?? { channel: ch, count: 0, sent: 0, total: 0 };
      existing.count++;
      existing.sent += c.sentCount;
      existing.total += c.totalCount;
      map.set(ch, existing);
    }
    return [...map.values()].sort((a, b) => b.count - a.count);
  });

  readonly totalRecipients = computed(() =>
    this.campaigns().reduce((s, c) => s + c.totalCount, 0)
  );

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.campaigns.set(await this.service.getCampaigns());
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  sentRate(c: MarketingCampaign): number {
    return c.totalCount > 0 ? Math.round((c.sentCount / c.totalCount) * 100) : 0;
  }

  async onCreated(): Promise<void> {
    this.showCreate.set(false);
    await this.load();
  }
}
