import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { DomSanitizer, SafeUrl } from '@angular/platform-browser';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { AudienceSegment, CreateQrCodeRequest, MarketingQrCode, MarketingService } from './marketing.service';

@Component({
  selector: 'app-marketing-qr-codes',
  standalone: true,
  imports: [DatePipe, FormsModule,
    ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="QR Code Generator" subtitle="Generate WhatsApp opt-in QR codes linked to audience segments for offline marketing.">
        <app-button (click)="showCreate.set(true)">
          <app-icon name="plus" [size]="3.5" /> Generate QR Code
        </app-button>
      </app-page-header>

      @if (loading()) {
        <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (_ of [1,2,3]; track $index) { <app-skeleton height="200px" /> }
        </div>
      } @else if (codes().length === 0) {
        <app-card>
          <div class="p-12">
            <app-empty-state icon="qr-code" title="No QR codes yet"
              description="Generate QR codes for print, flyers or events to let customers opt-in to your WhatsApp broadcasts with a scan." />
          </div>
        </app-card>
      } @else {
        <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (c of codes(); track c.id) {
            <app-card>
              <div class="p-5">
                <div class="mb-3 flex items-center justify-between gap-2">
                  <div>
                    <p class="text-[13px] font-semibold text-fg">{{ c.name }}</p>
                    <p class="mt-0.5 text-[11px] text-fg-muted">{{ c.whatsappNumber }}</p>
                    @if (c.targetSegmentName) {
                      <p class="mt-0.5 text-[11px] text-primary">→ {{ c.targetSegmentName }}</p>
                    }
                  </div>
                  <span class="rounded-full bg-primary/10 px-2 py-0.5 text-[11px] font-semibold text-primary">
                    {{ c.scansCount }} scans
                  </span>
                </div>

                <!-- QR code image via API -->
                <div class="mb-3 flex justify-center">
                  <img [src]="qrUrl(c)" [alt]="c.name"
                    class="h-36 w-36 rounded-[5px] border border-border p-1" />
                </div>

                <div class="flex gap-2">
                  <app-button size="sm" variant="secondary" class="flex-1" (click)="copyLink(c)">
                    <app-icon name="link" [size]="3" /> Copy Link
                  </app-button>
                  <a [href]="qrUrl(c)" download="qr-{{ c.name }}.png"
                    class="flex flex-1 items-center justify-center gap-1 rounded-[5px] border border-border bg-surface-hover px-2 py-1 text-[12px] font-medium text-fg transition-colors hover:bg-primary/5 hover:border-primary/40">
                    <app-icon name="download" [size]="3" /> Download
                  </a>
                  <button type="button" (click)="del(c.id)" class="text-fg-muted hover:text-red-500">
                    <app-icon name="trash" [size]="4" />
                  </button>
                </div>
              </div>
            </app-card>
          }
        </div>
      }
    </div>

    @if (showCreate()) {
      <app-modal title="Generate QR Code" (close)="showCreate.set(false)">
        <div class="space-y-4">
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">QR Code Name *</label>
            <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.name" placeholder="e.g. Store Entrance Flyer" />
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">WhatsApp Number *</label>
            <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.whatsappNumber" placeholder="+91 98765 43210" />
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Pre-fill Message (optional)</label>
            <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.prefillText" placeholder="Hi! I'd like to know more about your offers." />
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Add to Segment (optional)</label>
            <select class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="form.targetSegmentId">
              <option value="">No segment</option>
              @for (s of segments(); track s.id) {
                <option [value]="s.id">{{ s.name }}</option>
              }
            </select>
          </div>

          <!-- Live preview -->
          @if (form.whatsappNumber) {
            <div class="rounded-[5px] border border-border bg-surface-hover p-4 text-center">
              <p class="mb-2 text-[11px] text-fg-muted">Preview:</p>
              <img [src]="previewQrUrl()" alt="QR preview" class="mx-auto h-32 w-32 rounded border border-border p-1" />
              <p class="mt-1.5 break-all font-mono text-[10px] text-fg-muted">{{ waLink() }}</p>
            </div>
          }

          <div class="flex justify-end gap-2 pt-2">
            <app-button variant="secondary" (click)="showCreate.set(false)">Cancel</app-button>
            <app-button [loading]="saving()" (click)="create()">Generate</app-button>
          </div>
        </div>
      </app-modal>
    }
  `,
})
export class MarketingQrCodesComponent implements OnInit {
  private readonly svc = inject(MarketingService);
  private readonly toast = inject(ToastService);
  private readonly sanitizer = inject(DomSanitizer);

  codes = signal<MarketingQrCode[]>([]);
  segments = signal<AudienceSegment[]>([]);
  loading = signal(true);
  saving = signal(false);
  showCreate = signal(false);

  form: CreateQrCodeRequest = { name: '', whatsappNumber: '', prefillText: '', targetSegmentId: null };

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [codes, segments] = await Promise.all([this.svc.getQrCodes(), this.svc.getSegments()]);
      this.codes.set(codes);
      this.segments.set(segments);
    } catch { this.toast.error('Failed to load QR codes.'); }
    finally { this.loading.set(false); }
  }

  waLink(): string {
    const phone = this.form.whatsappNumber.replace(/\D/g, '');
    const text = this.form.prefillText ? encodeURIComponent(this.form.prefillText) : '';
    return `https://wa.me/${phone}${text ? '?text=' + text : ''}`;
  }

  previewQrUrl(): string {
    return `https://api.qrserver.com/v1/create-qr-code/?size=128x128&data=${encodeURIComponent(this.waLink())}`;
  }

  qrUrl(c: MarketingQrCode): string {
    return `https://api.qrserver.com/v1/create-qr-code/?size=144x144&data=${encodeURIComponent(c.targetUrl)}`;
  }

  async copyLink(c: MarketingQrCode) {
    try { await navigator.clipboard.writeText(c.targetUrl); this.toast.success('Link copied!'); }
    catch { this.toast.error('Copy failed.'); }
  }

  async create() {
    if (!this.form.name || !this.form.whatsappNumber) { this.toast.error('Name and WhatsApp number are required.'); return; }
    this.saving.set(true);
    try {
      const code = await this.svc.createQrCode(this.form);
      this.codes.update((list) => [code, ...list]);
      this.showCreate.set(false);
      this.form = { name: '', whatsappNumber: '', prefillText: '', targetSegmentId: null };
      this.toast.success('QR code generated!');
    } catch { this.toast.error('Failed to generate QR code.'); }
    finally { this.saving.set(false); }
  }

  async del(id: string) {
    try {
      await this.svc.deleteQrCode(id);
      this.codes.update((list) => list.filter((c) => c.id !== id));
    } catch { this.toast.error('Failed to delete QR code.'); }
  }
}
