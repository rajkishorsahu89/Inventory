import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { ComboboxComponent, ComboboxOption } from '../../../shared/components/combobox.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { EsiProfile, EsiProfileService, UpdateEsiProfileRequest } from './esi-profile.service';

type StatusFilter = 'All' | 'Enrolled' | 'OptedOut';

const PAGE_SIZE = 20;

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-esi-profiles',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, ComboboxComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, PaginationComponent, SelectComponent, SkeletonComponent,
    SortableThComponent, StatCardComponent, TableToolbarComponent,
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

  employeeOptions = computed<ComboboxOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}`, sublabel: e.employeeCode }))
  );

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

  enrolledCount = computed(() => this.profiles().filter((p) => p.esiApplicable).length);
  optedOutCount = computed(() => this.profiles().filter((p) => !p.esiApplicable).length);

  // Edit modal
  editingProfile = signal<EsiProfile | null>(null);
  editForm: UpdateEsiProfileRequest = { esiNumber: '', effectiveFrom: today() };
  editSaving = signal(false);
  editError = signal('');

  // Opt-out confirmation modal
  optOutTarget = signal<EsiProfile | null>(null);
  optOutSaving = signal(false);

  // Add modal
  addingProfile = signal(false);
  addForm = { employeeId: '', esiNumber: '', effectiveFrom: today() };
  addSaving = signal(false);
  addError = signal('');

  constructor() {
    effect(() => {
      this.filteredProfiles();
      this.page.set(1);
    });
  }

  private sortValue(profile: EsiProfile, key: string): string | number {
    switch (key) {
      case 'employee': return this.employeeName(profile.employeeId).toLowerCase();
      case 'esiNumber': return profile.esiNumber;
      case 'effectiveFrom': return profile.effectiveFrom;
      case 'status': return profile.esiApplicable ? 'Enrolled' : 'OptedOut';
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

  startEdit(profile: EsiProfile): void {
    this.editForm = { esiNumber: profile.esiNumber, effectiveFrom: profile.effectiveFrom };
    this.editError.set('');
    this.editingProfile.set(profile);
  }

  cancelEdit(): void {
    this.editingProfile.set(null);
  }

  async confirmEdit(): Promise<void> {
    const profile = this.editingProfile();
    if (!profile || !this.editForm.esiNumber.trim()) {
      this.editError.set('ESI number is required.');
      return;
    }
    this.editSaving.set(true);
    this.editError.set('');
    try {
      await this.esiProfileService.update(profile.employeeId, {
        esiNumber: this.editForm.esiNumber.trim(),
        effectiveFrom: this.editForm.effectiveFrom,
      });
      this.toast.success('ESI profile updated.');
      this.editingProfile.set(null);
      await this.refresh();
    } catch {
      this.editError.set('Could not update this profile — try again.');
    } finally {
      this.editSaving.set(false);
    }
  }

  startAdd(): void {
    this.addForm = { employeeId: this.employeeOptions()[0]?.value ?? '', esiNumber: '', effectiveFrom: today() };
    this.addError.set('');
    this.addingProfile.set(true);
  }

  cancelAdd(): void {
    this.addingProfile.set(false);
  }

  async confirmAdd(): Promise<void> {
    if (!this.addForm.employeeId || !this.addForm.esiNumber.trim()) {
      this.addError.set('Choose an employee and enter an ESI number.');
      return;
    }
    this.addSaving.set(true);
    this.addError.set('');
    try {
      await this.esiProfileService.enrol({
        employeeId: this.addForm.employeeId,
        esiNumber: this.addForm.esiNumber.trim(),
        effectiveFrom: this.addForm.effectiveFrom,
      });
      this.toast.success(`${this.employeeName(this.addForm.employeeId)} enrolled in ESI.`);
      this.addingProfile.set(false);
      await this.refresh();
    } catch {
      this.addError.set('Could not enrol this employee — check the ESI number and try again.');
    } finally {
      this.addSaving.set(false);
    }
  }

  optOut(profile: EsiProfile): void {
    this.optOutTarget.set(profile);
  }

  cancelOptOut(): void {
    this.optOutTarget.set(null);
  }

  async confirmOptOut(): Promise<void> {
    const profile = this.optOutTarget();
    if (!profile) return;
    this.optOutSaving.set(true);
    this.optingOutId.set(profile.id);
    try {
      await this.esiProfileService.optOut(profile.employeeId);
      this.toast.success(`${this.employeeName(profile.employeeId)} opted out of ESI.`);
      this.optOutTarget.set(null);
      await this.refresh();
    } catch {
      this.toast.error('Could not opt this employee out of ESI.');
    } finally {
      this.optOutSaving.set(false);
      this.optingOutId.set(null);
    }
  }
}
