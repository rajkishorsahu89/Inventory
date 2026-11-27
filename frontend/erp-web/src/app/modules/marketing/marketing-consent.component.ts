import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { ContactConsent, MarketingService } from './marketing.service';

type ConsentStatus = 'OptedIn' | 'OptedOut' | 'Unknown';

@Component({
  selector: 'app-marketing-consent',
  standalone: true,
  imports: [DatePipe, FormsModule,
    ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Opt-in / Opt-out Center" subtitle="Manage subscriber consent per channel with a full audit trail." />

      <!-- Filter + bulk actions -->
      <div class="flex flex-wrap items-center gap-3">
        <div class="flex rounded-[5px] border border-border bg-surface p-1">
          @for (f of filters; track f.value) {
            <button type="button" (click)="activeFilter.set(f.value)"
              class="rounded px-3 py-1 text-[12px] transition-colors"
              [class.bg-primary]="activeFilter() === f.value" [class.text-white]="activeFilter() === f.value"
              [class.text-fg-muted]="activeFilter() !== f.value" [class.hover:bg-surface-hover]="activeFilter() !== f.value">
              {{ f.label }}
            </button>
          }
        </div>
        <input class="rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10 w-48"
          [(ngModel)]="search" placeholder="Search contacts…" />
        @if (selected().length > 0) {
          <span class="ml-auto text-[12px] text-fg-muted">{{ selected().length }} selected</span>
          <app-button size="sm" variant="danger" (click)="bulkOptOut()">Opt-out selected</app-button>
          <app-button size="sm" variant="secondary" (click)="clearSelection()">Clear</app-button>
        }
      </div>

      @if (loading()) {
        <app-skeleton [rows]="8" />
      } @else if (filtered().length === 0) {
        <app-card>
          <div class="p-12">
            <app-empty-state icon="users" title="No contacts found"
              description="Import contacts first, then manage their consent settings here." />
          </div>
        </app-card>
      } @else {
        <app-card>
          <div class="overflow-x-auto">
            <table class="w-full text-[13px]">
              <thead>
                <tr class="border-b border-border bg-surface-hover">
                  <th class="px-4 py-3">
                    <input type="checkbox" class="h-4 w-4 accent-primary"
                      [checked]="selected().length === filtered().length && filtered().length > 0"
                      (change)="toggleAll($event)" />
                  </th>
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Contact</th>
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Phone</th>
                  <th class="px-4 py-3 text-center text-[11px] font-semibold uppercase tracking-wide text-fg-muted">WhatsApp</th>
                  <th class="px-4 py-3 text-center text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Email</th>
                  <th class="px-4 py-3 text-center text-[11px] font-semibold uppercase tracking-wide text-fg-muted">SMS</th>
                  <th class="px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-fg-muted">Updated</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-border">
                @for (c of filtered(); track c.contactId) {
                  <tr class="transition-colors hover:bg-surface-hover" [class.bg-primary/5]="isSelected(c.contactId)">
                    <td class="px-4 py-3">
                      <input type="checkbox" class="h-4 w-4 accent-primary"
                        [checked]="isSelected(c.contactId)"
                        (change)="toggleOne(c.contactId)" />
                    </td>
                    <td class="px-4 py-3 font-medium text-fg">{{ c.contactName }}</td>
                    <td class="px-4 py-3 text-fg-muted">{{ c.phone }}</td>
                    <td class="px-4 py-3 text-center">
                      <button type="button" (click)="toggleConsent(c, 'WhatsApp')" [title]="c.whatsapp">
                        {{ consentIcon(c.whatsapp) }}
                      </button>
                    </td>
                    <td class="px-4 py-3 text-center">
                      <button type="button" (click)="toggleConsent(c, 'Email')" [title]="c.email">
                        {{ consentIcon(c.email) }}
                      </button>
                    </td>
                    <td class="px-4 py-3 text-center">
                      <button type="button" (click)="toggleConsent(c, 'SMS')" [title]="c.sms">
                        {{ consentIcon(c.sms) }}
                      </button>
                    </td>
                    <td class="px-4 py-3 text-fg-muted">{{ c.updatedAt | date:'d MMM yyyy' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </app-card>
      }
    </div>
  `,
})
export class MarketingConsentComponent implements OnInit {
  private readonly svc = inject(MarketingService);
  private readonly toast = inject(ToastService);

  consents = signal<ContactConsent[]>([]);
  loading = signal(true);
  activeFilter = signal<string>('All');
  search = '';
  selectedIds = signal<Set<string>>(new Set());

  readonly filters = [
    { label: 'All', value: 'All' },
    { label: 'Opted In', value: 'OptedIn' },
    { label: 'Opted Out', value: 'OptedOut' },
    { label: 'Unknown', value: 'Unknown' },
  ];

  readonly filtered = computed(() => {
    let list = this.consents();
    const f = this.activeFilter();
    if (f !== 'All') list = list.filter((c) => c.whatsapp === f || c.email === f || c.sms === f);
    if (this.search.trim()) {
      const q = this.search.toLowerCase();
      list = list.filter((c) => c.contactName.toLowerCase().includes(q) || c.phone.includes(q));
    }
    return list;
  });

  readonly selected = computed(() => [...this.selectedIds()]);

  async ngOnInit() {
    this.loading.set(true);
    try { this.consents.set(await this.svc.getConsents()); }
    catch { this.toast.error('Failed to load consent data.'); }
    finally { this.loading.set(false); }
  }

  consentIcon(s: ConsentStatus): string {
    return s === 'OptedIn' ? '✅' : s === 'OptedOut' ? '🚫' : '❓';
  }

  async toggleConsent(c: ContactConsent, channel: 'WhatsApp' | 'Email' | 'SMS') {
    const current = channel === 'WhatsApp' ? c.whatsapp : channel === 'Email' ? c.email : c.sms;
    const next: ConsentStatus = current === 'OptedIn' ? 'OptedOut' : 'OptedIn';
    try {
      await this.svc.updateConsent(c.contactId, channel, next);
      this.consents.update((list) => list.map((x) =>
        x.contactId === c.contactId ? {
          ...x,
          whatsapp: channel === 'WhatsApp' ? next : x.whatsapp,
          email: channel === 'Email' ? next : x.email,
          sms: channel === 'SMS' ? next : x.sms,
        } : x
      ));
    } catch { this.toast.error('Failed to update consent.'); }
  }

  isSelected(id: string): boolean { return this.selectedIds().has(id); }

  toggleOne(id: string) {
    this.selectedIds.update((s) => {
      const next = new Set(s);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  toggleAll(e: Event) {
    if ((e.target as HTMLInputElement).checked) {
      this.selectedIds.set(new Set(this.filtered().map((c) => c.contactId)));
    } else {
      this.selectedIds.set(new Set());
    }
  }

  clearSelection() { this.selectedIds.set(new Set()); }

  async bulkOptOut() {
    const ids = this.selected();
    if (ids.length === 0) return;
    try {
      await this.svc.bulkOptOut(ids, 'WhatsApp');
      this.consents.update((list) => list.map((c) =>
        ids.includes(c.contactId) ? { ...c, whatsapp: 'OptedOut' as ConsentStatus } : c
      ));
      this.clearSelection();
      this.toast.success(`${ids.length} contacts opted out of WhatsApp.`);
    } catch { this.toast.error('Bulk opt-out failed.'); }
  }
}
