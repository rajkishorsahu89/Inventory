import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';
import { SalesService, OverdueInvoice, DunningNotice } from './sales.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-sales-dunning',
  standalone: true,
  imports: [DatePipe, PageHeaderComponent, TableToolbarComponent, ButtonComponent,
    BadgeComponent, SkeletonComponent, EmptyStateComponent, IconComponent, OrgCurrencyPipe],
  template: `
    @if (selectedInvoice(); as inv) {
      <!-- ── Detail view ── -->
      <div class="space-y-6">
        <!-- Back + header -->
        <div class="flex items-center gap-3">
          <button class="flex items-center gap-1.5 text-[13px] text-fg-muted hover:text-fg transition-colors" (click)="closeDetail()">
            <app-icon name="arrow-left" [size]="4" /> Back to Dunning
          </button>
        </div>

        <!-- Invoice summary card -->
        <div class="rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)] overflow-hidden">
          <div class="px-5 py-4 border-b border-border flex items-center justify-between gap-4">
            <div>
              <h2 class="text-[16px] font-bold text-fg">{{ inv.customerName }}</h2>
              <p class="text-[12px] text-fg-muted mt-0.5">{{ inv.invoiceNumber }} · Due {{ inv.dueDate | date:'dd MMM yyyy' }}</p>
            </div>
            <app-badge [tone]="levelTone(inv.currentDunningLevel)" class="shrink-0">
              {{ levelLabel(inv.currentDunningLevel) }}
            </app-badge>
          </div>
          <div class="grid grid-cols-2 sm:grid-cols-4 divide-x divide-border">
            <div class="px-5 py-4">
              <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-1">Outstanding</p>
              <p class="text-[18px] font-bold text-danger">{{ inv.outstanding | orgCurrency:'1.0-0' }}</p>
            </div>
            <div class="px-5 py-4">
              <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-1">Days Overdue</p>
              <p class="text-[18px] font-bold" [class]="inv.daysOverdue > 60 ? 'text-danger' : inv.daysOverdue > 30 ? 'text-warning' : 'text-fg'">
                {{ inv.daysOverdue }}
              </p>
            </div>
            <div class="px-5 py-4">
              <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-1">Notices Sent</p>
              <p class="text-[18px] font-bold text-fg">{{ detailNotices().length }}</p>
            </div>
            <div class="px-5 py-4">
              <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-1">Last Notice</p>
              <p class="text-[13px] font-semibold text-fg">
                {{ detailNotices().length ? (detailNotices()[0].sentDate | date:'dd MMM yyyy') : '—' }}
              </p>
            </div>
          </div>
        </div>

        <!-- Send next notice -->
        @if (inv.currentDunningLevel < 3) {
          <div class="rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)] px-5 py-4">
            <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-3">Send Next Reminder</p>
            <div class="flex items-center justify-between gap-4">
              <div>
                <p class="text-[14px] font-semibold text-fg">
                  {{ inv.currentDunningLevel === 0 ? '1st Notice — initial payment reminder' :
                     inv.currentDunningLevel === 1 ? '2nd Notice — follow-up reminder' :
                     'Final Notice — final demand before escalation' }}
                </p>
                <p class="text-[12px] text-fg-muted mt-0.5">
                  An email will be sent to the customer with invoice details and outstanding balance.
                </p>
              </div>
              <app-button [loading]="actingId() === inv.id" (click)="sendNotice(inv.id)">
                <app-icon name="paper-airplane" [size]="3.5" />
                {{ inv.currentDunningLevel === 0 ? 'Send 1st Notice' : inv.currentDunningLevel === 1 ? 'Send 2nd Notice' : 'Send Final Notice' }}
              </app-button>
            </div>
          </div>
        } @else {
          <div class="rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)] px-5 py-4 flex items-center gap-3">
            <app-icon name="check-circle" [size]="5" class="text-fg-muted shrink-0" />
            <div>
              <p class="text-[14px] font-semibold text-fg">Final notice sent</p>
              <p class="text-[12px] text-fg-muted">All three escalation levels have been sent. Consider escalating to collections.</p>
            </div>
          </div>
        }

        <!-- Notice history for this invoice -->
        <div>
          <p class="mb-2 text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">Notice History</p>
          @if (detailNotices().length === 0) {
            <div class="rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)] px-5 py-6 text-center text-[13px] text-fg-muted">
              No notices sent yet for this invoice.
            </div>
          } @else {
            <div class="overflow-hidden rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)] divide-y divide-border">
              <div class="hidden md:grid grid-cols-[1fr_110px_120px_120px_90px] px-4 py-2 bg-surface-hover text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">
                <span>Notice</span>
                <span class="text-right">Level</span>
                <span class="text-right">Outstanding</span>
                <span class="text-right">Sent Date</span>
                <span class="text-right">Status</span>
              </div>
              @for (n of detailNotices(); track n.id) {
                <div class="grid grid-cols-[1fr_110px_120px_120px_90px] items-center px-4 py-3 hover:bg-surface-hover transition-colors">
                  <div>
                    <p class="text-[13px] font-medium text-fg">{{ n.noticeNumber }}</p>
                    <p class="text-[11px] text-fg-muted">{{ n.invoiceNumber }}</p>
                  </div>
                  <div class="flex justify-end">
                    <app-badge [tone]="levelTone(n.level)">{{ levelLabel(n.level) }}</app-badge>
                  </div>
                  <p class="text-[13px] font-semibold text-right text-danger">{{ n.outstandingAmount | orgCurrency:'1.0-0' }}</p>
                  <p class="text-[12px] text-right text-fg-muted">{{ n.sentDate | date:'dd MMM yyyy' }}</p>
                  <div class="flex justify-end">
                    <app-badge [tone]="n.status === 'Paid' ? 'success' : n.status === 'Acknowledged' ? 'primary' : 'warning'">{{ n.status }}</app-badge>
                  </div>
                </div>
              }
            </div>
          }
        </div>
      </div>

    } @else {
      <!-- ── List view ── -->
      <div class="space-y-6">
        <app-page-header title="Dunning" subtitle="Overdue invoice reminders — send escalating notices to customers." icon="bell">
        </app-page-header>

        <app-table-toolbar [(searchValue)]="search" searchPlaceholder="Search customer or invoice…" />

        @if (loading()) {
          <app-skeleton [rows]="5" />
        } @else if (overdue().length === 0) {
          <app-empty-state icon="check-circle" title="No overdue invoices" message="All invoices are within their payment terms." />
        } @else {
          <!-- Overdue invoices -->
          <div>
            <p class="mb-2 text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">Overdue Invoices</p>
            <div class="overflow-hidden rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)] divide-y divide-border">
              <div class="hidden md:grid grid-cols-[1fr_120px_100px_120px_140px] px-4 py-2 bg-surface-hover text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">
                <span>Customer / Invoice</span>
                <span class="text-right">Outstanding</span>
                <span class="text-right">Days Overdue</span>
                <span class="text-right">Dunning Level</span>
                <span class="text-right">Action</span>
              </div>
              @for (inv of filteredOverdue(); track inv.id) {
                <div class="grid grid-cols-[1fr_120px_100px_120px_140px] items-center px-4 py-3 hover:bg-surface-hover transition-colors cursor-pointer"
                     (click)="openDetail(inv)">
                  <div>
                    <p class="text-[13px] font-semibold text-fg">{{ inv.customerName }}</p>
                    <p class="text-[11px] text-fg-muted">{{ inv.invoiceNumber }} · Due {{ inv.dueDate | date:'dd MMM yyyy' }}</p>
                  </div>
                  <p class="text-[13px] font-semibold text-right text-danger">{{ inv.outstanding | orgCurrency:'1.0-0' }}</p>
                  <p class="text-[12px] text-right" [class]="inv.daysOverdue > 60 ? 'font-bold text-danger' : inv.daysOverdue > 30 ? 'font-medium text-warning' : 'text-fg-muted'">
                    {{ inv.daysOverdue }} days
                  </p>
                  <div class="flex justify-end">
                    <app-badge [tone]="levelTone(inv.currentDunningLevel)">{{ levelLabel(inv.currentDunningLevel) }}</app-badge>
                  </div>
                  <div class="flex justify-end" (click)="$event.stopPropagation()">
                    @if (inv.currentDunningLevel < 3) {
                      <app-button size="md" [loading]="actingId() === inv.id" (click)="sendNotice(inv.id)">
                        <app-icon name="paper-airplane" [size]="3.5" />
                        {{ inv.currentDunningLevel === 0 ? 'Send 1st' : inv.currentDunningLevel === 1 ? 'Send 2nd' : 'Send Final' }}
                      </app-button>
                    } @else {
                      <span class="text-[11px] text-fg-muted">Final sent</span>
                    }
                  </div>
                </div>
              }
            </div>
          </div>

        }
      </div>
    }
  `,
})
export class SalesDunningComponent implements OnInit {
  private readonly service = inject(SalesService);
  private readonly toast = inject(ToastService);

  overdue = signal<OverdueInvoice[]>([]);
  notices = signal<DunningNotice[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  selectedInvoice = signal<OverdueInvoice | null>(null);

  filteredOverdue = computed(() => {
    const q = this.search().toLowerCase();
    return this.overdue().filter(i => !q || i.customerName.toLowerCase().includes(q) || i.invoiceNumber.toLowerCase().includes(q));
  });

  detailNotices = computed(() => {
    const inv = this.selectedInvoice();
    if (!inv) return [];
    return this.notices().filter(n => n.invoiceId === inv.id);
  });

  openDetail(inv: OverdueInvoice) { this.selectedInvoice.set(inv); }
  closeDetail() { this.selectedInvoice.set(null); }

  async ngOnInit() { await this.load(); }

  private async load() {
    this.loading.set(true);
    try {
      const [overdue, notices] = await Promise.all([this.service.getOverdueInvoices(), this.service.getDunningNotices()]);
      this.overdue.set(overdue);
      this.notices.set(notices);
      // keep selected invoice in sync after reload
      const sel = this.selectedInvoice();
      if (sel) {
        const updated = overdue.find(i => i.id === sel.id);
        this.selectedInvoice.set(updated ?? null);
      }
    } finally { this.loading.set(false); }
  }

  async sendNotice(invoiceId: string) {
    this.actingId.set(invoiceId);
    try {
      await this.service.createDunningNotice(invoiceId);
      await this.load();
      this.toast.success('Dunning notice sent.');
    } catch { this.toast.error('Could not send notice.'); } finally { this.actingId.set(null); }
  }

  levelTone(level: number): BadgeTone {
    return level === 3 ? 'danger' : level === 2 ? 'warning' : level === 1 ? 'primary' : 'neutral';
  }

  levelLabel(level: number): string {
    return level === 0 ? 'None' : level === 1 ? '1st Notice' : level === 2 ? '2nd Notice' : 'Final Notice';
  }
}
