import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { HumanizeStatusPipe } from '../../../shared/pipes/humanize-status.pipe';
import { exportToCsv } from '../../../shared/utils/csv-export';
import { Employee, EmployeeService } from './employee.service';

type StatusFilter = 'All' | 'Active' | 'OnLeave' | 'Offboarded';

@Component({
  selector: 'app-employees',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    CardComponent,
    ButtonComponent,
    BadgeComponent,
    EmptyStateComponent,
    HumanizeStatusPipe,
    IconComponent,
    PageHeaderComponent,
    SkeletonComponent,
    StatCardComponent,
  ],
  templateUrl: './employees.component.html',
})
export class EmployeesComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly auth = inject(AuthService);

  employees = signal<Employee[]>([]);
  loading = signal(true);
  linkingId = signal<string | null>(null);
  linkMessage = signal('');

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

  filteredEmployees = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.employees().filter((e) => {
      if (status !== 'All' && e.status !== status) return false;
      if (!term) return true;
      const haystack = `${e.firstName} ${e.lastName} ${e.email} ${e.designationName ?? ''} ${e.departmentName ?? ''}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  async ngOnInit(): Promise<void> {
    await this.refresh();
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

  initials(employee: Employee): string {
    return `${employee.firstName[0] ?? ''}${employee.lastName[0] ?? ''}`.toUpperCase();
  }

  async linkToMe(employee: Employee): Promise<void> {
    const userId = this.auth.userId();
    if (!userId) return;

    this.linkingId.set(employee.id);
    this.linkMessage.set('');
    try {
      await this.employeeService.linkUser(employee.id, userId);
      this.linkMessage.set(`Linked ${employee.firstName} ${employee.lastName} to your account — see My Workspace.`);
    } finally {
      this.linkingId.set(null);
    }
  }
}
