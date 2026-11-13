import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { ShiftCloseDto, ShiftCloseHistoryItem, PosService } from './pos.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { ToastService } from '../../core/toast/toast.service';

const PAYMENT_COLORS = ['#4f46e5', '#06b6d4', '#10b981', '#f59e0b', '#ef4444', '#8b5cf6'];

@Component({
  selector: 'app-pos-shift-close',
  standalone: true,
  imports: [DatePipe, DecimalPipe, FormsModule, BaseChartDirective, CardComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, ButtonComponent, InputComponent,
    BadgeComponent, EmptyStateComponent, OrgCurrencyPipe],
  template: `
<div class="space-y-6">
  <app-page-header title="Shift Close" subtitle="End-of-day cash drawer reconciliation">
    @if (activeTab() === 'count') {
      <div class="flex items-center gap-3">
        <app-input type="date" [ngModel]="selectedDate" (ngModelChange)="selectedDate = $event" />
        <app-button variant="primary" (click)="load()">
          <app-icon name="refresh" [size]="3.5" />
          Load
        </app-button>
        <app-button variant="secondary" (click)="print()">
          <app-icon name="printer" [size]="4" />
          Print
        </app-button>
      </div>
    }
  </app-page-header>

  <!-- Tab switcher + history filter on same row -->
  <div class="flex flex-wrap items-center justify-between gap-3">
    <div class="inline-flex rounded-[5px] border border-border bg-surface-hover p-1">
      <button type="button" (click)="switchTab('count')"
        [class]="activeTab() === 'count'
          ? 'rounded-[3px] bg-primary px-4 py-1.5 text-[13px] font-medium text-primary-fg'
          : 'rounded-[3px] px-4 py-1.5 text-[13px] font-medium text-fg-muted hover:text-fg'">
        Today's Count
      </button>
      <button type="button" (click)="switchTab('history')"
        [class]="activeTab() === 'history'
          ? 'rounded-[3px] bg-primary px-4 py-1.5 text-[13px] font-medium text-primary-fg'
          : 'rounded-[3px] px-4 py-1.5 text-[13px] font-medium text-fg-muted hover:text-fg'">
        History
      </button>
    </div>
    @if (activeTab() === 'history') {
      <div class="flex items-center gap-2">
        <app-input type="date" [ngModel]="historyFrom()" (ngModelChange)="historyFrom.set($event)" name="histFrom" />
        <span class="text-[12px] text-fg-muted">to</span>
        <app-input type="date" [ngModel]="historyTo()" (ngModelChange)="historyTo.set($event)" name="histTo" />
        <app-button variant="primary" (click)="loadHistory()">
          <app-icon name="search" [size]="3.5" />
          Filter
        </app-button>
        @if (historyFrom() || historyTo()) {
          <app-button variant="ghost" (click)="historyFrom.set(''); historyTo.set(''); loadHistory()">Clear</app-button>
        }
      </div>
    }
  </div>

  @if (activeTab() === 'count') {
  @if (loading()) {
    <app-skeleton [rows]="4" />
  } @else if (!data()) {
    <div class="rounded-[5px] border border-border bg-surface p-12 text-center text-[13px] text-fg-muted shadow-[var(--shadow-card)]">
      No data for selected date.
    </div>
  } @else {
    <div class="grid grid-cols-2 gap-4 sm:grid-cols-4">
      <app-stat-card label="Total Sales"    [value]="data()!.totalSales.toString()"                      icon="shopping-cart" />
      <app-stat-card label="Gross Revenue"  [value]="data()!.totalRevenue | orgCurrency:'1.2-2'"  icon="banknote"      tone="success" />
      <app-stat-card label="Returns"        [value]="data()!.returnCount.toString()"               icon="arrow-left"    tone="warning" />
      <app-stat-card label="Net Revenue"    [value]="data()!.netRevenue | orgCurrency:'1.2-2'"     icon="bar-chart"     tone="primary" />
    </div>

    <!-- Payment Method chart + table -->
    <app-card>
      <div class="p-5">
        <h3 class="font-semibold text-[15px] text-fg mb-5">Payment Method Breakdown</h3>
        <div class="flex flex-col md:flex-row gap-6 items-start">

          <!-- Doughnut chart -->
          @if (data()!.byPaymentMethod.length > 0) {
            <div class="h-52 w-full md:w-60 shrink-0">
              <canvas baseChart
                [data]="paymentChartData()"
                [options]="doughnutOptions"
                type="doughnut">
              </canvas>
            </div>
          }

          <!-- Table -->
          <div class="flex-1 overflow-x-auto">
            <table class="w-full text-[13px]">
              <thead>
                <tr class="border-b border-border">
                  <th class="py-2 text-left font-medium text-fg-muted">Method</th>
                  <th class="py-2 text-right font-medium text-fg-muted">Count</th>
                  <th class="py-2 text-right font-medium text-fg-muted">Revenue</th>
                  <th class="py-2 text-right font-medium text-fg-muted">Share</th>
                </tr>
              </thead>
              <tbody>
                @for (row of data()!.byPaymentMethod; track row.method; let i = $index) {
                  <tr class="border-b border-border/40 last:border-0">
                    <td class="py-2.5 text-fg">
                      <div class="flex items-center gap-2">
                        <span class="inline-block h-2.5 w-2.5 rounded-full shrink-0"
                              [style.background]="paymentColor(i)"></span>
                        {{ row.method }}
                      </div>
                    </td>
                    <td class="py-2.5 text-right text-fg-muted tabular-nums">{{ row.count }}</td>
                    <td class="py-2.5 text-right font-mono text-fg tabular-nums">{{ row.revenue | orgCurrency:'1.2-2' }}</td>
                    <td class="py-2.5 text-right tabular-nums text-fg-muted">
                      {{ data()!.totalRevenue > 0 ? (row.revenue / data()!.totalRevenue * 100 | number:'1.1-1') : '0.0' }}%
                    </td>
                  </tr>
                }
              </tbody>
              <tfoot>
                <tr class="border-t-2 border-border font-semibold">
                  <td class="py-2.5 text-fg">Total</td>
                  <td class="py-2.5 text-right text-fg tabular-nums">{{ data()!.totalSales }}</td>
                  <td class="py-2.5 text-right font-mono text-fg tabular-nums">{{ data()!.totalRevenue | orgCurrency:'1.2-2' }}</td>
                  <td class="py-2.5 text-right text-fg">100%</td>
                </tr>
              </tfoot>
            </table>
          </div>
        </div>
      </div>
    </app-card>

    <!-- Denomination Counting -->
    <app-card>
      <div class="p-5">
        <div class="flex items-center justify-between mb-4">
          <h3 class="font-semibold text-[15px] text-fg">Cash Drawer Count</h3>
          <div class="text-right">
            <p class="text-[10px] text-fg-muted uppercase tracking-[.7px] font-bold">Counted Total</p>
            <p class="text-xl font-bold tabular-nums" [class]="cashVariance() === 0 ? 'text-fg' : cashVariance() > 0 ? 'text-success' : 'text-danger'">
              {{ countedCash() | orgCurrency:'1.2-2' }}
            </p>
          </div>
        </div>
        <div class="grid grid-cols-2 sm:grid-cols-5 gap-3 mb-4">
          @for (d of denominations; track d.value) {
            <div class="rounded-[5px] border border-border bg-surface-hover p-3 text-center">
              <p class="text-[10px] text-fg-muted font-bold mb-1.5">{{ d.value }}</p>
              <input type="number" min="0" step="1"
                [ngModel]="d.count"
                (ngModelChange)="d.count = $event; refreshCounted()"
                class="w-full rounded border border-border bg-surface px-2 py-1.5 text-center text-[13px] font-semibold text-fg outline-none focus:border-primary tabular-nums" />
              <p class="text-[10px] text-fg-muted mt-1 tabular-nums">{{ (d.value * d.count) | orgCurrency:'1.0-0' }}</p>
            </div>
          }
        </div>
        <div class="rounded-[5px] border border-border p-3 flex items-center justify-between text-[13px]"
          [class]="cashVariance() === 0 ? 'bg-success/5 border-success/30' : cashVariance() > 0 ? 'bg-success/5 border-success/30' : 'bg-danger/5 border-danger/30'">
          <span class="text-fg-muted">Cash sales recorded</span>
          <span class="font-mono font-medium text-fg tabular-nums">{{ cashRevenue() | orgCurrency:'1.2-2' }}</span>
          <span class="mx-3 text-fg-muted">vs counted</span>
          <span class="font-mono font-bold tabular-nums" [class]="cashVariance() >= 0 ? 'text-success' : 'text-danger'">
            {{ cashVariance() >= 0 ? '+' : '' }}{{ cashVariance() | orgCurrency:'1.2-2' }}
          </span>
          @if (cashVariance() === 0) {
            <span class="ml-2 text-[11px] font-semibold text-success">✓ Balanced</span>
          }
        </div>
      </div>
    </app-card>

    <!-- Reconciliation Summary -->
    <app-card>
      <div class="p-5 space-y-3">
        <h3 class="font-semibold text-[15px] text-fg">Reconciliation Summary</h3>
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 text-[13px]">
          <div class="flex justify-between py-2.5 border-b border-border">
            <span class="text-fg-muted">Gross Revenue</span>
            <span class="font-mono font-medium text-fg tabular-nums">{{ data()!.totalRevenue | orgCurrency:'1.2-2' }}</span>
          </div>
          <div class="flex justify-between py-2.5 border-b border-border">
            <span class="text-fg-muted">Return Amount</span>
            <span class="font-mono font-medium text-danger tabular-nums">−{{ data()!.returnAmount | orgCurrency:'1.2-2' }}</span>
          </div>
          <div class="flex justify-between py-2.5 border-b border-border">
            <span class="text-fg-muted">Voids</span>
            <span class="text-fg tabular-nums">{{ data()!.voidCount }}</span>
          </div>
          <div class="flex justify-between py-2.5 font-semibold text-[15px]">
            <span class="text-fg">Net Revenue</span>
            <span class="font-mono text-fg tabular-nums">{{ data()!.netRevenue | orgCurrency:'1.2-2' }}</span>
          </div>
        </div>
      </div>
    </app-card>

    <!-- Digital payment settlement (read-only from system) -->
    @let digitalRows = data()!.byPaymentMethod.filter(r => r.method !== 'Cash');
    @if (digitalRows.length > 0) {
      <app-card>
        <div class="p-5">
          <h3 class="font-semibold text-[15px] text-fg mb-1">Digital Payment Settlement</h3>
          <p class="mb-4 text-[11px] text-fg-muted">These amounts are recorded from the system. Verify against your bank/UPI portal statements.</p>
          <div class="divide-y divide-border">
            @for (row of digitalRows; track row.method) {
              <div class="flex items-center justify-between py-3 text-[13px]">
                <div class="flex items-center gap-2">
                  <span class="flex size-7 items-center justify-center rounded-lg bg-primary-bg text-primary">
                    <app-icon name="wallet" [size]="3.5" />
                  </span>
                  <span class="font-medium text-fg">{{ row.method }}</span>
                  <span class="text-[11px] text-fg-muted">{{ row.count }} txn{{ row.count !== 1 ? 's' : '' }}</span>
                </div>
                <span class="font-mono font-semibold text-fg tabular-nums">{{ row.revenue | orgCurrency:'1.2-2' }}</span>
              </div>
            }
          </div>
        </div>
      </app-card>
    }

    <!-- Save shift close -->
    <app-card>
      <div class="p-5 space-y-4">
        <h3 class="font-semibold text-[15px] text-fg">Save &amp; Close Shift</h3>
        <label class="block">
          <span class="mb-1 block text-[11px] font-medium text-fg">Notes (optional)</span>
          <textarea [(ngModel)]="saveNotes" name="saveNotes" rows="2"
            placeholder="Any remarks about tonight's count…"
            class="w-full rounded-[5px] border border-transparent bg-surface-hover px-3 py-2 text-[13px] text-fg placeholder:text-fg-subtle focus:border-primary focus:bg-surface focus:outline-none focus:ring-2 focus:ring-primary/20"></textarea>
        </label>
        <div class="flex items-center justify-between">
          <p class="text-[12px] text-fg-muted">
            Cash variance:
            <span class="font-semibold" [class]="cashVariance() === 0 ? 'text-success' : cashVariance() > 0 ? 'text-success' : 'text-danger'">
              {{ cashVariance() >= 0 ? '+' : '' }}{{ cashVariance() | orgCurrency:'1.2-2' }}
            </span>
          </p>
          <app-button variant="primary" [loading]="saving()" (click)="saveShiftClose()">
            <app-icon name="check" [size]="3.5" />
            Save Shift Close
          </app-button>
        </div>
      </div>
    </app-card>
  }
  } @else {
    <!-- History tab -->
    @if (historyLoading()) {
      <app-skeleton [rows]="5" />
    } @else if (history().length === 0) {
      <app-card>
        <app-empty-state icon="clock" title="No shift closes recorded yet" description="Save a shift close from the Today's Count tab and it will appear here." />
      </app-card>
    } @else {
      <app-card>
        <div class="divide-y divide-border">
          @for (item of history(); track item.id) {
            <div>
              <button type="button" (click)="toggleHistoryRow(item.id)"
                class="flex w-full items-center gap-4 px-5 py-3.5 text-left hover:bg-surface-hover">
                <div class="flex min-w-0 flex-1 items-center gap-4">
                  <div class="min-w-0">
                    <p class="text-[13px] font-medium text-fg">{{ item.shiftDate | date:'mediumDate' }}</p>
                    <p class="text-[11px] text-fg-muted">Closed by {{ item.closedBy }} · {{ item.closedAt | date:'shortTime' }}</p>
                  </div>
                </div>
                <div class="flex shrink-0 items-center gap-4 text-right text-[13px]">
                  <div>
                    <p class="text-[10px] font-bold uppercase tracking-[.6px] text-fg-muted">Counted</p>
                    <p class="font-mono font-semibold text-fg tabular-nums">{{ item.countedCash | orgCurrency:'1.0-0' }}</p>
                  </div>
                  <div>
                    <p class="text-[10px] font-bold uppercase tracking-[.6px] text-fg-muted">Variance</p>
                    <p class="font-mono font-semibold tabular-nums" [class]="varianceTone(item.variance)">
                      {{ item.variance >= 0 ? '+' : '' }}{{ item.variance | orgCurrency:'1.2-2' }}
                    </p>
                  </div>
                  <app-badge [tone]="item.variance === 0 ? 'success' : item.variance > 0 ? 'warning' : 'danger'">
                    {{ item.variance === 0 ? 'Balanced' : item.variance > 0 ? 'Over' : 'Short' }}
                  </app-badge>
                  <app-icon [name]="expandedHistoryId() === item.id ? 'chevron-up' : 'chevron-down'" [size]="4" class="text-fg-muted" />
                </div>
              </button>

              @if (expandedHistoryId() === item.id) {
                <div class="border-t border-border bg-surface-hover px-5 py-4">
                  <div class="grid grid-cols-2 gap-x-6 gap-y-2 text-[12px] sm:grid-cols-4 mb-4">
                    <div>
                      <p class="text-fg-muted">Recorded Cash</p>
                      <p class="font-mono font-semibold text-fg">{{ item.recordedCash | orgCurrency:'1.2-2' }}</p>
                    </div>
                    <div>
                      <p class="text-fg-muted">Counted Cash</p>
                      <p class="font-mono font-semibold text-fg">{{ item.countedCash | orgCurrency:'1.2-2' }}</p>
                    </div>
                    <div>
                      <p class="text-fg-muted">Variance</p>
                      <p class="font-mono font-semibold" [class]="varianceTone(item.variance)">
                        {{ item.variance >= 0 ? '+' : '' }}{{ item.variance | orgCurrency:'1.2-2' }}
                      </p>
                    </div>
                    @if (item.notes) {
                      <div class="col-span-2 sm:col-span-1">
                        <p class="text-fg-muted">Notes</p>
                        <p class="text-fg">{{ item.notes }}</p>
                      </div>
                    }
                  </div>
                  @if (item.denominations.length > 0) {
                    <p class="mb-2 text-[10px] font-bold uppercase tracking-[.6px] text-fg-muted">Denomination breakdown</p>
                    <div class="flex flex-wrap gap-2">
                      @for (d of item.denominations; track d.value) {
                        @if (d.count > 0) {
                          <span class="rounded-full border border-border bg-surface px-3 py-1 text-[11px] text-fg-muted">
                            ₹{{ d.value }} × {{ d.count }} = <span class="font-semibold text-fg">₹{{ d.value * d.count }}</span>
                          </span>
                        }
                      }
                    </div>
                  }
                </div>
              }
            </div>
          }
        </div>
      </app-card>
    }
  }
</div>
  `,
})
export class PosShiftCloseComponent implements OnInit {
  private readonly posService = inject(PosService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  activeTab = signal<'count' | 'history'>('count');
  selectedDate = new Date().toISOString().slice(0, 10);
  loading = signal(true);
  data = signal<ShiftCloseDto | null>(null);

  // History
  historyLoading = signal(false);
  history = signal<ShiftCloseHistoryItem[]>([]);
  expandedHistoryId = signal<string | null>(null);
  historyFrom = signal('');
  historyTo = signal('');

  // Save
  saving = signal(false);
  saveNotes = '';

  denominations = [
    { value: 2000, count: 0 }, { value: 500, count: 0 }, { value: 200, count: 0 },
    { value: 100, count: 0 }, { value: 50, count: 0 }, { value: 20, count: 0 },
    { value: 10, count: 0 }, { value: 5, count: 0 }, { value: 2, count: 0 }, { value: 1, count: 0 },
  ];
  countedCash = signal(0);

  refreshCounted() {
    this.countedCash.set(this.denominations.reduce((s, d) => s + d.value * (d.count || 0), 0));
  }

  cashRevenue = computed(() => {
    const d = this.data();
    if (!d) return 0;
    return d.byPaymentMethod.find(r => r.method === 'Cash')?.revenue ?? 0;
  });

  cashVariance = computed(() => this.countedCash() - this.cashRevenue());

  paymentChartData = computed<ChartData<'doughnut'>>(() => {
    const d = this.data();
    if (!d) return { labels: [], datasets: [] };
    return {
      labels: d.byPaymentMethod.map(r => r.method),
      datasets: [{
        data: d.byPaymentMethod.map(r => r.revenue),
        backgroundColor: d.byPaymentMethod.map((_, i) => PAYMENT_COLORS[i % PAYMENT_COLORS.length]),
        hoverBackgroundColor: d.byPaymentMethod.map((_, i) => PAYMENT_COLORS[i % PAYMENT_COLORS.length]),
        borderWidth: 2,
        borderColor: 'transparent',
      }],
    };
  });

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: {
      legend: { position: 'right', labels: { font: { size: 11 }, color: '#9ca3af', padding: 12 } },
      tooltip: {
        callbacks: {
          label: ctx => ` ${this.orgCurrency.symbol()}${Number(ctx.parsed).toLocaleString('en-IN', { maximumFractionDigits: 0 })}`,
        },
      },
    },
  };

  paymentColor(i: number): string {
    return PAYMENT_COLORS[i % PAYMENT_COLORS.length];
  }

  async ngOnInit() { await this.load(); }

  async switchTab(tab: 'count' | 'history') {
    this.activeTab.set(tab);
    if (tab === 'history' && this.history().length === 0) {
      await this.loadHistory();
    }
  }

  async loadHistory() {
    this.historyLoading.set(true);
    try {
      this.history.set(await this.posService.getShiftCloseHistory(
        this.historyFrom() || undefined,
        this.historyTo() || undefined,
      ));
    } catch {
      this.toast.error('Could not load history.');
    } finally {
      this.historyLoading.set(false);
    }
  }

  async saveShiftClose() {
    const d = this.data();
    if (!d) return;
    this.saving.set(true);
    try {
      await this.posService.saveShiftClose({
        shiftDate: this.selectedDate,
        countedCash: this.countedCash(),
        recordedCash: this.cashRevenue(),
        variance: this.cashVariance(),
        notes: this.saveNotes.trim() || undefined,
        denominations: this.denominations.map(den => ({ value: den.value, count: den.count })),
      });
      this.toast.success('Shift close saved.');
      this.saveNotes = '';
      // refresh history if tab is open
      if (this.activeTab() === 'history') await this.loadHistory();
      else this.history.set([]); // force refresh next time
    } catch {
      this.toast.error('Could not save shift close.');
    } finally {
      this.saving.set(false);
    }
  }

  toggleHistoryRow(id: string) {
    this.expandedHistoryId.set(this.expandedHistoryId() === id ? null : id);
  }

  varianceTone(variance: number): string {
    if (variance === 0) return 'text-success';
    return variance > 0 ? 'text-success' : 'text-danger';
  }

  async load() {
    this.loading.set(true);
    try {
      const result = await this.posService.getShiftClose(this.selectedDate);
      this.data.set(result);
      this.denominations.forEach(d => d.count = 0);
      this.countedCash.set(0);
    } catch {
      this.data.set(null);
    } finally {
      this.loading.set(false);
    }
  }

  print() {
    const d = this.data();
    if (!d) return;
    const rows = d.byPaymentMethod.map(r =>
      `<tr><td>${r.method}</td><td class="num">${r.count}</td><td class="num">${this.orgCurrency.symbol()}${r.revenue.toFixed(2)}</td></tr>`
    ).join('');
    const html = `<!DOCTYPE html><html><head><meta charset="utf-8"/><title>Shift Close — ${d.shiftDate.slice(0,10)}</title>
<style>body{font-family:Arial;font-size:12px;margin:24px;max-width:600px}
h2{margin:0 0 12px}table{width:100%;border-collapse:collapse}
th,td{padding:6px 8px;border-bottom:1px solid #ddd;text-align:left}.num{text-align:right}
.total{font-weight:700;border-top:2px solid #333}@media print{body{margin:0}}</style></head>
<body><h2>Shift Close Report — ${d.shiftDate.slice(0,10)}</h2>
<table><thead><tr><th>Method</th><th class="num">Count</th><th class="num">Revenue</th></tr></thead>
<tbody>${rows}</tbody>
<tfoot><tr class="total"><td>Net Revenue</td><td></td><td class="num">${this.orgCurrency.symbol()}${d.netRevenue.toFixed(2)}</td></tr></tfoot>
</table><script>window.onload=function(){window.addEventListener(\"afterprint\",function(){window.close()});window.print()}<\/script></body></html>`;
    const w = window.open('', '_blank');
    if (w) { w.document.write(html); w.document.close(); }
  }
}
