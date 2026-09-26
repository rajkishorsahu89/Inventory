import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { EsiProfile, EsiProfileService } from './esi-profile.service';

type StatusFilter = 'All' | 'Enrolled' | 'OptedOut';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-esi-profiles',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent, TableToolbarComponent,
  ],
  templateUrl: './esi-profiles.component.html',
})
export class EsiProfilesComponent implements OnInit {
  private readonly esiProfileService = inject(EsiProfileService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  profiles = signal<EsiProfile[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  optingOutId = signal<string | null>(null);

  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Enrolled', label: 'Enrolled' },
    { value: 'OptedOut', label: 'Opted out' },
  ];

  filteredProfiles = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.profiles().filter((p) => {
      if (status === 'Enrolled' && !p.esiApplicable) return false;
      if (status === 'OptedOut' && p.esiApplicable) return false;
      if (!term) return true;
      const haystack = `${this.employeeName(p.employeeId)} ${p.esiNumber}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  sort = signal<SortState | null>({ key: 'employee', direction: 'asc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  sortedProfiles = computed(() => {
    const state = this.sort();
    const list = [...this.filteredProfiles()];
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

  pagedProfiles = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedProfiles().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredProfiles();
      this.page.set(1);
    });
  }

  private sortValue(profile: EsiProfile, key: string): string | number {
    switch (key) {
      case 'employee':
        return this.employeeName(profile.employeeId).toLowerCase();
      case 'esiNumber':
        return profile.esiNumber;
      case 'effectiveFrom':
        return profile.effectiveFrom;
      case 'status':
        return profile.esiApplicable ? 'Enrolled' : 'OptedOut';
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
      const [profiles, employees] = await Promise.all([this.esiProfileService.getAll(), this.employeeService.getAll()]);
      this.profiles.set(profiles);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
    }
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  async optOut(profile: EsiProfile): Promise<void> {
    this.optingOutId.set(profile.id);
    try {
      await this.esiProfileService.optOut(profile.employeeId);
      this.toast.success(`${this.employeeName(profile.employeeId)} opted out of ESI.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not opt this employee out of ESI.');
    } finally {
      this.optingOutId.set(null);
    }
  }
}
