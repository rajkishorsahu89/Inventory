import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SalesService, GstSummary } from '../sales/sales.service';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ButtonComponent } from '../../shared/components/button.component';

@Component({
  selector: 'app-finance-gst-report',
  standalone: true,
  imports: [CommonModule, FormsModule, CurrencyPipe, StatCardComponent, ButtonComponent],
  templateUrl: './finance-gst-report.component.html',
})
export class FinanceGstReportComponent implements OnInit {
  private readonly svc = inject(SalesService);

  summary = signal<GstSummary | null>(null);
  loading = signal(false);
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

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    this.error.set(null);
    try { this.summary.set(await this.svc.getGstSummary(this.selectedYear(), this.selectedMonth())); }
    catch { this.error.set('Failed to load GST summary.'); }
    finally { this.loading.set(false); }
  }
}
