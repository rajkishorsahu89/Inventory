import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { AvatarComponent } from '../../../shared/components/avatar.component';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { HumanizeStatusPipe } from '../../../shared/pipes/humanize-status.pipe';
import { exportToCsv } from '../../../shared/utils/csv-export';
import { ToastService } from '../../../core/toast/toast.service';
import { OrgUser, UsersService } from '../../team/users.service';
import { Employee, EmployeeService, ImportRowError } from './employee.service';

type StatusFilter = 'All' | 'Active' | 'OnLeave' | 'Offboarded';
const PAGE_SIZE = 20;

@Component({
  selector: 'app-employees',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    AvatarComponent,
    CardComponent,
    ButtonComponent,
    BadgeComponent,
    EmptyStateComponent,
    HumanizeStatusPipe,
    IconComponent,
    PageHeaderComponent,
    PaginationComponent,
    SelectComponent,
    SkeletonComponent,
    SortableThComponent,
    StatCardComponent,
    TableToolbarComponent,
  ],
  templateUrl: './employees.component.html',
})
export class EmployeesComponent implements OnInit {
  protected readonly employeeService = inject(EmployeeService);
  private readonly usersService = inject(UsersService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);

  employees = signal<Employee[]>([]);
  loading = signal(true);

  linkingEmployee = signal<Employee | null>(null);
  linkingSaving = signal(false);
  orgUsers = signal<OrgUser[]>([]);
  orgUsersAvailable = signal(true);
  orgUsersLoaded = false;
  selectedUserId = signal('');

  importing = signal(false);
  importErrors = signal<ImportRowError[]>([]);

  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Active', label: 'Active' },
    { value: 'OnLeave', label: 'On leave' },
    { value: 'Offboarded', label: 'Offboarded' },
  ];

  totalCount = computed(() => this.employees().length);
  activeCount = computed(() => this.employees().filter((e) => e.status === 'Active').length);
  onLeaveCount = computed(() => this.employees().filter((e) => e.status === 'OnLeave').length);
  offboardedCount = computed(() => this.employees().filter((e) => e.status === 'Offboarded').length);
  linkedCount = computed(() => this.employees().filter((e) => !!e.userId).length);

  departmentBreakdown = computed(() => {
    const map = new Map<string, number>();
    for (const e of this.employees()) {
      if (e.status === 'Offboarded') continue;
      const dept = e.departmentName ?? 'Unassigned';
      map.set(dept, (map.get(dept) ?? 0) + 1);
    }
    const total = this.employees().filter((e) => e.status !== 'Offboarded').length || 1;
    return Array.from(map.entries())
      .sort((a, b) => b[1] - a[1])
      .slice(0, 6)
      .map(([name, count]) => ({ name, count, pct: Math.round((count / total) * 100) }));
  });

  recentHires = computed(() =>
    [...this.employees()]
      .filter((e) => e.status !== 'Offboarded')
      .sort((a, b) => b.dateOfJoining.localeCompare(a.dateOfJoining))
      .slice(0, 4),
  );

  filteredEmployees = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.employees().filter((e) => {
      if (status !== 'All' && e.status !== status) return false;
      if (!term) return true;
      const haystack = `${e.employeeCode} ${e.firstName} ${e.lastName} ${e.email} ${e.designationName ?? ''} ${e.departmentName ?? ''}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  sort = signal<SortState | null>({ key: 'name', direction: 'asc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  sortedEmployees = computed(() => {
    const state = this.sort();
    const list = [...this.filteredEmployees()];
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

  pagedEmployees = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedEmployees().slice(start, start + this.pageSize);
  });

  constructor() {
    // A new search term or status filter can easily leave `page` pointing
    // past the end of the now-smaller result set — snap back to page 1
    // whenever the filtered set changes, same as export always working off
    // the full filtered set regardless of which page you're looking at.
    effect(() => {
      this.filteredEmployees();
      this.page.set(1);
    });
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private sortValue(employee: Employee, key: string): string {
    switch (key) {
      case 'name':
        return `${employee.firstName} ${employee.lastName}`.toLowerCase();
      case 'designation':
        return (employee.designationName ?? '').toLowerCase();
      case 'joined':
        return employee.dateOfJoining;
      case 'status':
        return employee.status;
      default:
        return '';
    }
  }

  onSort(state: SortState): void {
    this.sort.set(state);
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.employees.set(await this.employeeService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  exportCsv(): void {
    const rows = this.filteredEmployees().map((e) => ({
      'Employee ID': e.employeeCode,
      'First name': e.firstName,
      'Last name': e.lastName,
      Email: e.email,
      Status: e.status,
      'Date of joining': e.dateOfJoining,
      Department: e.departmentName ?? '',
      Designation: e.designationName ?? '',
      Branch: e.branchName ?? '',
    }));
    exportToCsv(`employees-${new Date().toISOString().slice(0, 10)}.csv`, rows);
  }

  async onCsvSelected(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.importing.set(true);
    this.importErrors.set([]);
    try {
      const result = await this.employeeService.importCsv(file);
      this.importErrors.set(result.errors);
      if (result.successCount > 0) {
        this.toast.success(`Imported ${result.successCount} of ${result.totalRows} employees.`);
        await this.refresh();
      }
      if (result.errors.length > 0 && result.successCount === 0) {
        this.toast.error(`Could not import any rows — see the details below.`);
      } else if (result.errors.length > 0) {
        this.toast.info(`${result.errors.length} row(s) were skipped — see the details below.`);
      }
    } catch {
      this.toast.error('Could not import this file — check it is a valid CSV.');
    } finally {
      this.importing.set(false);
      input.value = '';
    }
  }

  userOptions = computed<SelectOption[]>(() =>
    this.orgUsers().map((u) => ({ value: u.id, label: `${u.firstName} ${u.lastName} (${u.email})` })),
  );

  linkedUserLabel(employee: Employee): string | null {
    if (!employee.userId) return null;
    const user = this.orgUsers().find((u) => u.id === employee.userId);
    return user ? `${user.firstName} ${user.lastName}` : 'Linked';
  }

  async openLinkModal(employee: Employee): Promise<void> {
    this.linkingEmployee.set(employee);
    this.selectedUserId.set(employee.userId ?? this.auth.userId() ?? '');

    if (this.orgUsersLoaded) return;
    try {
      this.orgUsers.set(await this.usersService.getAll());
      this.orgUsersLoaded = true;
    } catch {
      // Requires User.Manage — a caller without it still gets the "link to me"
      // fallback below rather than a broken, empty picker.
      this.orgUsersAvailable.set(false);
    }
  }

  closeLinkModal(): void {
    this.linkingEmployee.set(null);
  }

  async linkToMe(employee: Employee): Promise<void> {
    const userId = this.auth.userId();
    if (!userId) return;
    await this.linkUser(employee, userId);
  }

  async confirmLink(): Promise<void> {
    const employee = this.linkingEmployee();
    if (!employee || !this.selectedUserId()) return;
    await this.linkUser(employee, this.selectedUserId());
  }

  private async linkUser(employee: Employee, userId: string): Promise<void> {
    this.linkingSaving.set(true);
    try {
      await this.employeeService.linkUser(employee.id, userId);
      this.employees.update((list) => list.map((e) => (e.id === employee.id ? { ...e, userId } : e)));
      this.toast.success(`Linked ${employee.firstName} ${employee.lastName} to a login account.`);
      this.closeLinkModal();
    } catch {
      this.toast.error('Could not link this employee — that account may already be linked to someone else.');
    } finally {
      this.linkingSaving.set(false);
    }
  }
}
