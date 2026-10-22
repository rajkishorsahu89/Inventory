import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import {
  AccountDto,
  BudgetDetailDto,
  BudgetSummaryDto,
  BudgetVarianceDto,
  BudgetVarianceLineDto,
  FinanceService,
  UpsertBudgetLineRequest,
} from './finance.service';

const MONTH_NAMES = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

const MONTH_OPTIONS: SelectOption[] = MONTH_NAMES.map((m, i) => ({ value: String(i + 1), label: m }));

const YEAR_OPTIONS: SelectOption[] = Array.from({ length: 6 }, (_, i) => {
  const y = new Date().getFullYear() - 1 + i;
  return { value: String(y), label: String(y) };
});

type Tab = 'list' | 'detail' | 'variance';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-finance-budget',
  standalone: true,
  imports: [
    DecimalPipe,
    FormsModule,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    ModalComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
    TableToolbarComponent, OrgCurrencyPipe],
  templateUrl: './finance-budget.component.html',
})
export class FinanceBudgetComponent implements OnInit {
  private readonly financeService = inject(FinanceService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly monthNames = MONTH_NAMES;
  readonly monthOptions = MONTH_OPTIONS;
  readonly yearOptions = YEAR_OPTIONS;
  readonly currentYear = new Date().getFullYear();

  // List
  budgets = signal<BudgetSummaryDto[]>([]);
  loadingList = signal(true);
  search = signal('');

  filteredBudgets = computed(() => {
    const term = this.search().toLowerCase();
    if (!term) return this.budgets();
    return this.budgets().filter((b) => b.name.toLowerCase().includes(term) || String(b.year).includes(term));
  });

  totalBudgeted = computed(() => this.budgets().reduce((s, b) => s + b.totalBudget, 0));

  // Create modal
  showCreateModal = signal(false);
  createSaving = signal(false);
  createError = signal('');
  createForm = { name: '', year: new Date().getFullYear() };
  createYearStr = signal(String(new Date().getFullYear()));
  get createYearValue(): string { return this.createYearStr(); }
  set createYearValue(v: string) { this.createYearStr.set(v); }

  // Detail view
  tab = signal<Tab>('list');
  selectedBudget = signal<BudgetDetailDto | null>(null);
  loadingDetail = signal(false);

  // Variance view
  variance = signal<BudgetVarianceDto | null>(null);
  loadingVariance = signal(false);
  varianceSearch = signal('');

  filteredVariance = computed(() => {
    const v = this.variance();
    if (!v) return [];
    const term = this.varianceSearch().toLowerCase();
    if (!term) return v.lines;
    return v.lines.filter((l) => l.accountName.toLowerCase().includes(term) || l.accountCode.toLowerCase().includes(term));
  });

  totalBudgetedVariance = computed(() => this.filteredVariance().reduce((s, l) => s + l.budgeted, 0));
  totalActual = computed(() => this.filteredVariance().reduce((s, l) => s + l.actual, 0));
  totalVariance = computed(() => this.filteredVariance().reduce((s, l) => s + l.variance, 0));

  // Line edit
  accounts = signal<AccountDto[]>([]);
  showLineModal = signal(false);
  lineSaving = signal(false);
  lineError = signal('');
  lineForm = { accountId: '', month: 1, amount: 0 };
  lineMonthStr = signal('1');
  get lineMonthValue(): string { return this.lineMonthStr(); }
  set lineMonthValue(v: string) { this.lineMonthStr.set(v); }

  accountOptions = computed<SelectOption[]>(() =>
    this.accounts().map((a) => ({ value: a.id, label: `${a.accountCode} — ${a.name}` }))
  );

  async ngOnInit(): Promise<void> {
    await this.refreshList();
    this.accounts.set(await this.financeService.getAccounts());
  }

  async refreshList(): Promise<void> {
    this.loadingList.set(true);
    try {
      this.budgets.set(await this.financeService.getBudgets());
    } finally {
      this.loadingList.set(false);
    }
  }

  async openDetail(budget: BudgetSummaryDto): Promise<void> {
    this.tab.set('detail');
    this.loadingDetail.set(true);
    try {
      this.selectedBudget.set(await this.financeService.getBudget(budget.id));
    } finally {
      this.loadingDetail.set(false);
    }
  }

  async openVariance(): Promise<void> {
    const budget = this.selectedBudget();
    if (!budget) return;
    this.tab.set('variance');
    this.loadingVariance.set(true);
    this.variance.set(null);
    try {
      this.variance.set(await this.financeService.getBudgetVariance(budget.id));
    } finally {
      this.loadingVariance.set(false);
    }
  }

  backToList(): void {
    this.tab.set('list');
    this.selectedBudget.set(null);
    this.variance.set(null);
  }

  openCreateModal(): void {
    this.createForm = { name: '', year: new Date().getFullYear() };
    this.createYearStr.set(String(new Date().getFullYear()));
    this.createError.set('');
    this.showCreateModal.set(true);
  }

  async submitCreate(): Promise<void> {
    if (!this.createForm.name.trim()) {
      this.createError.set('Budget name is required.');
      return;
    }
    this.createSaving.set(true);
    this.createError.set('');
    try {
      await this.financeService.createBudget({ name: this.createForm.name.trim(), year: Number(this.createYearStr()) });
      this.showCreateModal.set(false);
      await this.refreshList();
      this.toast.success('Budget created.');
    } catch {
      this.createError.set('Could not create budget.');
    } finally {
      this.createSaving.set(false);
    }
  }

  openLineModal(): void {
    this.lineForm = { accountId: this.accounts()[0]?.id ?? '', month: 1, amount: 0 };
    this.lineMonthStr.set('1');
    this.lineError.set('');
    this.showLineModal.set(true);
  }

  async submitLine(): Promise<void> {
    const budget = this.selectedBudget();
    if (!budget || !this.lineForm.accountId) {
      this.lineError.set('Please select an account.');
      return;
    }
    const account = this.accounts().find((a) => a.id === this.lineForm.accountId);
    if (!account) return;

    const req: UpsertBudgetLineRequest = {
      accountId: account.id,
      accountCode: account.accountCode,
      accountName: account.name,
      accountType: account.type,
      month: Number(this.lineMonthStr()),
      amount: this.lineForm.amount,
    };

    this.lineSaving.set(true);
    this.lineError.set('');
    try {
      await this.financeService.upsertBudgetLines(budget.id, [req]);
      this.showLineModal.set(false);
      this.selectedBudget.set(await this.financeService.getBudget(budget.id));
      await this.refreshList();
      this.toast.success('Budget line saved.');
    } catch {
      this.lineError.set('Could not save budget line.');
    } finally {
      this.lineSaving.set(false);
    }
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  varianceClass(v: number): string {
    if (v > 0) return 'text-success';
    if (v < 0) return 'text-danger';
    return 'text-fg-muted';
  }

  variancePct(line: BudgetVarianceLineDto): string {
    if (line.budgeted === 0) return '—';
    return ((line.variance / line.budgeted) * 100).toFixed(1) + '%';
  }
}
