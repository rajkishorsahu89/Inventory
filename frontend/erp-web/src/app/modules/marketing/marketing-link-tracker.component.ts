import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { CreateTrackedLinkRequest, MarketingService, TrackedLink } from './marketing.service';

@Component({
  selector: 'app-marketing-link-tracker',
  standalone: true,
  imports: [DatePipe, FormsModule,
    ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Link Tracker" subtitle="Shorten URLs with UTM parameters and track click-through rates per campaign.">
        <app-button (click)="showCreate.set(true)">
          <app-icon name="link" [size]="3.5" /> Create Link
        </app-button>
      </app-page-header>

      @if (loading()) {
        <app-skeleton [rows]="5" />
      } @else if (links().length === 0) {
        <app-card>
          <div class="p-12">
            <app-empty-state icon="link" title="No tracked links yet"
              description="Create a tracked link to shorten any URL and monitor clicks with UTM attribution." />
          </div>
        </app-card>
      } @else {
        <app-card>
          <div class="overflow-x-auto">
            <table class="w-full text-[13px]">
              <thead>
                <tr class="border-b border-border bg-surface-hover">
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Short URL</th>
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Original URL</th>
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">UTM Campaign</th>
                  <th class="px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Clicks</th>
                  <th class="px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Unique</th>
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Last Click</th>
                  <th class="px-4 py-3"></th>
                </tr>
              </thead>
              <tbody class="divide-y divide-border">
                @for (l of links(); track l.id) {
                  <tr class="transition-colors hover:bg-surface-hover">
                    <td class="px-4 py-3">
                      <div class="flex items-center gap-2">
                        <span class="font-mono text-[12px] font-medium text-primary">{{ l.shortUrl }}</span>
                        <button type="button" (click)="copy(l.shortUrl)" title="Copy">
                          <app-icon name="copy" [size]="3.5" class="text-fg-muted hover:text-fg" />
                        </button>
                      </div>
                    </td>
                    <td class="max-w-[200px] px-4 py-3">
                      <span class="block truncate text-[12px] text-fg-muted" [title]="l.originalUrl">{{ l.originalUrl }}</span>
                    </td>
                    <td class="px-4 py-3 text-fg-muted">{{ l.utmCampaign || '—' }}</td>
                    <td class="px-4 py-3 text-right font-semibold text-fg">{{ l.clickCount }}</td>
                    <td class="px-4 py-3 text-right text-fg-muted">{{ l.uniqueClicks }}</td>
                    <td class="px-4 py-3 text-fg-muted">{{ l.lastClickAt ? (l.lastClickAt | date:'d MMM yyyy') : '—' }}</td>
                    <td class="px-4 py-3 text-right">
                      <button type="button" (click)="del(l.id)" class="text-fg-muted hover:text-red-500">
                        <app-icon name="trash" [size]="4" />
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </app-card>
      }
    </div>

    @if (showCreate()) {
      <app-modal title="Create Tracked Link" (close)="showCreate.set(false)">
        <div class="space-y-4">
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Original URL *</label>
            <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.originalUrl" placeholder="https://yoursite.com/product" />
          </div>
          <div class="rounded-[5px] border border-border bg-surface-hover p-4">
            <p class="mb-3 text-[11px] font-bold uppercase tracking-[.7px] text-fg-muted">UTM Parameters (optional)</p>
            <div class="space-y-3">
              @for (field of utmFields; track field.key) {
                <div>
                  <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">{{ field.label }}</label>
                  <input class="w-full rounded-[5px] border border-border bg-surface px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                    [placeholder]="field.placeholder"
                    [(ngModel)]="form[field.key]" />
                </div>
              }
            </div>
          </div>
          @if (previewUrl()) {
            <div class="rounded-[5px] border border-border bg-surface-hover px-3 py-2 text-[11px]">
              <p class="mb-1 text-fg-muted">Preview URL:</p>
              <p class="break-all font-mono text-fg">{{ previewUrl() }}</p>
            </div>
          }
          <div class="flex justify-end gap-2 pt-2">
            <app-button variant="secondary" (click)="showCreate.set(false)">Cancel</app-button>
            <app-button [loading]="saving()" (click)="create()">Create & Copy</app-button>
          </div>
        </div>
      </app-modal>
    }
  `,
})
export class MarketingLinkTrackerComponent implements OnInit {
  private readonly svc = inject(MarketingService);
  private readonly toast = inject(ToastService);

  links = signal<TrackedLink[]>([]);
  loading = signal(true);
  saving = signal(false);
  showCreate = signal(false);

  form: CreateTrackedLinkRequest & Record<string, any> = {
    originalUrl: '', utmSource: '', utmMedium: '', utmCampaign: '', utmTerm: '', utmContent: '',
  };

  readonly utmFields = [
    { key: 'utmSource', label: 'Source', placeholder: 'whatsapp, email, facebook' },
    { key: 'utmMedium', label: 'Medium', placeholder: 'broadcast, story, ad' },
    { key: 'utmCampaign', label: 'Campaign', placeholder: 'summer-sale-2025' },
    { key: 'utmTerm', label: 'Term', placeholder: 'keyword (optional)' },
    { key: 'utmContent', label: 'Content', placeholder: 'variant-a (optional)' },
  ];

  previewUrl(): string {
    if (!this.form['originalUrl']) return '';
    try {
      const u = new URL(this.form['originalUrl']);
      if (this.form['utmSource']) u.searchParams.set('utm_source', this.form['utmSource']);
      if (this.form['utmMedium']) u.searchParams.set('utm_medium', this.form['utmMedium']);
      if (this.form['utmCampaign']) u.searchParams.set('utm_campaign', this.form['utmCampaign']);
      if (this.form['utmTerm']) u.searchParams.set('utm_term', this.form['utmTerm']);
      if (this.form['utmContent']) u.searchParams.set('utm_content', this.form['utmContent']);
      return u.toString();
    } catch { return ''; }
  }

  async ngOnInit() {
    this.loading.set(true);
    try { this.links.set(await this.svc.getTrackedLinks()); }
    catch { this.toast.error('Failed to load tracked links.'); }
    finally { this.loading.set(false); }
  }

  async create() {
    if (!this.form['originalUrl']) { this.toast.error('Original URL is required.'); return; }
    this.saving.set(true);
    try {
      const link = await this.svc.createTrackedLink(this.form as CreateTrackedLinkRequest);
      this.links.update((l) => [link, ...l]);
      await this.copy(link.shortUrl);
      this.showCreate.set(false);
      this.form = { originalUrl: '', utmSource: '', utmMedium: '', utmCampaign: '', utmTerm: '', utmContent: '' };
      this.toast.success('Link created and copied to clipboard!');
    } catch { this.toast.error('Failed to create link.'); }
    finally { this.saving.set(false); }
  }

  async copy(url: string) {
    try { await navigator.clipboard.writeText(url); this.toast.success('Copied!'); }
    catch { this.toast.error('Copy failed — select the URL manually.'); }
  }

  async del(id: string) {
    try {
      await this.svc.deleteTrackedLink(id);
      this.links.update((l) => l.filter((x) => x.id !== id));
    } catch { this.toast.error('Failed to delete link.'); }
  }
}
