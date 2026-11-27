import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { AudienceInsights, MarketingService } from './marketing.service';

@Component({
  selector: 'app-marketing-audience-insights',
  standalone: true,
  imports: [DatePipe, DecimalPipe,
    ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Audience Insights" subtitle="Engagement rates, churn, top responders and segment overlap analysis." />

      @if (loading()) {
        <div class="grid grid-cols-2 gap-4 sm:grid-cols-4">
          @for (_ of [1,2,3,4]; track $index) { <app-skeleton height="88px" /> }
        </div>
        <div class="grid gap-4 lg:grid-cols-2">
          <app-skeleton height="240px" />
          <app-skeleton height="240px" />
        </div>
      } @else if (!insights()) {
        <app-card>
          <div class="p-12">
            <app-empty-state icon="chart-bar" title="No audience data yet"
              description="Import contacts and run campaigns to generate audience insights." />
          </div>
        </app-card>
      } @else {
        @let d = insights()!;
        <!-- KPI row -->
        <div class="grid grid-cols-2 gap-4 sm:grid-cols-4">
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <p class="mb-1 text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Total Contacts</p>
            <p class="text-2xl font-bold text-fg">{{ d.totalContacts | number }}</p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <p class="mb-1 text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Active Contacts</p>
            <p class="text-2xl font-bold text-primary">{{ d.activeContacts | number }}</p>
            <p class="mt-0.5 text-[11px] text-fg-muted">{{ d.totalContacts > 0 ? Math.round((d.activeContacts / d.totalContacts) * 100) : 0 }}% of total</p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <p class="mb-1 text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Avg Engagement</p>
            <p class="text-2xl font-bold text-emerald-600 dark:text-emerald-400">{{ d.avgEngagementRate | number:'1.0-1' }}%</p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <p class="mb-1 text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Churn Rate</p>
            <p class="text-2xl font-bold" [class.text-red-500]="d.churnRate > 10" [class.text-fg]="d.churnRate <= 10">{{ d.churnRate | number:'1.0-1' }}%</p>
          </div>
        </div>

        <div class="grid gap-4 lg:grid-cols-2">
          <!-- Engagement trend -->
          <app-card>
            <div class="border-b border-border px-5 py-3">
              <h2 class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">Engagement Rate Trend</h2>
            </div>
            <div class="p-5">
              @if (d.engagementTrend.length === 0) {
                <p class="py-6 text-center text-[12px] text-fg-muted">No trend data available.</p>
              } @else {
                <div class="flex items-end gap-2 overflow-x-auto pb-1" style="height:120px">
                  @for (b of d.engagementTrend; track b.month) {
                    @let maxRate = maxEngagement(d.engagementTrend);
                    <div class="flex flex-col items-center gap-1 min-w-[44px]">
                      <span class="text-[9px] text-fg-muted">{{ b.rate | number:'1.0-0' }}%</span>
                      <div class="w-7 rounded-t-[3px] bg-primary transition-all"
                        [style.height.px]="maxRate > 0 ? Math.max((b.rate / maxRate) * 90, 4) : 4"></div>
                      <span class="text-[9px] text-fg-muted truncate w-full text-center">{{ b.month }}</span>
                    </div>
                  }
                </div>
              }
            </div>
          </app-card>

          <!-- Top responders -->
          <app-card>
            <div class="border-b border-border px-5 py-3">
              <h2 class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">Top Responders</h2>
            </div>
            @if (d.topResponders.length === 0) {
              <div class="p-5 text-center text-[12px] text-fg-muted">No response data yet.</div>
            } @else {
              <div class="divide-y divide-border">
                @for (r of d.topResponders; track r.contactId; let i = $index) {
                  <div class="flex items-center gap-3 px-5 py-3">
                    <span class="flex h-5 w-5 shrink-0 items-center justify-center rounded-full text-[11px] font-bold"
                      [class.bg-amber-500]="i === 0" [class.text-white]="i === 0"
                      [class.bg-surface-hover]="i > 0" [class.text-fg-muted]="i > 0">{{ i + 1 }}</span>
                    <div class="min-w-0 flex-1">
                      <p class="truncate text-[13px] font-medium text-fg">{{ r.contactName }}</p>
                      <p class="text-[11px] text-fg-muted">{{ r.phone }} · Last reply {{ r.lastResponseAt | date:'d MMM yyyy' }}</p>
                    </div>
                    <span class="shrink-0 rounded-full bg-primary/10 px-2 py-0.5 text-[12px] font-semibold text-primary">
                      {{ r.responseCount }} replies
                    </span>
                  </div>
                }
              </div>
            }
          </app-card>
        </div>

        <!-- Segment overlap -->
        @if (d.segmentOverlap.length > 0) {
          <app-card>
            <div class="border-b border-border px-5 py-3">
              <h2 class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">Segment Overlap</h2>
            </div>
            <div class="divide-y divide-border">
              @for (o of d.segmentOverlap; track o.segmentAId + o.segmentBId) {
                <div class="flex items-center gap-4 px-5 py-3.5">
                  <div class="min-w-0 flex-1 text-[13px]">
                    <span class="font-medium text-fg">{{ o.segmentAName }}</span>
                    <span class="mx-2 text-fg-muted">∩</span>
                    <span class="font-medium text-fg">{{ o.segmentBName }}</span>
                  </div>
                  <div class="flex items-center gap-3">
                    <div class="w-24 overflow-hidden rounded-full bg-surface-hover" style="height:6px">
                      <div class="h-full rounded-full bg-primary transition-all" [style.width.%]="o.overlapPercent"></div>
                    </div>
                    <span class="text-[12px] font-semibold text-fg">{{ o.overlapCount }} ({{ o.overlapPercent | number:'1.0-0' }}%)</span>
                  </div>
                </div>
              }
            </div>
          </app-card>
        }
      }
    </div>
  `,
})
export class MarketingAudienceInsightsComponent implements OnInit {
  protected readonly Math = Math;
  private readonly svc = inject(MarketingService);
  private readonly toast = inject(ToastService);

  insights = signal<AudienceInsights | null>(null);
  loading = signal(true);

  async ngOnInit() {
    this.loading.set(true);
    try { this.insights.set(await this.svc.getAudienceInsights()); }
    catch { this.toast.error('Failed to load audience insights.'); }
    finally { this.loading.set(false); }
  }

  maxEngagement(trend: { rate: number }[]): number {
    return Math.max(0, ...trend.map((t) => t.rate));
  }
}
