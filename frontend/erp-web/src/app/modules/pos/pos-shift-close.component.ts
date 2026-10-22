import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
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
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { ShiftCloseDto, PosService } from './pos.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

const PAYMENT_COLORS = ['#4f46e5', '#06b6d4', '#10b981', '#f59e0b', '#ef4444', '#8b5cf6'];

@Component({
  selector: 'app-pos-shift-close',
  standalone: true,
  imports: [DecimalPipe, FormsModule, BaseChartDirective, CardComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, ButtonComponent, InputComponent,
    OrgCurrencyPipe],
  template: `
<div class="space-y-6">
  <app-page-header title="Shift Close" subtitle="End-of-day cash drawer reconciliation">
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
  </app-page-header>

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
  }
</div>
  `,
})
export class PosShiftCloseComponent implements OnInit {
  private readonly posService = inject(PosService);
  readonly orgCurrency = inject(OrgCurrencyService);

  selectedDate = new Date().toISOString().slice(0, 10);
  loading = signal(true);
  data = signal<ShiftCloseDto | null>(null);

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
</table><script>window.onload=()=>window.print()<\/script></body></html>`;
    const w = window.open('', '_blank');
    if (w) { w.document.write(html); w.document.close(); }
  }
}
