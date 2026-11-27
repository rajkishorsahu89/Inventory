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
import { AudienceSegment, CatalogProduct, MarketingService } from './marketing.service';

@Component({
  selector: 'app-marketing-catalog',
  standalone: true,
  imports: [CurrencyPipe, DecimalPipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="WhatsApp Catalog" subtitle="Send product catalog cards directly to your audience via WhatsApp Business.">
        @if (selectedIds().size > 0) {
          <app-button (click)="showSend.set(true)">
            <app-icon name="paper-airplane" [size]="3.5" />
            Send {{ selectedIds().size }} Product{{ selectedIds().size !== 1 ? 's' : '' }}
          </app-button>
        }
      </app-page-header>

      <!-- Search -->
      <div class="flex gap-3">
        <input class="w-64 rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
          [(ngModel)]="search" placeholder="Search products…" />
        @if (selectedIds().size > 0) {
          <span class="ml-auto flex items-center text-[12px] text-primary font-medium">
            {{ selectedIds().size }} selected
          </span>
          <app-button size="sm" variant="secondary" (click)="clearSelection()">Clear</app-button>
        }
      </div>

      @if (loading()) {
        <div class="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
          @for (_ of [1,2,3,4,5,6]; track $index) { <app-skeleton height="160px" /> }
        </div>
      } @else if (filtered().length === 0) {
        <app-card>
          <div class="p-12">
            <app-empty-state icon="package" title="No products found"
              description="Products are synced from your Inventory module. Ensure products are added there first." />
          </div>
        </app-card>
      } @else {
        <div class="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
          @for (p of filtered(); track p.id) {
            @let sel = selectedIds().has(p.id);
            <button type="button" (click)="toggle(p.id)"
              class="relative flex flex-col overflow-hidden rounded-[6px] border text-left transition-colors"
              [class.border-primary]="sel" [class.bg-primary/5]="sel"
              [class.border-border]="!sel" [class.bg-surface]="!sel"
              [class.shadow-[var(--shadow-xs)]]="!sel">
              @if (sel) {
                <span class="absolute right-2 top-2 flex h-5 w-5 items-center justify-center rounded-full bg-primary text-white text-[11px] font-bold">✓</span>
              }
              <div class="flex h-28 w-full items-center justify-center bg-surface-hover">
                @if (p.imageUrl) {
                  <img [src]="p.imageUrl" [alt]="p.name" class="h-full w-full object-cover" />
                } @else {
                  <app-icon name="photo" [size]="8" class="text-fg-muted" />
                }
              </div>
              <div class="p-3">
                <p class="text-[13px] font-semibold text-fg truncate">{{ p.name }}</p>
                @if (p.sku) { <p class="text-[10px] text-fg-muted">SKU: {{ p.sku }}</p> }
                <p class="mt-1 text-[13px] font-bold text-primary">₹{{ p.price | number }}</p>
                @if (!p.inStock) {
                  <span class="mt-1 inline-block rounded bg-red-500/10 px-1.5 py-0.5 text-[10px] font-semibold text-red-500">Out of stock</span>
                }
              </div>
            </button>
          }
        </div>
      }
    </div>

    <!-- Send modal -->
    @if (showSend()) {
      <app-modal title="Send Catalog" (close)="showSend.set(false)">
        <div class="space-y-4">
          <p class="text-[13px] text-fg-muted">Sending <strong class="text-fg">{{ selectedIds().size }} product(s)</strong> as a WhatsApp catalog message.</p>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Audience Segment *</label>
            <select class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="sendForm.segmentId">
              <option value="">Select segment…</option>
              @for (s of segments(); track s.id) {
                <option [value]="s.id">{{ s.name }} ({{ s.memberCount }})</option>
              }
            </select>
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Header Text</label>
            <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="sendForm.headerText" placeholder="Check out our latest products!" />
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Body Text</label>
            <textarea rows="3"
              class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="sendForm.bodyText" placeholder="Browse our catalog and place your order directly on WhatsApp."></textarea>
          </div>
          <div>
            <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Footer Text</label>
            <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
              [(ngModel)]="sendForm.footerText" placeholder="Reply to order" />
          </div>
          <div class="flex justify-end gap-2 pt-2">
            <app-button variant="secondary" (click)="showSend.set(false)">Cancel</app-button>
            <app-button [loading]="sending()" (click)="send()">Send Catalog</app-button>
          </div>
        </div>
      </app-modal>
    }
  `,
})
export class MarketingCatalogComponent implements OnInit {
  protected readonly Set = Set;
  private readonly svc = inject(MarketingService);
  private readonly toast = inject(ToastService);

  products = signal<CatalogProduct[]>([]);
  segments = signal<AudienceSegment[]>([]);
  loading = signal(true);
  sending = signal(false);
  showSend = signal(false);
  selectedIds = signal<Set<string>>(new Set());
  search = '';

  sendForm = { segmentId: '', headerText: '', bodyText: '', footerText: '' };

  readonly filtered = computed(() => {
    const q = this.search.toLowerCase();
    return q ? this.products().filter((p) => p.name.toLowerCase().includes(q) || (p.sku ?? '').toLowerCase().includes(q)) : this.products();
  });

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [products, segments] = await Promise.all([this.svc.getCatalogProducts(), this.svc.getSegments()]);
      this.products.set(products);
      this.segments.set(segments);
    } catch { this.toast.error('Failed to load catalog.'); }
    finally { this.loading.set(false); }
  }

  clearSelection() { this.selectedIds.set(new Set()); }

  toggle(id: string) {
    this.selectedIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  async send() {
    if (!this.sendForm.segmentId) { this.toast.error('Select a segment.'); return; }
    this.sending.set(true);
    try {
      await this.svc.sendCatalog({
        productIds: [...this.selectedIds()],
        segmentId: this.sendForm.segmentId,
        headerText: this.sendForm.headerText || undefined,
        bodyText: this.sendForm.bodyText || undefined,
        footerText: this.sendForm.footerText || undefined,
      });
      this.toast.success('Catalog sent!');
      this.showSend.set(false);
      this.selectedIds.set(new Set());
      this.sendForm = { segmentId: '', headerText: '', bodyText: '', footerText: '' };
    } catch { this.toast.error('Failed to send catalog.'); }
    finally { this.sending.set(false); }
  }
}
