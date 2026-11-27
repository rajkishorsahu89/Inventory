import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { CampaignRoi, MarketingService } from './marketing.service';

@Component({
  selector: 'app-marketing-roi',
  standalone: true,
  imports: [CurrencyPipe, DecimalPipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Campaign ROI" subtitle="Set revenue goals per campaign and track actual returns to measure marketing effectiveness." />

      @if (loading()) {
        <div class="grid grid-cols-3 gap-4"><app-skeleton height="80px" /><app-skeleton height="80px" /><app-skeleton height="80px" /></div>
        <app-skeleton height="300px" />
      } @else {
        <!-- Summary KPIs -->
        <div class="grid grid-cols-1 gap-4 sm:grid-cols-3">
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <p class="mb-1 text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Total Goal</p>
            <p class="text-2xl font-bold text-fg">₹{{ summary().totalGoal | number }}</p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <p class="mb-1 text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Actual Revenue</p>
            <p class="text-2xl font-bold text-emerald-600 dark:text-emerald-400">₹{{ summary().totalActual | number }}</p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-4 shadow-[var(--shadow-xs)]">
            <p class="mb-1 text-[10px] font-semibold uppercase tracking-wide text-fg-muted">Avg ROI</p>
            <p class="text-2xl font-bold" [class.text-emerald-600]="summary().avgRoi >= 0" [class.text-red-500]="summary().avgRoi < 0">
              {{ summary().avgRoi > 0 ? '+' : '' }}{{ summary().avgRoi | number:'1.0-0' }}%
            </p>
          </div>
        </div>

        @if (rois().length === 0) {
          <app-card>
            <div class="p-12">
              <app-empty-state icon="trending-up" title="No ROI data yet"
                description="Set revenue goals on your campaigns to track marketing return on investment." />
            </div>
          </app-card>
        } @else {
          <app-card>
            <div class="overflow-x-auto">
              <table class="w-full text-[13px]">
                <thead>
                  <tr class="border-b border-border bg-surface-hover">
                    <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Campaign</th>
                    <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Channel</th>
                    <th class="px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Sent</th>
                    <th class="px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Goal (₹)</th>
                    <th class="px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Actual (₹)</th>
                    <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">ROI</th>
                    <th class="px-4 py-3"></th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-border">
                  @for (r of rois(); track r.campaignId) {
                    <tr class="transition-colors hover:bg-surface-hover">
                      <td class="px-4 py-3 font-medium text-fg">{{ r.campaignName }}</td>
                      <td class="px-4 py-3 text-fg-muted">{{ r.channel }}</td>
                      <td class="px-4 py-3 text-right text-fg-muted">{{ r.sentCount }}</td>
                      <td class="px-4 py-3 text-right text-fg-muted">{{ r.revenueGoal | number }}</td>
                      <td class="px-4 py-3 text-right font-semibold text-emerald-600 dark:text-emerald-400">{{ r.actualRevenue | number }}</td>
                      <td class="px-4 py-3">
                        <div class="flex items-center gap-2">
                          <div class="w-20 overflow-hidden rounded-full bg-surface-hover" style="height:6px">
                            <div class="h-full rounded-full transition-all"
                              [class.bg-emerald-500]="r.roiPercent >= 0" [class.bg-red-400]="r.roiPercent < 0"
                              [style.width.%]="Math.min(Math.abs(r.roiPercent), 200) / 2"></div>
                          </div>
                          <span class="text-[12px] font-semibold"
                            [class.text-emerald-600]="r.roiPercent >= 0" [class.text-red-500]="r.roiPercent < 0">
                            {{ r.roiPercent > 0 ? '+' : '' }}{{ r.roiPercent | number:'1.0-0' }}%
                          </span>
                        </div>
                      </td>
                      <td class="px-4 py-3 text-right">
                        <app-button size="sm" variant="secondary" (click)="openEdit(r)">Edit</app-button>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          </app-card>
        }
      }
    </div>

    @if (editing()) {
      <app-modal [title]="'ROI — ' + editing()!.campaignName" (close)="editing.set(null)">
        <div class="space-y-4">
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Revenue Goal (₹)</label>
            <input type="number" min="0"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="editForm.revenueGoal" />
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Actual Revenue (₹)</label>
            <input type="number" min="0"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="editForm.actualRevenue" />
          </div>
          @if (editForm.revenueGoal > 0) {
            @let roi = Math.round(((editForm.actualRevenue - editForm.revenueGoal) / editForm.revenueGoal) * 100);
            <p class="rounded-[5px] px-3 py-2 text-[13px] font-semibold"
              [class.bg-emerald-500/10]="roi >= 0" [class.text-emerald-600]="roi >= 0"
              [class.bg-red-500/10]="roi < 0" [class.text-red-600]="roi < 0">
              Projected ROI: {{ roi > 0 ? '+' : '' }}{{ roi }}%
            </p>
          }
          <div class="flex justify-end gap-2 pt-2">
            <app-button variant="secondary" (click)="editing.set(null)">Cancel</app-button>
            <app-button [loading]="saving()" (click)="save()">Save</app-button>
          </div>
        </div>
      </app-modal>
    }
  `,
})
export class MarketingRoiComponent implements OnInit {
  protected readonly Math = Math;
  private readonly svc = inject(MarketingService);
  private readonly toast = inject(ToastService);

  rois = signal<CampaignRoi[]>([]);
  loading = signal(true);
  saving = signal(false);
  editing = signal<CampaignRoi | null>(null);
  editForm = { revenueGoal: 0, actualRevenue: 0 };

  readonly summary = computed(() => {
    const list = this.rois();
    const totalGoal = list.reduce((s, r) => s + r.revenueGoal, 0);
    const totalActual = list.reduce((s, r) => s + r.actualRevenue, 0);
    const avgRoi = list.length > 0 ? Math.round(list.reduce((s, r) => s + r.roiPercent, 0) / list.length) : 0;
    return { totalGoal, totalActual, avgRoi };
  });

  async ngOnInit() {
    this.loading.set(true);
    try { this.rois.set(await this.svc.getCampaignRois()); }
    catch { this.toast.error('Failed to load ROI data.'); }
    finally { this.loading.set(false); }
  }

  openEdit(r: CampaignRoi) {
    this.editForm = { revenueGoal: r.revenueGoal, actualRevenue: r.actualRevenue };
    this.editing.set(r);
  }

  async save() {
    const r = this.editing();
    if (!r) return;
    this.saving.set(true);
    try {
      await this.svc.setCampaignRoi(r.campaignId, this.editForm.revenueGoal);
      await this.svc.updateCampaignActualRevenue(r.campaignId, this.editForm.actualRevenue);
      this.rois.set(await this.svc.getCampaignRois());
      this.editing.set(null);
      this.toast.success('ROI updated.');
    } catch { this.toast.error('Failed to save ROI.'); }
    finally { this.saving.set(false); }
  }
}
