import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { DatePipe } from '@angular/common';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { AiSummarizeButtonComponent } from '../../shared/components/ai-summarize-button.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { CardComponent } from '../../shared/components/card.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { AccountDto, FinanceService, JournalEntryDto } from './finance.service';
import { SalesService, CustomerInvoice } from '../sales/sales.service';
import { PurchasingService, SupplierInvoice } from '../purchasing/purchasing.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-finance-reports',
  standalone: true,
  imports: [
    BaseChartDirective,
    DatePipe,
    AiReportPanelComponent, AiSummarizeButtonComponent, ButtonComponent,
    IconComponent,
    StatCardComponent,
    PageHeaderComponent,
    SkeletonComponent,
    CardComponent,
    BadgeComponent,
    OrgCurrencyPipe,
  ],
  templateUrl: './finance-reports.component.html',
})
export class FinanceReportsComponent implements OnInit {
  private readonly financeService = inject(FinanceService);
  private readonly salesService = inject(SalesService);
  private readonly purchasingService = inject(PurchasingService);
  readonly orgCurrency = inject(OrgCurrencyService);

  private readonly aiFeature = inject(AiFeatureService);
  readonly aiEnabled = computed(() => this.aiFeature.isModuleEnabled('finance'));
  showAiPanel = signal(false);

  loading = signal(true);
  accounts = signal<AccountDto[]>([]);
  journalEntries = signal<JournalEntryDto[]>([]);
  invoices = signal<CustomerInvoice[]>([]);
  supplierInvoices = signal<SupplierInvoice[]>([]);

  activeTab = signal<'pl' | 'bs' | 'tb' | 'ar' | 'ap' | 'cf'>('pl');

  // ── P&L period filter ─────────────────────────────────────────────────────

  readonly currentYear = new Date().getFullYear();

  plYear = signal(this.currentYear);
  plMonth = signal(0); // 0 = full year

  plYearOptions = Array.from({ length: 5 }, (_, i) => this.currentYear - i).map(y => ({ value: y, label: String(y) }));
  plMonthOptions = [
    { value: 0, label: 'Full year' },
    { value: 1, label: 'January' }, { value: 2, label: 'February' }, { value: 3, label: 'March' },
    { value: 4, label: 'April' }, { value: 5, label: 'May' }, { value: 6, label: 'June' },
    { value: 7, label: 'July' }, { value: 8, label: 'August' }, { value: 9, label: 'September' },
    { value: 10, label: 'October' }, { value: 11, label: 'November' }, { value: 12, label: 'December' },
  ];

  // ── Shared derived state ──────────────────────────────────────────────────

  postedEntries = computed(() => this.journalEntries().filter((e) => e.status === 'Posted'));

  plEntries = computed(() => {
    const year = this.plYear();
    const month = this.plMonth();
    return this.postedEntries().filter(e => {
      const d = new Date(e.entryDate);
      if (d.getFullYear() !== year) return false;
      if (month !== 0 && (d.getMonth() + 1) !== month) return false;
      return true;
    });
  });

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
    for (const entry of this.plEntries()) {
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
    for (const entry of this.plEntries()) {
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
    const year = this.plYear();
    const typeMap = this.accountTypeMap();
    const months: string[] = [];
    const revenueData: number[] = [];
    const expenseData: number[] = [];

    const monthCount = this.plMonth() === 0 ? 12 : 1;
    const startMonth = this.plMonth() === 0 ? 0 : this.plMonth() - 1;

    for (let m = startMonth; m < startMonth + monthCount; m++) {
      const d = new Date(year, m, 1);
      months.push(d.toLocaleString('default', { month: 'short' }));

      let rev = 0;
      let exp = 0;
      const monthEntries = this.postedEntries().filter((e) => {
        const date = new Date(e.entryDate);
        return date.getFullYear() === year && date.getMonth() === m;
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

  // ── AR Aging ──────────────────────────────────────────────────────────────

  arAging = computed(() => {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const open = this.invoices().filter(i => i.status !== 'Paid');

    const buckets = {
      current: { label: 'Current', invoices: [] as CustomerInvoice[], total: 0 },
      b1_30:   { label: '1–30 days', invoices: [] as CustomerInvoice[], total: 0 },
      b31_60:  { label: '31–60 days', invoices: [] as CustomerInvoice[], total: 0 },
      b61_90:  { label: '61–90 days', invoices: [] as CustomerInvoice[], total: 0 },
      b90plus: { label: '90+ days', invoices: [] as CustomerInvoice[], total: 0 },
    };

    for (const inv of open) {
      const outstanding = inv.totalAmount - inv.amountPaid;
      if (!inv.dueDate) {
        buckets.current.invoices.push(inv); buckets.current.total += outstanding; continue;
      }
      const due = new Date(inv.dueDate); due.setHours(0, 0, 0, 0);
      const days = Math.floor((today.getTime() - due.getTime()) / 86400000);
      if (days <= 0) { buckets.current.invoices.push(inv); buckets.current.total += outstanding; }
      else if (days <= 30) { buckets.b1_30.invoices.push(inv); buckets.b1_30.total += outstanding; }
      else if (days <= 60) { buckets.b31_60.invoices.push(inv); buckets.b31_60.total += outstanding; }
      else if (days <= 90) { buckets.b61_90.invoices.push(inv); buckets.b61_90.total += outstanding; }
      else { buckets.b90plus.invoices.push(inv); buckets.b90plus.total += outstanding; }
    }

    return Object.values(buckets);
  });

  arTotalOutstanding = computed(() => this.arAging().reduce((s, b) => s + b.total, 0));

  arBucketTone(label: string): BadgeTone {
    if (label === 'Current') return 'success';
    if (label === '1–30 days') return 'warning';
    return 'danger';
  }

  // ── AP Aging ──────────────────────────────────────────────────────────────

  apAging = computed(() => {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const open = this.supplierInvoices().filter(i => i.status !== 'Paid');

    const buckets = {
      current: { label: 'Current', invoices: [] as SupplierInvoice[], total: 0 },
      b1_30:   { label: '1–30 days', invoices: [] as SupplierInvoice[], total: 0 },
      b31_60:  { label: '31–60 days', invoices: [] as SupplierInvoice[], total: 0 },
      b61_90:  { label: '61–90 days', invoices: [] as SupplierInvoice[], total: 0 },
      b90plus: { label: '90+ days', invoices: [] as SupplierInvoice[], total: 0 },
    };

    for (const inv of open) {
      const outstanding = inv.totalAmount - inv.amountPaid;
      if (!inv.dueDate) {
        buckets.current.invoices.push(inv); buckets.current.total += outstanding; continue;
      }
      const due = new Date(inv.dueDate); due.setHours(0, 0, 0, 0);
      const days = Math.floor((today.getTime() - due.getTime()) / 86400000);
      if (days <= 0) { buckets.current.invoices.push(inv); buckets.current.total += outstanding; }
      else if (days <= 30) { buckets.b1_30.invoices.push(inv); buckets.b1_30.total += outstanding; }
      else if (days <= 60) { buckets.b31_60.invoices.push(inv); buckets.b31_60.total += outstanding; }
      else if (days <= 90) { buckets.b61_90.invoices.push(inv); buckets.b61_90.total += outstanding; }
      else { buckets.b90plus.invoices.push(inv); buckets.b90plus.total += outstanding; }
    }

    return Object.values(buckets);
  });

  apTotalOutstanding = computed(() => this.apAging().reduce((s, b) => s + b.total, 0));

  apBucketTone(label: string): BadgeTone {
    if (label === 'Current') return 'success';
    if (label === '1–30 days') return 'warning';
    return 'danger';
  }

  // ── Cash Flow (indirect method approximation) ─────────────────────────────

  cfOperating = computed(() => {
    const typeMap = this.accountTypeMap();
    let net = 0;
    for (const entry of this.plEntries()) {
      for (const line of entry.lines) {
        const t = typeMap.get(line.accountId);
        if (t === 'Revenue') net += line.credit - line.debit;
        if (t === 'Expense') net -= line.debit - line.credit;
      }
    }
    return net;
  });

  cfInvesting = computed(() => {
    const typeMap = this.accountTypeMap();
    let net = 0;
    for (const entry of this.plEntries()) {
      for (const line of entry.lines) {
        if (typeMap.get(line.accountId) === 'Asset') {
          net += line.credit - line.debit;
        }
      }
    }
    return net;
  });

  cfFinancing = computed(() => {
    const typeMap = this.accountTypeMap();
    let net = 0;
    for (const entry of this.plEntries()) {
      for (const line of entry.lines) {
        const t = typeMap.get(line.accountId);
        if (t === 'Liability' || t === 'Equity') {
          net += line.credit - line.debit;
        }
      }
    }
    return net;
  });

  cfNetChange = computed(() => this.cfOperating() + this.cfInvesting() + this.cfFinancing());

  cfStatTone(v: number): 'success' | 'warning' { return v >= 0 ? 'success' : 'warning'; }
  cfTone(v: number): BadgeTone { return v >= 0 ? 'success' : 'danger'; }

  readonly Math = Math;

  readonly aiContext = computed(() => ({
    year: this.plYear(),
    revenue: Math.round(this.revenue()),
    expenses: Math.round(this.expenses()),
    netIncome: Math.round(this.netIncome()),
    profitMargin: this.revenue() === 0 ? 0 : Math.round((this.netIncome() / this.revenue()) * 100),
    totalAssets: Math.round(this.totalAssets()),
    totalLiabilities: Math.round(this.totalLiabilities()),
    totalEquity: Math.round(this.totalEquity()),
    arOutstanding: Math.round(this.arTotalOutstanding()),
    apOutstanding: Math.round(this.apTotalOutstanding()),
    cfOperating: Math.round(this.cfOperating()),
    cfInvesting: Math.round(this.cfInvesting()),
    cfFinancing: Math.round(this.cfFinancing()),
    cfNetChange: Math.round(this.cfNetChange()),
  }));

  // ── Helpers ───────────────────────────────────────────────────────────────

  formatAmount(v: number): string {
    return this.orgCurrency.symbol() + Math.round(v).toLocaleString();
  }

  netIncomeTone(): 'success' | 'warning' | 'primary' {
    return this.netIncome() >= 0 ? 'success' : 'warning';
  }

  async ngOnInit(): Promise<void> {
    const [accounts, entries, invoices, supplierInvoices] = await Promise.allSettled([
      this.financeService.getAccounts(),
      this.financeService.getJournalEntries(),
      this.salesService.getInvoices(),
      this.purchasingService.getInvoices(),
    ]);
    if (accounts.status === 'fulfilled') this.accounts.set(accounts.value);
    if (entries.status === 'fulfilled') this.journalEntries.set(entries.value);
    if (invoices.status === 'fulfilled') this.invoices.set(invoices.value);
    if (supplierInvoices.status === 'fulfilled') this.supplierInvoices.set(supplierInvoices.value);
    this.loading.set(false);
  }
}
