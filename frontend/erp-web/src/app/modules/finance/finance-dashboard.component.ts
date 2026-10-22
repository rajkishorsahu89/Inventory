import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { IconComponent } from '../../shared/components/icon.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { CardComponent } from '../../shared/components/card.component';
import { AccountDto, FinanceService, JournalEntryDto } from './finance.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

const ACCOUNT_TYPE_COLORS: Record<string, string> = {
  Asset: '#4f46e5',
  Liability: '#db2777',
  Equity: '#16a34a',
  Revenue: '#0ea5e9',
  Expense: '#d97706',
};

@Component({
  selector: 'app-finance-dashboard',
  standalone: true,
  imports: [
    DatePipe,
    RouterLink,
    BaseChartDirective,
    IconComponent,
    StatCardComponent,
    BadgeComponent,
    PageHeaderComponent,
    SkeletonComponent,
    CardComponent,
  ],
  templateUrl: './finance-dashboard.component.html',
})
export class FinanceDashboardComponent implements OnInit {
  private readonly financeService = inject(FinanceService);
  readonly orgCurrency = inject(OrgCurrencyService);

  loading = signal(true);
  accounts = signal<AccountDto[]>([]);
  journalEntries = signal<JournalEntryDto[]>([]);

  totalAccounts = computed(() => this.accounts().length);

  assetBalance = computed(() =>
    this.accounts()
      .filter((a) => a.type === 'Asset')
      .reduce((s, a) => s + a.balance, 0),
  );

  liabilityBalance = computed(() =>
    this.accounts()
      .filter((a) => a.type === 'Liability')
      .reduce((s, a) => s + a.balance, 0),
  );

  netEquity = computed(() => this.assetBalance() - this.liabilityBalance());

  postedEntries = computed(() => this.journalEntries().filter((e) => e.status === 'Posted'));
  draftEntries = computed(() => this.journalEntries().filter((e) => e.status === 'Draft'));

  private accountTypeMap = computed(() =>
    new Map<string, string>(this.accounts().map((a) => [a.id, a.type]))
  );

  revenue = computed(() => {
    const typeMap = this.accountTypeMap();
    let total = 0;
    for (const entry of this.postedEntries())
      for (const line of entry.lines)
        if (typeMap.get(line.accountId) === 'Revenue') total += line.credit - line.debit;
    return total;
  });

  expenses = computed(() => {
    const typeMap = this.accountTypeMap();
    let total = 0;
    for (const entry of this.postedEntries())
      for (const line of entry.lines)
        if (typeMap.get(line.accountId) === 'Expense') total += line.debit - line.credit;
    return total;
  });

  netIncome = computed(() => this.revenue() - this.expenses());

  recentPostedEntries = computed(() =>
    [...this.postedEntries()]
      .sort((a, b) => new Date(b.entryDate).getTime() - new Date(a.entryDate).getTime())
      .slice(0, 5),
  );

  accountBalanceByTypeChartData = computed<ChartData<'doughnut'>>(() => {
    const types = ['Asset', 'Liability', 'Equity', 'Revenue', 'Expense'];
    const labels: string[] = [];
    const data: number[] = [];
    const colors: string[] = [];
    for (const type of types) {
      const total = this.accounts()
        .filter((a) => a.type === type)
        .reduce((s, a) => s + Math.abs(a.balance), 0);
      if (total > 0) {
        labels.push(type);
        data.push(total);
        colors.push(ACCOUNT_TYPE_COLORS[type] ?? '#9498b0');
      }
    }
    return {
      labels,
      datasets: [
        {
          data,
          backgroundColor: colors,
          borderWidth: 0,
          hoverOffset: 6,
        },
      ],
    };
  });

  monthlyDebitChartData = computed<ChartData<'bar'>>(() => {
    const now = new Date();
    const months: string[] = [];
    const values: number[] = [];
    for (let i = 5; i >= 0; i--) {
      const d = new Date(now.getFullYear(), now.getMonth() - i, 1);
      months.push(d.toLocaleString('default', { month: 'short' }));
      const total = this.postedEntries()
        .filter((e) => {
          const date = new Date(e.entryDate);
          return date.getFullYear() === d.getFullYear() && date.getMonth() === d.getMonth();
        })
        .reduce((s, e) => s + e.totalDebit, 0);
      values.push(total);
    }
    return {
      labels: months,
      datasets: [
        {
          label: 'Total Debit',
          data: values,
          backgroundColor: '#4f46e5',
          borderRadius: 6,
          maxBarThickness: 40,
        },
      ],
    };
  });

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: {
      legend: {
        position: 'right',
        labels: { boxWidth: 10, padding: 12, font: { size: 12 } },
      },
    },
  };

  monthlyRevenueExpenseChartData = computed<ChartData<'line'>>(() => {
    const now = new Date();
    const typeMap = this.accountTypeMap();
    const months: string[] = [];
    const revenueValues: number[] = [];
    const expenseValues: number[] = [];
    for (let i = 5; i >= 0; i--) {
      const d = new Date(now.getFullYear(), now.getMonth() - i, 1);
      months.push(d.toLocaleString('default', { month: 'short' }));
      let rev = 0, exp = 0;
      for (const entry of this.postedEntries()) {
        const date = new Date(entry.entryDate);
        if (date.getFullYear() !== d.getFullYear() || date.getMonth() !== d.getMonth()) continue;
        for (const line of entry.lines) {
          const type = typeMap.get(line.accountId);
          if (type === 'Revenue') rev += line.credit - line.debit;
          if (type === 'Expense') exp += line.debit - line.credit;
        }
      }
      revenueValues.push(Math.max(0, rev));
      expenseValues.push(Math.max(0, exp));
    }
    return {
      labels: months,
      datasets: [
        { label: 'Revenue', data: revenueValues, borderColor: '#16a34a', backgroundColor: 'rgba(22,163,74,0.1)', tension: 0.3, fill: true, pointBackgroundColor: '#16a34a' },
        { label: 'Expenses', data: expenseValues, borderColor: '#d97706', backgroundColor: 'rgba(217,119,6,0.08)', tension: 0.3, fill: true, pointBackgroundColor: '#d97706' },
      ],
    };
  });

  readonly lineOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'top', labels: { boxWidth: 10, padding: 12, font: { size: 11 } } },
      tooltip: { callbacks: { label: (ctx) => ` ${this.orgCurrency.symbol()}${Number(ctx.parsed.y).toLocaleString('en-IN')}` } },
    },
    scales: {
      y: { ticks: { callback: (v) => `${this.orgCurrency.symbol()}${Number(v).toLocaleString('en-IN')}` }, grid: { color: 'rgba(148,152,176,0.15)' } },
      x: { grid: { display: false } },
    },
  };

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      tooltip: {
        callbacks: { label: (ctx) => ` ${this.orgCurrency.symbol()}${Number(ctx.parsed.y).toLocaleString('en-IN')}` },
      },
    },
    scales: {
      y: {
        ticks: { callback: (v) => `${this.orgCurrency.symbol()}${Number(v).toLocaleString('en-IN')}` },
        grid: { color: 'rgba(148,152,176,0.15)' },
      },
      x: { grid: { display: false } },
    },
  };

  formatAmount(v: number): string {
    return this.orgCurrency.symbol() + Math.round(v).toLocaleString();
  }

  entryStatusTone(status: string): BadgeTone {
    return status === 'Posted' ? 'success' : 'warning';
  }

  async ngOnInit(): Promise<void> {
    const [accounts, entries] = await Promise.allSettled([
      this.financeService.getAccounts(),
      this.financeService.getJournalEntries(),
    ]);
    if (accounts.status === 'fulfilled') this.accounts.set(accounts.value);
    if (entries.status === 'fulfilled') this.journalEntries.set(entries.value);
    this.loading.set(false);
  }
}
