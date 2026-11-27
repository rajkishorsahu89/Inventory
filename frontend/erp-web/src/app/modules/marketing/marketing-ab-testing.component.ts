import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { AbTest, CreateAbTestRequest, MarketingService, WaTemplate } from './marketing.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral', Running: 'primary', Completed: 'success',
};

@Component({
  selector: 'app-marketing-ab-testing',
  standalone: true,
  imports: [DatePipe, DecimalPipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="A/B Testing" subtitle="Compare two message variants on a split audience and pick the winner.">
        <app-button (click)="showCreate.set(true)">
          <app-icon name="plus" [size]="3.5" /> New A/B Test
        </app-button>
      </app-page-header>

      @if (loading()) {
        <div class="space-y-3">
          @for (_ of [1,2,3]; track $index) { <app-skeleton height="100px" /> }
        </div>
      } @else if (tests().length === 0) {
        <app-card>
          <div class="p-12">
            <app-empty-state icon="chart-bar" title="No A/B tests yet"
              description="Create your first test to compare two message variants and find out which resonates more with your audience." />
          </div>
        </app-card>
      } @else {
        <div class="space-y-4">
          @for (t of tests(); track t.id) {
            <app-card>
              <div class="p-5">
                <div class="mb-4 flex items-start justify-between gap-4">
                  <div>
                    <div class="flex items-center gap-2">
                      <h3 class="text-[14px] font-semibold text-fg">{{ t.name }}</h3>
                      <app-badge [tone]="statusTone(t.status)">{{ t.status }}</app-badge>
                    </div>
                    <p class="mt-0.5 text-[12px] text-fg-muted">
                      Split: {{ t.splitPercent }}% / {{ 100 - t.splitPercent }}% · Winner by: {{ t.winnerCriteria === 'DeliveryRate' ? 'Delivery Rate' : 'Click Rate' }}
                      · Created {{ t.createdAt | date:'d MMM yyyy' }}
                    </p>
                  </div>
                  <div class="flex gap-2 shrink-0">
                    @if (t.status === 'Draft') {
                      <app-button size="sm" (click)="start(t)">Start Test</app-button>
                    }
                    @if (t.status === 'Running') {
                      <app-button size="sm" variant="secondary" (click)="openPick(t)">Pick Winner</app-button>
                    }
                    @if (t.status !== 'Running') {
                      <app-button size="sm" variant="danger" (click)="del(t.id)">Delete</app-button>
                    }
                  </div>
                </div>

                <!-- Variant bars -->
                <div class="grid gap-3 sm:grid-cols-2">
                  @for (variant of [t.variantA, t.variantB]; track variant.id) {
                    @let rate = variant.sentCount > 0 ? Math.round((variant.deliveredCount / variant.sentCount) * 100) : 0;
                    @let isWinner = t.winnerId === variant.id;
                    <div class="rounded-[5px] border p-3"
                      [class.border-emerald-400]="isWinner"
                      [class.bg-emerald-500/5]="isWinner"
                      [class.border-border]="!isWinner"
                      [class.bg-surface-hover]="!isWinner">
                      <div class="mb-2 flex items-center justify-between">
                        <span class="text-[12px] font-semibold text-fg">{{ variant.label }}: {{ variant.templateName }}</span>
                        @if (isWinner) {
                          <span class="inline-flex items-center gap-1 text-[11px] font-bold text-emerald-600 dark:text-emerald-400">
                            <app-icon name="check-circle" [size]="3" /> Winner
                          </span>
                        }
                      </div>
                      <div class="flex items-center gap-3">
                        <div class="flex-1 overflow-hidden rounded-full bg-surface-hover" style="height:6px">
                          <div class="h-full rounded-full transition-all"
                            [class.bg-emerald-500]="isWinner" [class.bg-primary]="!isWinner"
                            [style.width.%]="rate"></div>
                        </div>
                        <span class="text-[12px] font-semibold text-fg">{{ rate }}%</span>
                      </div>
                      <p class="mt-1 text-[11px] text-fg-muted">{{ variant.sentCount }} sent · {{ variant.deliveredCount }} delivered · {{ variant.clickCount }} clicks</p>
                    </div>
                  }
                </div>
              </div>
            </app-card>
          }
        </div>
      }
    </div>

    <!-- Create modal -->
    @if (showCreate()) {
      <app-modal title="New A/B Test" (close)="showCreate.set(false)">
        <div class="space-y-4">
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Test Name</label>
            <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.name" placeholder="e.g. Subject line test — June" />
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Split % (Variant A)</label>
              <input type="number" min="10" max="90"
                class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                [(ngModel)]="form.splitPercent" />
            </div>
            <div>
              <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Pick Winner By</label>
              <select class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                [(ngModel)]="form.winnerCriteria">
                <option value="DeliveryRate">Delivery Rate</option>
                <option value="ClickRate">Click Rate</option>
              </select>
            </div>
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Variant A — Template</label>
            <select class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.variantATemplateId">
              <option value="">Select template…</option>
              @for (t of templates(); track t.id) {
                <option [value]="t.id">{{ t.name }}</option>
              }
            </select>
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Variant B — Template</label>
            <select class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.variantBTemplateId">
              <option value="">Select template…</option>
              @for (t of templates(); track t.id) {
                <option [value]="t.id">{{ t.name }}</option>
              }
            </select>
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <app-button variant="secondary" (click)="showCreate.set(false)">Cancel</app-button>
            <app-button [loading]="saving()" (click)="create()">Create Test</app-button>
          </div>
        </div>
      </app-modal>
    }

    <!-- Pick winner modal -->
    @if (picking()) {
      <app-modal title="Pick Winner" (close)="picking.set(null)">
        <div class="space-y-3">
          <p class="text-[13px] text-fg-muted">Select the winning variant to send to the remaining audience:</p>
          @for (variant of [picking()!.variantA, picking()!.variantB]; track variant.id) {
            <button type="button" (click)="pickWinner(variant.id)"
              class="w-full rounded-[5px] border border-border bg-surface-hover p-4 text-left transition-colors hover:border-primary hover:bg-primary/5">
              <p class="text-[13px] font-semibold text-fg">{{ variant.label }}: {{ variant.templateName }}</p>
              <p class="mt-0.5 text-[12px] text-fg-muted">{{ variant.sentCount }} sent · {{ variant.deliveredCount }} delivered · {{ variant.clickCount }} clicks</p>
            </button>
          }
          <div class="flex justify-end pt-2">
            <app-button variant="secondary" (click)="picking.set(null)">Cancel</app-button>
          </div>
        </div>
      </app-modal>
    }
  `,
})
export class MarketingAbTestingComponent implements OnInit {
  protected readonly Math = Math;
  private readonly svc = inject(MarketingService);
  private readonly toast = inject(ToastService);

  tests = signal<AbTest[]>([]);
  templates = signal<WaTemplate[]>([]);
  loading = signal(true);
  saving = signal(false);
  showCreate = signal(false);
  picking = signal<AbTest | null>(null);

  form: CreateAbTestRequest = {
    name: '', splitPercent: 50, winnerCriteria: 'DeliveryRate',
    variantATemplateId: '', variantATemplateName: '',
    variantBTemplateId: '', variantBTemplateName: '',
  };

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [tests, templates] = await Promise.all([this.svc.getAbTests(), this.svc.getTemplates()]);
      this.tests.set(tests);
      this.templates.set(templates);
    } catch {
      this.toast.error('Failed to load A/B tests.');
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(s: string): BadgeTone { return STATUS_TONES[s] ?? 'neutral'; }

  async create() {
    if (!this.form.name || !this.form.variantATemplateId || !this.form.variantBTemplateId) {
      this.toast.error('Fill in all required fields.');
      return;
    }
    const tA = this.templates().find((t) => t.id === this.form.variantATemplateId);
    const tB = this.templates().find((t) => t.id === this.form.variantBTemplateId);
    this.form.variantATemplateName = tA?.name ?? '';
    this.form.variantBTemplateName = tB?.name ?? '';
    this.saving.set(true);
    try {
      await this.svc.createAbTest(this.form);
      this.toast.success('A/B test created.');
      this.showCreate.set(false);
      this.tests.set(await this.svc.getAbTests());
      this.form = { name: '', splitPercent: 50, winnerCriteria: 'DeliveryRate', variantATemplateId: '', variantATemplateName: '', variantBTemplateId: '', variantBTemplateName: '' };
    } catch {
      this.toast.error('Failed to create test.');
    } finally {
      this.saving.set(false);
    }
  }

  async start(t: AbTest) {
    try {
      await this.svc.startAbTest(t.id);
      this.toast.success('Test started.');
      this.tests.set(await this.svc.getAbTests());
    } catch { this.toast.error('Failed to start test.'); }
  }

  openPick(t: AbTest) { this.picking.set(t); }

  async pickWinner(variantId: string) {
    const t = this.picking();
    if (!t) return;
    try {
      await this.svc.pickAbTestWinner(t.id, variantId);
      this.toast.success('Winner picked — sending to remaining audience.');
      this.picking.set(null);
      this.tests.set(await this.svc.getAbTests());
    } catch { this.toast.error('Failed to pick winner.'); }
  }

  async del(id: string) {
    try {
      await this.svc.deleteAbTest(id);
      this.tests.update((list) => list.filter((t) => t.id !== id));
      this.toast.success('Test deleted.');
    } catch { this.toast.error('Failed to delete test.'); }
  }
}
