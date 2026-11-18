import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { CardComponent } from '../../shared/components/card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { GstSummaryDto, PosService } from './pos.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

const MONTH_LABELS: Record<string, string> = {
  '01': 'January', '02': 'February', '03': 'March', '04': 'April',
  '05': 'May', '06': 'June', '07': 'July', '08': 'August',
  '09': 'September', '10': 'October', '11': 'November', '12': 'December',
};

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
@Component({
  selector: 'app-pos-gst-report',
  standalone: true,
  imports: [DecimalPipe, FormsModule, BaseChartDirective, ButtonComponent, IconComponent, InputComponent,
    PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent, CardComponent,
    TableToolbarComponent, OrgCurrencyPipe],
  templateUrl: './pos-gst-report.component.html',
})
export class PosGstReportComponent implements OnInit {
  private readonly posService = inject(PosService);
  readonly orgCurrency = inject(OrgCurrencyService);

  readonly currentYear = new Date().getFullYear();
  readonly yearOptions: SelectOption[] = Array.from({ length: 5 }, (_, i) => {
    const y = this.currentYear - i;
    return { value: String(y), label: String(y) };
  });

  mode = signal<'year' | 'custom'>('year');

  private _yearStr = signal(String(this.currentYear));
  get selectedYear(): string { return this._yearStr(); }
  set selectedYear(v: string) { this._yearStr.set(v); }

  private _fromDate = signal('');
  get fromDate(): string { return this._fromDate(); }
  set fromDate(v: string) { this._fromDate.set(v); }

  private _toDate = signal('');
  get toDate(): string { return this._toDate(); }
  set toDate(v: string) { this._toDate.set(v); }

  private _search = signal('');
  get search(): string { return this._search(); }
  set search(v: string) { this._search.set(v); }

  summary = signal<GstSummaryDto | null>(null);
  loading = signal(false);

  filteredRows = computed(() => {
    const s = this.summary();
    if (!s) return [];
    const q = this._search().toLowerCase().trim();
    const sorted = [...s.rows].sort((a, b) => b.period.localeCompare(a.period));
    if (!q) return sorted;
    return sorted.filter(r => this.monthLabel(r.period).toLowerCase().includes(q));
  });

  filteredTotals = computed(() => {
    const rows = this.filteredRows();
    return {
      taxable: rows.reduce((a, r) => a + r.taxableAmount, 0),
      cgst: rows.reduce((a, r) => a + r.cgstAmount, 0),
      sgst: rows.reduce((a, r) => a + r.sgstAmount, 0),
      gst: rows.reduce((a, r) => a + r.totalGst, 0),
      invoices: rows.reduce((a, r) => a + r.invoiceCount, 0),
    };
  });

  gstTrendChartData = computed<ChartData<'bar'>>(() => {
    const rows = this.filteredRows();
    return {
      labels: rows.map(r => this.monthLabel(r.period)),
      datasets: [
        { label: 'CGST', data: rows.map(r => r.cgstAmount), backgroundColor: '#4f46e5', borderRadius: 4, maxBarThickness: 24 },
        { label: 'SGST', data: rows.map(r => r.sgstAmount), backgroundColor: '#06b6d4', borderRadius: 4, maxBarThickness: 24 },
      ],
    };
  });

  readonly gstBarOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'top', labels: { font: { size: 11 }, color: '#9ca3af', padding: 12 } },
      tooltip: {
        callbacks: {
          label: ctx => ` ${this.orgCurrency.symbol()}${Number(ctx.parsed.y).toLocaleString('en-IN', { maximumFractionDigits: 0 })}`,
        },
      },
    },
    scales: {
      x: { grid: { display: false }, ticks: { font: { size: 11 }, color: '#9ca3af' } },
      y: {
        grid: { color: 'rgba(148,152,176,0.15)' },
        border: { display: false },
        ticks: {
          font: { size: 11 },
          color: '#9ca3af',
          callback: v => `${this.orgCurrency.symbol()}${Number(v) >= 100000 ? (Number(v) / 100000).toFixed(1) + 'L' : Number(v) >= 1000 ? (Number(v) / 1000).toFixed(0) + 'K' : v}`,
        },
      },
    },
  };

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    if (this.mode() === 'custom' && (!this._fromDate() || !this._toDate())) return;
    this.loading.set(true);
    this._search.set('');
    try {
      const opts = this.mode() === 'custom'
        ? { from: this._fromDate(), to: this._toDate() }
        : { year: Number(this._yearStr()) };
      this.summary.set(await this.posService.getGstSummary(opts));
    } finally {
      this.loading.set(false);
    }
  }

  setMode(m: 'year' | 'custom'): void {
    this.mode.set(m);
    this.summary.set(null);
    this._search.set('');
  }

  monthLabel(period: string): string {
    const [y, m] = period.split('-');
    const label = MONTH_LABELS[m] ?? period;
    return this.mode() === 'custom' ? `${label} ${y}` : label;
  }

  rangeLabel(): string {
    if (this.mode() === 'custom' && this._fromDate() && this._toDate()) {
      return `${this._fromDate()}_${this._toDate()}`;
    }
    return this._yearStr();
  }

  exportCsv(): void {
    const rows = this.filteredRows();
    if (!rows.length) return;
    const t = this.filteredTotals();
    const header = ['Period', 'Month', 'Invoices', 'Taxable Value', 'CGST', 'SGST', 'Total GST'];
    const lines = rows.map(r => [r.period, this.monthLabel(r.period), r.invoiceCount, r.taxableAmount, r.cgstAmount, r.sgstAmount, r.totalGst]);
    lines.push(['', 'TOTAL', t.invoices, t.taxable, t.cgst, t.sgst, t.gst]);
    const csv = [header, ...lines].map(r => r.join(',')).join('\n');
    const a = document.createElement('a');
    a.href = 'data:text/csv;charset=utf-8,' + encodeURIComponent(csv);
    a.download = `GST_Summary_${this.rangeLabel()}.csv`;
    a.click();
  }
}
