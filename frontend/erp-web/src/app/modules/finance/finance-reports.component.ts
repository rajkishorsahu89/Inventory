import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { IconComponent } from '../../shared/components/icon.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { CardComponent } from '../../shared/components/card.component';
import { AccountDto, FinanceService, JournalEntryDto } from './finance.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

@Component({
  selector: 'app-finance-reports',
  standalone: true,
  imports: [
    BaseChartDirective,
    IconComponent,
    StatCardComponent,
    PageHeaderComponent,
    SkeletonComponent,
    CardComponent,
  ],
  templateUrl: './finance-reports.component.html',
})
export class FinanceReportsComponent implements OnInit {
  private readonly financeService = inject(FinanceService);
  readonly orgCurrency = inject(OrgCurrencyService);

  loading = signal(true);
  accounts = signal<AccountDto[]>([]);
  journalEntries = signal<JournalEntryDto[]>([]);

  activeTab = signal<'pl' | 'bs' | 'tb'>('pl');

  // ── Shared derived state ──────────────────────────────────────────────────

  postedEntries = computed(() => this.journalEntries().filter((e) => e.status === 'Posted'));

  private accountTypeMap = computed(() => {
    const map = new Map<string, string>();
    for (const account of this.accounts()) {
      map.set(account.id, account.type);
    }
    return map;
  });

  // ── P&L ──────────────────────────────────────────────────────────────────

  revenue = computed(() => {
    const typeMap = this.accountTypeMap();
    let total = 0;
    for (const entry of this.postedEntries()) {
      for (const line of entry.lines) {
        if (typeMap.get(line.accountId) === 'Revenue') {
          total += line.credit - line.debit;
        }
      }
    }
    return total;
  });

  expenses = computed(() => {
    const typeMap = this.accountTypeMap();
    let total = 0;
    for (const entry of this.postedEntries()) {
      for (const line of entry.lines) {
        if (typeMap.get(line.accountId) === 'Expense') {
          total += line.debit - line.credit;
        }
      }
    }
    return total;
  });

  netIncome = computed(() => this.revenue() - this.expenses());

  monthlyPLChartData = computed<ChartData<'bar'>>(() => {
    const now = new Date();
    const typeMap = this.accountTypeMap();
    const months: string[] = [];
    const revenueData: number[] = [];
    const expenseData: number[] = [];

    for (let i = 5; i >= 0; i--) {
      const d = new Date(now.getFullYear(), now.getMonth() - i, 1);
      months.push(d.toLocaleString('default', { month: 'short' }));

      let rev = 0;
      let exp = 0;
      const monthEntries = this.postedEntries().filter((e) => {
        const date = new Date(e.entryDate);
        return date.getFullYear() === d.getFullYear() && date.getMonth() === d.getMonth();
      });

      for (const entry of monthEntries) {
        for (const line of entry.lines) {
          const type = typeMap.get(line.accountId);
          if (type === 'Revenue') rev += line.credit - line.debit;
          if (type === 'Expense') exp += line.debit - line.credit;
        }
      }

      revenueData.push(Math.max(0, rev));
      expenseData.push(Math.max(0, exp));
    }

    return {
      labels: months,
      datasets: [
        {
          label: 'Revenue',
          data: revenueData,
          backgroundColor: '#16a34a',
          borderRadius: 6,
          maxBarThickness: 32,
        },
        {
          label: 'Expenses',
          data: expenseData,
          backgroundColor: '#d97706',
          borderRadius: 6,
          maxBarThickness: 32,
        },
      ],
    };
  });

  readonly plBarOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'top', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } },
      tooltip: {
        callbacks: { label: (ctx) => ` ${ctx.dataset.label}: ${this.orgCurrency.symbol()}${Number(ctx.parsed.y).toLocaleString('en-IN')}` },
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

  // ── Balance Sheet ─────────────────────────────────────────────────────────

  assetAccounts = computed(() => this.accounts().filter((a) => a.type === 'Asset'));
  liabilityAccounts = computed(() => this.accounts().filter((a) => a.type === 'Liability'));
  equityAccounts = computed(() => this.accounts().filter((a) => a.type === 'Equity'));

  totalAssets = computed(() => this.assetAccounts().reduce((s, a) => s + a.balance, 0));
  totalLiabilities = computed(() => this.liabilityAccounts().reduce((s, a) => s + a.balance, 0));
  totalEquity = computed(() => this.equityAccounts().reduce((s, a) => s + a.balance, 0));
  totalLiabilitiesAndEquity = computed(() => this.totalLiabilities() + this.totalEquity());

  isBalanced = computed(
    () => Math.abs(this.totalAssets() - this.totalLiabilitiesAndEquity()) < 0.01,
  );

  // ── Trial Balance ─────────────────────────────────────────────────────────

  trialBalance = computed(() => {
    const debitMap = new Map<string, number>();
    const creditMap = new Map<string, number>();
    for (const entry of this.postedEntries()) {
      for (const line of entry.lines) {
        debitMap.set(line.accountId, (debitMap.get(line.accountId) ?? 0) + line.debit);
        creditMap.set(line.accountId, (creditMap.get(line.accountId) ?? 0) + line.credit);
      }
    }
    return this.accounts()
      .map((a) => ({
        account: a,
        totalDebit: debitMap.get(a.id) ?? 0,
        totalCredit: creditMap.get(a.id) ?? 0,
      }))
      .filter((r) => r.totalDebit > 0 || r.totalCredit > 0 || r.account.balance !== 0);
  });

  trialBalanceTotalDebit = computed(() => this.trialBalance().reduce((s, r) => s + r.totalDebit, 0));
  trialBalanceTotalCredit = computed(() => this.trialBalance().reduce((s, r) => s + r.totalCredit, 0));

  // ── Helpers ───────────────────────────────────────────────────────────────

  formatAmount(v: number): string {
    return this.orgCurrency.symbol() + Math.round(v).toLocaleString();
  }

  netIncomeTone(): 'success' | 'warning' | 'primary' {
    return this.netIncome() >= 0 ? 'success' : 'warning';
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
