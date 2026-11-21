import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SalesService, ArAging } from './sales.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

type FilterKey = 'today' | '7d' | '30d' | 'custom';

@Component({
  selector: 'app-sales-ar-aging',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, SkeletonComponent, EmptyStateComponent, ButtonComponent, IconComponent, OrgCurrencyPipe],
  template: `
    <div class="space-y-6">
      <app-page-header
        title="AR Aging Report"
        subtitle="Unpaid invoices grouped by days overdue."
        icon="bar-chart">
        <app-button variant="ghost" size="sm" (click)="load()" [disabled]="loading()">
          <app-icon name="refresh" [size]="3.5" /> Refresh
        </app-button>
      </app-page-header>

      <!-- Search + date filter bar -->
      <div class="flex items-center rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)] overflow-hidden">
        <!-- Search -->
        <div class="flex flex-1 items-center gap-2 px-3 py-2 min-w-0">
          <app-icon name="search" [size]="3.5" class="shrink-0 text-fg-muted" />
          <input
            type="text"
            [(ngModel)]="searchValue"
            placeholder="Search customers…"
            class="flex-1 bg-transparent text-[13px] text-fg placeholder:text-fg-muted focus:outline-none min-w-0" />
        </div>
        <!-- Divider -->
        <div class="h-5 w-px bg-border shrink-0"></div>
        <!-- Date filter pills -->
        <div class="flex items-center gap-0.5 px-2 py-1.5 shrink-0">
          @for (f of filters; track f.key) {
            <button
              (click)="setFilter(f.key)"
              class="rounded px-3 py-1.5 text-[12px] font-medium transition-colors whitespace-nowrap"
              [class]="activeFilter() === f.key ? 'bg-primary text-white' : 'text-fg-muted hover:text-fg'">
              {{ f.label }}
            </button>
          }
          @if (activeFilter() === 'custom') {
            <div class="ml-2 flex items-center gap-1.5">
              <input
                type="date"
                [(ngModel)]="customFromDate"
                (change)="onCustomDateChange()"
                class="h-7 rounded-[4px] border border-border bg-surface px-2 text-[12px] text-fg focus:outline-none focus:ring-1 focus:ring-primary" />
              <span class="text-[11px] text-fg-muted">to</span>
              <input
                type="date"
                [(ngModel)]="customToDate"
                (change)="onCustomDateChange()"
                class="h-7 rounded-[4px] border border-border bg-surface px-2 text-[12px] text-fg focus:outline-none focus:ring-1 focus:ring-primary" />
            </div>
          }
        </div>
        <!-- Divider -->
        <div class="h-5 w-px bg-border shrink-0"></div>
        <!-- Result count -->
        <span class="shrink-0 px-3 text-[12px] text-fg-muted whitespace-nowrap">{{ visibleLines().length }} result{{ visibleLines().length === 1 ? '' : 's' }}</span>
      </div>

      @if (loading()) {
        <app-skeleton [rows]="6" />
      } @else if (!aging()) {
        <app-empty-state icon="check-circle" title="All invoices paid" message="No outstanding receivables at this time." />
      } @else {
        <!-- Summary tiles -->
        <div class="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-3">
          <div class="rounded-[5px] border border-border bg-surface p-3 shadow-[var(--shadow-card)]">
            <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-2">Current</p>
            <p class="text-[15px] font-bold text-fg">{{ aging()!.totalCurrent | orgCurrency:'1.0-0' }}</p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-3 shadow-[var(--shadow-card)]" [class.border-t-warning]="aging()!.totalDays30 > 0">
            <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-2">1–30 days</p>
            <p class="text-[15px] font-bold" [class]="aging()!.totalDays30 > 0 ? 'text-warning' : 'text-fg-muted'">
              {{ aging()!.totalDays30 > 0 ? (aging()!.totalDays30 | orgCurrency:'1.0-0') : '—' }}
            </p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-3 shadow-[var(--shadow-card)]">
            <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-2">31–60 days</p>
            <p class="text-[15px] font-bold" [class]="aging()!.totalDays60 > 0 ? 'text-orange-500' : 'text-fg-muted'">
              {{ aging()!.totalDays60 > 0 ? (aging()!.totalDays60 | orgCurrency:'1.0-0') : '—' }}
            </p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-3 shadow-[var(--shadow-card)]">
            <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-2">61–90 days</p>
            <p class="text-[15px] font-bold" [class]="aging()!.totalDays90 > 0 ? 'text-danger' : 'text-fg-muted'">
              {{ aging()!.totalDays90 > 0 ? (aging()!.totalDays90 | orgCurrency:'1.0-0') : '—' }}
            </p>
          </div>
          <div class="rounded-[5px] border border-border bg-surface p-3 shadow-[var(--shadow-card)]">
            <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-2">Over 90</p>
            <p class="text-[15px] font-bold" [class]="aging()!.totalOver90 > 0 ? 'text-danger' : 'text-fg-muted'">
              {{ aging()!.totalOver90 > 0 ? (aging()!.totalOver90 | orgCurrency:'1.0-0') : '—' }}
            </p>
          </div>
          <div class="rounded-[5px] border border-primary/40 bg-primary/5 p-3 shadow-[var(--shadow-card)]">
            <p class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted mb-2">Grand Total</p>
            <p class="text-[15px] font-bold text-primary">{{ aging()!.grandTotal | orgCurrency:'1.0-0' }}</p>
          </div>
        </div>

        <!-- Customer rows — same container style as Sales Orders -->
        <div class="overflow-hidden rounded-[5px] border border-border bg-surface shadow-[var(--shadow-card)] divide-y divide-border">
          <!-- Header -->
          <div class="hidden md:grid grid-cols-[1fr_repeat(6,minmax(0,120px))] px-4 py-2 bg-surface-hover">
            <span class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted">Customer</span>
            <span class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted text-right">Current</span>
            <span class="text-[10px] font-bold uppercase tracking-[.8px] text-warning text-right">1–30 days</span>
            <span class="text-[10px] font-bold uppercase tracking-[.8px] text-orange-500 text-right">31–60 days</span>
            <span class="text-[10px] font-bold uppercase tracking-[.8px] text-danger text-right">61–90 days</span>
            <span class="text-[10px] font-bold uppercase tracking-[.8px] text-danger text-right">Over 90</span>
            <span class="text-[10px] font-bold uppercase tracking-[.8px] text-fg-muted text-right">Total</span>
          </div>

          @for (line of visibleLines(); track line.customerName) {
            <div class="grid grid-cols-[1fr_repeat(6,minmax(0,120px))] items-center px-4 py-3 hover:bg-surface-hover transition-colors">
              <div class="min-w-0">
                <p class="text-[13px] font-semibold text-fg truncate">{{ line.customerName }}</p>
              </div>
              <p class="text-[12px] text-right text-fg">{{ line.current > 0 ? (line.current | orgCurrency:'1.0-0') : '—' }}</p>
              <p class="text-[12px] text-right" [class]="line.days30 > 0 ? 'font-medium text-warning' : 'text-fg-muted'">{{ line.days30 > 0 ? (line.days30 | orgCurrency:'1.0-0') : '—' }}</p>
              <p class="text-[12px] text-right" [class]="line.days60 > 0 ? 'font-medium text-orange-500' : 'text-fg-muted'">{{ line.days60 > 0 ? (line.days60 | orgCurrency:'1.0-0') : '—' }}</p>
              <p class="text-[12px] text-right" [class]="line.days90 > 0 ? 'font-medium text-danger' : 'text-fg-muted'">{{ line.days90 > 0 ? (line.days90 | orgCurrency:'1.0-0') : '—' }}</p>
              <p class="text-[12px] text-right" [class]="line.over90 > 0 ? 'font-medium text-danger' : 'text-fg-muted'">{{ line.over90 > 0 ? (line.over90 | orgCurrency:'1.0-0') : '—' }}</p>
              <p class="text-[13px] font-bold text-right text-fg">{{ line.total | orgCurrency:'1.0-0' }}</p>
            </div>
          }

          <!-- Totals row -->
          <div class="grid grid-cols-[1fr_repeat(6,minmax(0,120px))] items-center px-4 py-3 bg-surface-hover border-t-2 border-border">
            <p class="text-[11px] font-bold uppercase tracking-[.8px] text-fg-muted">Total</p>
            <p class="text-[13px] font-bold text-right text-fg">{{ aging()!.totalCurrent > 0 ? (aging()!.totalCurrent | orgCurrency:'1.0-0') : '—' }}</p>
            <p class="text-[13px] font-bold text-right" [class]="aging()!.totalDays30 > 0 ? 'text-warning' : 'text-fg-muted'">{{ aging()!.totalDays30 > 0 ? (aging()!.totalDays30 | orgCurrency:'1.0-0') : '—' }}</p>
            <p class="text-[13px] font-bold text-right" [class]="aging()!.totalDays60 > 0 ? 'text-orange-500' : 'text-fg-muted'">{{ aging()!.totalDays60 > 0 ? (aging()!.totalDays60 | orgCurrency:'1.0-0') : '—' }}</p>
            <p class="text-[13px] font-bold text-right" [class]="aging()!.totalDays90 > 0 ? 'text-danger' : 'text-fg-muted'">{{ aging()!.totalDays90 > 0 ? (aging()!.totalDays90 | orgCurrency:'1.0-0') : '—' }}</p>
            <p class="text-[13px] font-bold text-right" [class]="aging()!.totalOver90 > 0 ? 'text-danger' : 'text-fg-muted'">{{ aging()!.totalOver90 > 0 ? (aging()!.totalOver90 | orgCurrency:'1.0-0') : '—' }}</p>
            <p class="text-[14px] font-bold text-right text-primary">{{ aging()!.grandTotal | orgCurrency:'1.0-0' }}</p>
          </div>
        </div>
      }
    </div>
  `,
})
export class SalesArAgingComponent implements OnInit {
  private readonly service = inject(SalesService);
  readonly orgCurrency = inject(OrgCurrencyService);

  loading = signal(true);
  aging = signal<ArAging | null>(null);
  activeFilter = signal<FilterKey>('today');
  customFromDate = '';
  customToDate = '';
  searchValue = '';

  visibleLines = computed(() => {
    const lines = this.aging()?.lines ?? [];
    const q = this.searchValue.trim().toLowerCase();
    return q ? lines.filter(l => l.customerName.toLowerCase().includes(q)) : lines;
  });

  readonly filters: { key: FilterKey; label: string }[] = [
    { key: 'today', label: 'Today' },
    { key: '7d',    label: 'Last 7 days' },
    { key: '30d',   label: 'Last 30 days' },
    { key: 'custom',label: 'Custom' },
  ];

  asOfDate = computed<string>(() => {
    const f = this.activeFilter();
    if (f === 'today') return toIso(new Date());
    if (f === '7d')    return toIso(daysAgo(7));
    if (f === '30d')   return toIso(daysAgo(30));
    return this.customToDate || toIso(new Date());
  });

  fromDate = computed<string | undefined>(() =>
    this.activeFilter() === 'custom' ? this.customFromDate || undefined : undefined
  );

  displayDate = computed(() => {
    const f = this.activeFilter();
    const fmt = (s: string) => new Date(s).toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' });
    if (f === 'custom' && this.customFromDate && this.customToDate)
      return `${fmt(this.customFromDate)} – ${fmt(this.customToDate)}`;
    return fmt(this.asOfDate());
  });

  async ngOnInit() { await this.load(); }

  async setFilter(key: FilterKey) {
    this.activeFilter.set(key);
    if (key !== 'custom') await this.load();
  }

  async onCustomDateChange() {
    if (this.customToDate) await this.load();
  }

  async load() {
    this.loading.set(true);
    try {
      const data = await this.service.getArAging(this.asOfDate(), this.fromDate());
      this.aging.set(data.grandTotal > 0 ? data : null);
    } catch {
      this.aging.set(null);
    } finally {
      this.loading.set(false);
    }
  }
}

function toIso(d: Date): string {
  return d.toISOString().split('T')[0];
}
function daysAgo(n: number): Date {
  const d = new Date();
  d.setDate(d.getDate() - n);
  return d;
}
