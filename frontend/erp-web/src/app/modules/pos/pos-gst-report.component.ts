import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { GstSummaryDto, PosService } from './pos.service';

const MONTH_LABELS: Record<string, string> = {
  '01': 'January', '02': 'February', '03': 'March', '04': 'April',
  '05': 'May', '06': 'June', '07': 'July', '08': 'August',
  '09': 'September', '10': 'October', '11': 'November', '12': 'December',
};

@Component({
  selector: 'app-pos-gst-report',
  standalone: true,
  imports: [DecimalPipe, FormsModule, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SelectComponent, SkeletonComponent],
  templateUrl: './pos-gst-report.component.html',
})
export class PosGstReportComponent implements OnInit {
  private readonly posService = inject(PosService);

  readonly currentYear = new Date().getFullYear();
  readonly yearOptions: SelectOption[] = Array.from({ length: 4 }, (_, i) => {
    const y = this.currentYear - i;
    return { value: String(y), label: String(y) };
  });

  yearStr = signal(String(this.currentYear));
  get selectedYear(): string { return this.yearStr(); }
  set selectedYear(v: string) { this.yearStr.set(v); }

  summary = signal<GstSummaryDto | null>(null);
  loading = signal(false);

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.summary.set(await this.posService.getGstSummary(Number(this.yearStr())));
    } finally {
      this.loading.set(false);
    }
  }

  totalInvoiceCount(summary: GstSummaryDto): number {
    return summary.rows.reduce((a, r) => a + r.invoiceCount, 0);
  }

  monthLabel(period: string): string {
    const m = period.split('-')[1];
    return MONTH_LABELS[m] ?? period;
  }

  exportCsv(): void {
    const s = this.summary();
    if (!s) return;
    const rows = [
      ['Period', 'Month', 'Invoices', 'Taxable Value', 'CGST', 'SGST', 'Total GST'],
      ...s.rows.map(r => [r.period, this.monthLabel(r.period), r.invoiceCount, r.taxableAmount, r.cgstAmount, r.sgstAmount, r.totalGst]),
      ['', 'TOTAL', s.rows.reduce((a, r) => a + r.invoiceCount, 0), s.totalTaxable, s.totalCgst, s.totalSgst, s.totalGst],
    ];
    const csv = rows.map(r => r.join(',')).join('\n');
    const a = document.createElement('a');
    a.href = 'data:text/csv;charset=utf-8,' + encodeURIComponent(csv);
    a.download = `GST_Summary_${this.yearStr()}.csv`;
    a.click();
  }
}
