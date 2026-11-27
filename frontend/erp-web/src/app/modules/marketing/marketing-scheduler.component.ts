import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { MarketingService, ScheduledCampaign } from './marketing.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral', Sending: 'primary', Completed: 'success', Failed: 'danger',
};

const RECUR_LABELS: Record<string, string> = {
  None: 'One-time', Daily: 'Daily', Weekly: 'Weekly', Monthly: 'Monthly',
};

@Component({
  selector: 'app-marketing-scheduler',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Campaign Scheduler" subtitle="Schedule one-time or recurring broadcasts in advance." />

      @if (loading()) {
        <app-skeleton [rows]="5" />
      } @else if (items().length === 0) {
        <app-card>
          <div class="p-12">
            <app-empty-state icon="calendar" title="No scheduled campaigns"
              description="Schedule a campaign from the Campaigns page by setting a future send date.">
              <app-button routerLink="/marketing/campaigns">Go to Campaigns</app-button>
            </app-empty-state>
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
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Scheduled At</th>
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Recurrence</th>
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Next Run</th>
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Status</th>
                  <th class="px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Recipients</th>
                  <th class="px-4 py-3"></th>
                </tr>
              </thead>
              <tbody class="divide-y divide-border">
                @for (c of items(); track c.id) {
                  <tr class="transition-colors hover:bg-surface-hover">
                    <td class="px-4 py-3 font-medium text-fg">{{ c.name }}</td>
                    <td class="px-4 py-3 text-fg-muted">{{ c.channel }}</td>
                    <td class="px-4 py-3 text-fg-muted">{{ c.scheduledAt | date:'d MMM yyyy, h:mm a' }}</td>
                    <td class="px-4 py-3">
                      <span class="inline-flex items-center gap-1 text-[12px]"
                        [class.text-primary]="c.recurringType !== 'None'"
                        [class.text-fg-muted]="c.recurringType === 'None'">
                        @if (c.recurringType !== 'None') { <app-icon name="refresh" [size]="3" /> }
                        {{ recurLabel(c.recurringType) }}
                      </span>
                    </td>
                    <td class="px-4 py-3 text-fg-muted">
                      {{ c.nextRunAt ? (c.nextRunAt | date:'d MMM yyyy') : '—' }}
                    </td>
                    <td class="px-4 py-3">
                      <app-badge [tone]="statusTone(c.status)">{{ c.status }}</app-badge>
                    </td>
                    <td class="px-4 py-3 text-right text-fg-muted">{{ c.totalCount }}</td>
                    <td class="px-4 py-3 text-right">
                      <app-button variant="secondary" size="sm" (click)="openEdit(c)">Edit</app-button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </app-card>
      }
    </div>

    @if (editing()) {
      <app-modal [title]="'Edit Schedule — ' + editing()!.name" (close)="editing.set(null)">
        <div class="space-y-4">
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Scheduled Date & Time</label>
            <input type="datetime-local"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.scheduledAt" />
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Recurrence</label>
            <select class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.recurringType">
              <option value="None">One-time (no repeat)</option>
              <option value="Daily">Daily</option>
              <option value="Weekly">Weekly</option>
              <option value="Monthly">Monthly</option>
            </select>
          </div>
          @if (form.recurringType !== 'None') {
            <p class="rounded-[5px] bg-primary/5 px-3 py-2 text-[12px] text-primary">
              This campaign will repeat {{ form.recurringType.toLowerCase() }} starting from the scheduled date.
            </p>
          }
          <div class="flex justify-end gap-2 pt-2">
            <app-button variant="secondary" (click)="editing.set(null)">Cancel</app-button>
            <app-button variant="danger" (click)="unschedule()">Unschedule</app-button>
            <app-button [loading]="saving()" (click)="save()">Save</app-button>
          </div>
        </div>
      </app-modal>
    }
  `,
})
export class MarketingSchedulerComponent implements OnInit {
  private readonly svc = inject(MarketingService);
  private readonly toast = inject(ToastService);

  items = signal<ScheduledCampaign[]>([]);
  loading = signal(true);
  editing = signal<ScheduledCampaign | null>(null);
  saving = signal(false);
  form = { scheduledAt: '', recurringType: 'None' };

  async ngOnInit() {
    await this.load();
  }

  async load() {
    this.loading.set(true);
    try {
      this.items.set(await this.svc.getScheduledCampaigns());
    } catch {
      this.toast.error('Failed to load scheduled campaigns.');
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(s: string): BadgeTone { return (STATUS_TONES[s] ?? 'neutral') as BadgeTone; }
  recurLabel(r: string): string { return RECUR_LABELS[r] ?? r; }

  openEdit(c: ScheduledCampaign) {
    const local = new Date(c.scheduledAt);
    const pad = (n: number) => String(n).padStart(2, '0');
    this.form = {
      scheduledAt: `${local.getFullYear()}-${pad(local.getMonth() + 1)}-${pad(local.getDate())}T${pad(local.getHours())}:${pad(local.getMinutes())}`,
      recurringType: c.recurringType,
    };
    this.editing.set(c);
  }

  async save() {
    const c = this.editing();
    if (!c || !this.form.scheduledAt) return;
    this.saving.set(true);
    try {
      await this.svc.updateCampaignSchedule(c.id, new Date(this.form.scheduledAt).toISOString(), this.form.recurringType);
      this.toast.success('Schedule updated.');
      this.editing.set(null);
      await this.load();
    } catch {
      this.toast.error('Failed to update schedule.');
    } finally {
      this.saving.set(false);
    }
  }

  async unschedule() {
    const c = this.editing();
    if (!c) return;
    this.saving.set(true);
    try {
      await this.svc.updateCampaignSchedule(c.id, null, 'None');
      this.toast.success('Campaign unscheduled.');
      this.editing.set(null);
      await this.load();
    } catch {
      this.toast.error('Failed to unschedule.');
    } finally {
      this.saving.set(false);
    }
  }
}
