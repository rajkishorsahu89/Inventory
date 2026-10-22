import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { TextareaComponent } from '../../../shared/components/textarea.component';
import { exportToCsv } from '../../../shared/utils/csv-export';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { PayrollRunService, PayrollRunSummary } from './payroll-run.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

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

function currentPeriod() {
  const now = new Date();
  return { month: now.getMonth() + 1, year: now.getFullYear() };
}

@Component({
  selector: 'app-payroll-runs',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent,
    StatCardComponent, TableToolbarComponent, TextareaComponent,
    OrgCurrencyPipe],
  templateUrl: './payroll-runs.component.html',
})
export class PayrollRunsComponent implements OnInit {
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly employeeService = inject(EmployeeService);
  private readonly router = inject(Router);

  runs = signal<PayrollRunSummary[]>([]);
  loading = signal(true);

  completedCount = computed(() => this.runs().filter((r) => r.status === 'Completed').length);
  draftCount = computed(() => this.runs().filter((r) => r.status === 'Draft').length);
  totalNetPayCompleted = computed(() =>
    this.runs().filter((r) => r.status === 'Completed').reduce((sum, r) => sum + r.totalNetPay, 0),
  );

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

  // Run payroll modal
  addingRun = signal(false);
  runFormEmployees = signal<Employee[]>([]);
  runLoadingEmployees = signal(false);
  runForm = { ...currentPeriod(), offCycle: false, reason: '' };
  selectedRunEmployeeIds = signal<string[]>([]);
  running = signal(false);
  runError = signal('');

  constructor() {
    effect(() => {
      this.filteredRuns();
      this.page.set(1);
    });
  }

  private sortValue(run: PayrollRunSummary, key: string): string | number {
    switch (key) {
      case 'period': return run.payPeriodYear * 100 + run.payPeriodMonth;
      case 'employees': return run.employeeCount;
      case 'netPay': return run.totalNetPay;
      case 'runDate': return run.runDate;
      case 'status': return run.status;
      default: return '';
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

  async startRunPayroll(): Promise<void> {
    this.runForm = { ...currentPeriod(), offCycle: false, reason: '' };
    this.selectedRunEmployeeIds.set([]);
    this.runError.set('');
    this.addingRun.set(true);
    if (this.runFormEmployees().length === 0) {
      this.runLoadingEmployees.set(true);
      try {
        this.runFormEmployees.set(await this.employeeService.getAll());
      } finally {
        this.runLoadingEmployees.set(false);
      }
    }
  }

  cancelRunPayroll(): void {
    this.addingRun.set(false);
  }

  toggleRunEmployee(id: string): void {
    const current = this.selectedRunEmployeeIds();
    if (current.includes(id)) {
      this.selectedRunEmployeeIds.set(current.filter((i) => i !== id));
    } else {
      this.selectedRunEmployeeIds.set([...current, id]);
    }
  }

  isRunEmployeeSelected(id: string): boolean {
    return this.selectedRunEmployeeIds().includes(id);
  }

  async confirmRun(): Promise<void> {
    this.running.set(true);
    this.runError.set('');
    try {
      const selected = this.selectedRunEmployeeIds();
      const runId = await this.payrollRunService.run({
        payPeriodMonth: Number(this.runForm.month),
        payPeriodYear: Number(this.runForm.year),
        runType: this.runForm.offCycle ? 'OffCycle' : 'Regular',
        reason: this.runForm.offCycle ? this.runForm.reason.trim() || null : null,
        employeeIds: this.runForm.offCycle && selected.length > 0 ? selected : null,
      });
      this.addingRun.set(false);
      await this.router.navigate(['/payroll/runs', runId]);
    } catch {
      this.runError.set('Could not run payroll — a run for this period may already exist, or no salary structures are set.');
    } finally {
      this.running.set(false);
    }
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  employeeDisplayName(employee: Employee): string {
    return `${employee.firstName} ${employee.lastName}`;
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
