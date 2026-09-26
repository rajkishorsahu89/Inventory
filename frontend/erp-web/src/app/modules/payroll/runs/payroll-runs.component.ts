import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { exportToCsv } from '../../../shared/utils/csv-export';
import { PayrollRunService, PayrollRunSummary } from './payroll-run.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'warning',
  Completed: 'success',
  Reversed: 'danger',
  Discarded: 'neutral',
};

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

type StatusFilter = 'All' | 'Draft' | 'Completed' | 'Reversed' | 'Discarded';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-payroll-runs',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent, TableToolbarComponent,
  ],
  templateUrl: './payroll-runs.component.html',
})
export class PayrollRunsComponent implements OnInit {
  private readonly payrollRunService = inject(PayrollRunService);

  runs = signal<PayrollRunSummary[]>([]);
  loading = signal(true);

  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Draft', label: 'Draft' },
    { value: 'Completed', label: 'Completed' },
    { value: 'Reversed', label: 'Reversed' },
    { value: 'Discarded', label: 'Discarded' },
  ];

  filteredRuns = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.runs().filter((r) => {
      if (status !== 'All' && r.status !== status) return false;
      if (!term) return true;
      const haystack = `${this.monthName(r.payPeriodMonth)} ${r.payPeriodYear}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  sort = signal<SortState | null>({ key: 'period', direction: 'desc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  sortedRuns = computed(() => {
    const state = this.sort();
    const list = [...this.filteredRuns()];
    if (!state) return list;

    const direction = state.direction === 'asc' ? 1 : -1;
    return list.sort((a, b) => {
      const left = this.sortValue(a, state.key);
      const right = this.sortValue(b, state.key);
      if (left < right) return -1 * direction;
      if (left > right) return 1 * direction;
      return 0;
    });
  });

  pagedRuns = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedRuns().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredRuns();
      this.page.set(1);
    });
  }

  private sortValue(run: PayrollRunSummary, key: string): string | number {
    switch (key) {
      case 'period':
        return run.payPeriodYear * 100 + run.payPeriodMonth;
      case 'employees':
        return run.employeeCount;
      case 'netPay':
        return run.totalNetPay;
      case 'runDate':
        return run.runDate;
      case 'status':
        return run.status;
      default:
        return '';
    }
  }

  onSort(state: SortState): void {
    this.sort.set(state);
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.runs.set(await this.payrollRunService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  exportCsv(): void {
    const rows = this.filteredRuns().map((r) => ({
      Period: `${this.monthName(r.payPeriodMonth)} ${r.payPeriodYear}`,
      Status: r.status,
      'Run date': r.runDate,
      'Employee count': r.employeeCount,
      'Total net pay': r.totalNetPay,
    }));
    exportToCsv(`payroll-runs-${new Date().toISOString().slice(0, 10)}.csv`, rows);
  }
}
