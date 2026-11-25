import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { CampaignRecipient, MarketingCampaign, MarketingService } from './marketing.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral',
  Sending: 'primary',
  Completed: 'success',
  Failed: 'danger',
};

type RecipientFilter = 'All' | 'Pending' | 'Sent' | 'Failed';

@Component({
  selector: 'app-marketing-campaign-detail',
  standalone: true,
  imports: [
    DatePipe, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './marketing-campaign-detail.component.html',
})
export class MarketingCampaignDetailComponent implements OnInit {
  private readonly service = inject(MarketingService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  id = signal('');
  campaign = signal<MarketingCampaign | null>(null);
  recipients = signal<CampaignRecipient[]>([]);
  loading = signal(true);
  recipientsLoading = signal(false);
  launchingId = signal<string | null>(null);
  retryingId = signal<string | null>(null);
  recipientFilter = signal<RecipientFilter>('All');

  readonly filterOptions: RecipientFilter[] = ['All', 'Pending', 'Sent', 'Failed'];

  readonly filteredRecipients = computed(() => {
    const f = this.recipientFilter();
    if (f === 'All') return this.recipients();
    return this.recipients().filter((r) => r.status === f);
  });

  readonly stats = computed(() => {
    const c = this.campaign();
    if (!c) return null;
    const rate = c.totalCount > 0 ? Math.round((c.sentCount / c.totalCount) * 100) : 0;
    return { sent: c.sentCount, failed: c.failedCount, total: c.totalCount, rate };
  });

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.id.set(id);
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      const [campaign, recipients] = await Promise.all([
        this.service.getCampaignById(this.id()),
        this.service.getCampaignRecipients(this.id()),
      ]);
      this.campaign.set(campaign);
      this.recipients.set(recipients);
    } catch {
      this.toast.error('Could not load campaign details.');
      this.router.navigate(['/marketing/campaigns']);
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  recipientTone(status: string): BadgeTone {
    if (status === 'Sent') return 'success';
    if (status === 'Failed') return 'danger';
    return 'neutral';
  }

  async launch(): Promise<void> {
    const id = this.id();
    this.launchingId.set(id);
    try {
      await this.service.launchCampaign(id);
      this.toast.success('Campaign started — messages are being queued.');
      await this.load();
    } catch {
      this.toast.error('Could not start this campaign. Please try again.');
    } finally {
      this.launchingId.set(null);
    }
  }

  async retry(): Promise<void> {
    const id = this.id();
    this.retryingId.set(id);
    try {
      await this.service.retryCampaign(id);
      this.toast.success('Retrying failed messages…');
      await this.load();
    } catch {
      this.toast.error('Could not retry this campaign. Please try again.');
    } finally {
      this.retryingId.set(null);
    }
  }
}
