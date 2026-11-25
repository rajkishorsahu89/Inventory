import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { MarketingCampaign, MarketingService } from './marketing.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral', Sending: 'primary', Completed: 'success', Failed: 'danger',
};

interface MonthBucket { month: string; sent: number; failed: number; total: number }

@Component({
  selector: 'app-marketing-analytics',
  standalone: true,
  imports: [DatePipe, BadgeComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Marketing Analytics" subtitle="Delivery performance across all campaigns." />

      @if (loading()) {
        <div class="grid grid-cols-2 gap-4 sm:grid-cols-4">
          @for (_ of [1,2,3,4]; track $index) { <app-skeleton height="88px" /> }
        </div>
        <app-skeleton height="240px" />
        <app-skeleton height="300px" />
      } @else {
        <!-- KPI row -->
        <div class="grid grid-cols-2 gap-4 sm:grid-cols-4">
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <div class="flex items-center gap-2 mb-1">
              <app-icon name="megaphone" [size]="3.5" class="text-primary" />
              <p class="text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Campaigns</p>
            </div>
            <p class="text-2xl font-bold text-fg">{{ kpi().total }}</p>
            <p class="mt-0.5 text-[11px] text-fg-muted">{{ kpi().completed }} completed</p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <div class="flex items-center gap-2 mb-1">
              <app-icon name="users" [size]="3.5" class="text-emerald-500" />
              <p class="text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Total recipients</p>
            </div>
            <p class="text-2xl font-bold text-fg">{{ kpi().totalRecipients }}</p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <div class="flex items-center gap-2 mb-1">
              <app-icon name="paper-airplane" [size]="3.5" class="text-sky-500" />
              <p class="text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Messages sent</p>
            </div>
            <p class="text-2xl font-bold text-emerald-600 dark:text-emerald-400">{{ kpi().sent }}</p>
            <p class="mt-0.5 text-[11px] text-red-500">{{ kpi().failed }} failed</p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <div class="flex items-center gap-2 mb-1">
              <app-icon name="chart-bar" [size]="3.5" class="text-violet-500" />
              <p class="text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Delivery rate</p>
            </div>
            <p class="text-2xl font-bold text-fg">{{ kpi().rate }}%</p>
            <div class="mt-1.5 h-1.5 overflow-hidden rounded-full bg-surface-hover">
              <div class="h-full rounded-full bg-emerald-500 transition-all" [style.width.%]="kpi().rate"></div>
            </div>
          </div>
        </div>

        @if (campaigns().length === 0) {
          <div class="flex flex-col items-center justify-center rounded-[5px] border border-border bg-surface py-20 text-center">
            <app-icon name="chart-bar" [size]="10" class="mb-3 text-fg-muted" />
            <p class="text-[14px] font-medium text-fg">No campaign data yet</p>
            <p class="mt-1 text-[12px] text-fg-muted">Create and send your first campaign to see analytics here.</p>
          </div>
        } @else {

          <!-- Monthly trend + Status distribution row -->
          <div class="grid gap-4 lg:grid-cols-3">
            <app-card class="lg:col-span-2">
              <div class="border-b border-border px-5 py-3">
                <h2 class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">Monthly message volume</h2>
              </div>
              <div class="px-5 py-4">
                @if (monthlyBuckets().length === 0) {
                  <p class="py-6 text-center text-[12px] text-fg-muted">No dated campaign data.</p>
                } @else {
                  <div class="flex items-end gap-3 overflow-x-auto pb-1" style="height:148px">
                    @for (b of monthlyBuckets(); track b.month) {
                      @let maxVal = monthlyMax(); @let pct = maxVal > 0 ? (b.total / maxVal) : 0;
                      <div class="flex flex-col items-center gap-1 min-w-[44px]">
                        <span class="text-[9px] text-fg-muted">{{ b.total }}</span>
                        <div class="w-7 rounded-t-[3px] overflow-hidden bg-surface-hover" [style.height.px]="Math.max(pct * 110, 4)">
                          @if (b.total > 0) {
                            <div class="w-full bg-emerald-500" [style.height.%]="(b.sent / b.total) * 100"></div>
                          }
                        </div>
                        <span class="text-[9px] text-fg-muted truncate w-full text-center">{{ b.month }}</span>
                      </div>
                    }
                  </div>
                  <div class="mt-2 flex gap-4 text-[11px] text-fg-muted">
                    <span class="flex items-center gap-1.5"><span class="inline-block h-2 w-2 rounded-sm bg-emerald-500"></span>Sent</span>
                    <span class="flex items-center gap-1.5"><span class="inline-block h-2 w-2 rounded-sm bg-surface-hover border border-border"></span>Remaining</span>
                  </div>
                }
              </div>
            </app-card>

            <!-- Status distribution -->
            <app-card>
              <div class="border-b border-border px-5 py-3">
                <h2 class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">Status Distribution</h2>
              </div>
              <div class="p-5">
                @if (statusDistribution().length === 0) {
                  <p class="py-6 text-center text-[12px] text-fg-muted">No campaigns.</p>
                } @else {
                  <!-- Stacked proportional bar -->
                  <div class="flex h-4 w-full overflow-hidden rounded-full">
                    @for (s of statusDistribution(); track s.label) {
                      <div [class]="s.color" [style.width.%]="(s.count / kpi().total) * 100"></div>
                    }
                  </div>
                  <div class="mt-4 space-y-2.5">
                    @for (s of statusDistribution(); track s.label) {
                      <div class="flex items-center justify-between text-[12px]">
                        <span class="flex items-center gap-2">
                          <span class="inline-block h-2.5 w-2.5 flex-none rounded-sm" [class]="s.color"></span>
                          <span class="text-fg">{{ s.label }}</span>
                        </span>
                        <span class="font-semibold text-fg">{{ s.count }}<span class="ml-1 font-normal text-fg-muted">({{ Math.round((s.count / kpi().total) * 100) }}%)</span></span>
                      </div>
                    }
                  </div>
                }
              </div>
            </app-card>
          </div>

          <!-- Channel breakdown -->
          @if (channelStats().length > 1) {
            <app-card>
              <div class="border-b border-border px-5 py-3">
                <h2 class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">Channel Performance</h2>
              </div>
              <div class="divide-y divide-border">
                @for (ch of channelStats(); track ch.channel) {
                  @let chRate = ch.total > 0 ? Math.round((ch.sent / ch.total) * 100) : 0;
                  <div class="flex items-center gap-4 px-5 py-3.5">
                    <div class="min-w-[90px] text-[13px] font-semibold text-fg">{{ ch.channel }}</div>
                    <div class="flex flex-1 items-center gap-3">
                      <div class="flex-1 overflow-hidden rounded-full bg-surface-hover" style="height:6px">
                        <div class="h-full rounded-full bg-emerald-500 transition-all" [style.width.%]="chRate"></div>
                      </div>
                      <span class="w-10 text-right text-[12px] font-semibold text-fg">{{ chRate }}%</span>
                    </div>
                    <div class="flex gap-5 text-[12px] text-fg-muted">
                      <span>{{ ch.campaigns }} camp.</span>
                      <span class="text-emerald-600 dark:text-emerald-400">{{ ch.sent }} sent</span>
                      @if (ch.failed > 0) { <span class="text-red-500">{{ ch.failed }} failed</span> }
                    </div>
                  </div>
                }
              </div>
            </app-card>
          }

          <!-- All campaigns table -->
          <app-card>
            <div class="border-b border-border px-5 py-3">
              <h2 class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">All campaigns</h2>
            </div>
            <div class="overflow-x-auto">
              <table class="w-full text-[13px]">
                <thead>
                  <tr class="border-b border-border bg-surface-hover">
                    <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Campaign</th>
                    <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Status</th>
                    <th class="px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Total</th>
                    <th class="px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Sent</th>
                    <th class="px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Failed</th>
                    <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Rate</th>
                    <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Date</th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-border">
                  @for (c of sortedCampaigns(); track c.id) {
                    @let rate = c.totalCount > 0 ? Math.round((c.sentCount / c.totalCount) * 100) : 0;
                    <tr class="hover:bg-surface-hover transition-colors">
                      <td class="px-4 py-3 font-medium text-fg">{{ c.name }}</td>
                      <td class="px-4 py-3">
                        <app-badge [tone]="statusTone(c.status)">{{ c.status }}</app-badge>
                      </td>
                      <td class="px-4 py-3 text-right text-fg-muted">{{ c.totalCount }}</td>
                      <td class="px-4 py-3 text-right text-emerald-600 dark:text-emerald-400 font-medium">{{ c.sentCount }}</td>
                      <td class="px-4 py-3 text-right" [class.text-red-500]="c.failedCount > 0" [class.text-fg-muted]="c.failedCount === 0">{{ c.failedCount }}</td>
                      <td class="px-4 py-3">
                        @if (c.totalCount > 0) {
                          <div class="flex items-center gap-2">
                            <div class="w-20 h-1.5 overflow-hidden rounded-full bg-surface-hover">
                              <div class="h-full rounded-full bg-emerald-500" [style.width.%]="rate"></div>
                            </div>
                            <span class="text-[11px] text-fg-muted">{{ rate }}%</span>
                          </div>
                        } @else {
                          <span class="text-fg-muted">—</span>
                        }
                      </td>
                      <td class="px-4 py-3 text-fg-muted text-[12px]">{{ c.createdAt | date:'d MMM yyyy' }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          </app-card>
        }
      }
    </div>
  `,
})
export class MarketingAnalyticsComponent implements OnInit {
  protected readonly Math = Math;
  private readonly service = inject(MarketingService);
  private readonly toast = inject(ToastService);

  campaigns = signal<MarketingCampaign[]>([]);
  loading = signal(true);

  readonly kpi = computed(() => {
    const list = this.campaigns();
    const sent = list.reduce((s, c) => s + c.sentCount, 0);
    const failed = list.reduce((s, c) => s + c.failedCount, 0);
    const total = list.reduce((s, c) => s + c.totalCount, 0);
    return {
      total: list.length,
      completed: list.filter((c) => c.status === 'Completed').length,
      totalRecipients: total,
      sent,
      failed,
      rate: total > 0 ? Math.round((sent / total) * 100) : 0,
    };
  });

  readonly sortedCampaigns = computed(() =>
    [...this.campaigns()].sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime())
  );

  readonly monthlyBuckets = computed((): MonthBucket[] => {
    const buckets = new Map<string, MonthBucket>();
    for (const c of this.campaigns()) {
      const d = new Date(c.createdAt);
      const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
      const label = d.toLocaleString('default', { month: 'short', year: '2-digit' });
      const existing = buckets.get(key) ?? { month: label, sent: 0, failed: 0, total: 0 };
      existing.sent += c.sentCount;
      existing.failed += c.failedCount;
      existing.total += c.totalCount;
      buckets.set(key, existing);
    }
    return Array.from(buckets.entries())
      .sort(([a], [b]) => a.localeCompare(b))
      .map(([, v]) => v);
  });

  readonly monthlyMax = computed(() =>
    Math.max(0, ...this.monthlyBuckets().map((b) => b.total))
  );

  readonly channelStats = computed(() => {
    const map = new Map<string, { channel: string; campaigns: number; sent: number; failed: number; total: number }>();
    for (const c of this.campaigns()) {
      const ch = c.channel || 'Unknown';
      const e = map.get(ch) ?? { channel: ch, campaigns: 0, sent: 0, failed: 0, total: 0 };
      e.campaigns++;
      e.sent += c.sentCount;
      e.failed += c.failedCount;
      e.total += c.totalCount;
      map.set(ch, e);
    }
    return [...map.values()].sort((a, b) => b.total - a.total);
  });

  readonly statusDistribution = computed(() => {
    const list = this.campaigns();
    const groups = [
      { label: 'Completed', count: list.filter((c) => c.status === 'Completed').length, color: 'bg-emerald-500' },
      { label: 'Sending',   count: list.filter((c) => c.status === 'Sending').length,   color: 'bg-primary' },
      { label: 'Draft',     count: list.filter((c) => c.status === 'Draft').length,      color: 'bg-fg-muted/40' },
      { label: 'Failed',    count: list.filter((c) => c.status === 'Failed').length,     color: 'bg-red-400' },
    ].filter((g) => g.count > 0);
    return groups;
  });

  async ngOnInit(): Promise<void> {
    try {
      this.campaigns.set(await this.service.getCampaigns());
    } catch {
      this.toast.error('Failed to load analytics data.');
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
