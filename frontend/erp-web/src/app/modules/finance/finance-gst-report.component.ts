import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SalesService, GstSummary } from '../sales/sales.service';
import { FinanceService, GstReturnDto } from './finance.service';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import type { BadgeTone } from '../../shared/components/badge.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-finance-gst-report',
  standalone: true,
  imports: [CommonModule, FormsModule, CurrencyPipe, DatePipe, StatCardComponent, ButtonComponent, BadgeComponent, PageHeaderComponent, SkeletonComponent, OrgCurrencyPipe],
  templateUrl: './finance-gst-report.component.html',
})
export class FinanceGstReportComponent implements OnInit {
  private readonly salesSvc = inject(SalesService);
  private readonly financeSvc = inject(FinanceService);

  summary = signal<GstSummary | null>(null);
  returns = signal<GstReturnDto[]>([]);
  loading = signal(false);
  saving = signal(false);
  error = signal<string | null>(null);

  now = new Date();
  selectedYear = signal(this.now.getFullYear());
  selectedMonth = signal(this.now.getMonth() + 1);

  months = [
    { value: 1, label: 'January' }, { value: 2, label: 'February' }, { value: 3, label: 'March' },
    { value: 4, label: 'April' }, { value: 5, label: 'May' }, { value: 6, label: 'June' },
    { value: 7, label: 'July' }, { value: 8, label: 'August' }, { value: 9, label: 'September' },
    { value: 10, label: 'October' }, { value: 11, label: 'November' }, { value: 12, label: 'December' },
  ];

  years = Array.from({ length: 5 }, (_, i) => this.now.getFullYear() - i);

  periodLabel = computed(() => {
    const m = this.months.find(m => m.value === this.selectedMonth());
    return `${m?.label ?? ''} ${this.selectedYear()}`;
  });

  currentPeriodReturn = computed(() =>
    this.returns().find(r => r.year === this.selectedYear() && r.month === this.selectedMonth()) ?? null
  );

  async ngOnInit() {
    await Promise.all([this.load(), this.loadReturns()]);
  }

  async load() {
    this.loading.set(true);
    this.error.set(null);
    try { this.summary.set(await this.salesSvc.getGstSummary(this.selectedYear(), this.selectedMonth())); }
    catch { this.error.set('Failed to load GST summary.'); }
    finally { this.loading.set(false); }
  }

  private async loadReturns() {
    try { this.returns.set(await this.financeSvc.getGstReturns()); }
    catch { /* non-critical */ }
  }

  async draftReturn() {
    const s = this.summary();
    if (!s) return;
    this.saving.set(true);
    try {
      await this.financeSvc.draftGstReturn({ year: this.selectedYear(), month: this.selectedMonth(), outputTax: s.outputTax, inputTax: s.inputTax, netTax: s.netTax });
      await this.loadReturns();
    } catch { this.error.set('Failed to create draft return.'); }
    finally { this.saving.set(false); }
  }

  async fileReturn(id: string) {
    this.saving.set(true);
    try {
      await this.financeSvc.fileGstReturn(id);
      await this.loadReturns();
    } catch { this.error.set('Failed to file return.'); }
    finally { this.saving.set(false); }
  }

  tone(status: string): BadgeTone {
    return status === 'Filed' ? 'success' : 'warning';
  }

  monthName(m: number): string {
    return this.months.find(x => x.value === m)?.label ?? String(m);
  }
}
