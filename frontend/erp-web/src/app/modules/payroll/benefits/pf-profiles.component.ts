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
import { PfProfile, PfProfileService, UpdatePfProfileRequest } from './pf-profile.service';

type StatusFilter = 'All' | 'Enrolled' | 'OptedOut';

const PAGE_SIZE = 20;

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-pf-profiles',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, ComboboxComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, PaginationComponent, SelectComponent, SkeletonComponent,
    SortableThComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './pf-profiles.component.html',
})
export class PfProfilesComponent implements OnInit {
  private readonly pfProfileService = inject(PfProfileService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  profiles = signal<PfProfile[]>([]);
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
      if (status === 'Enrolled' && !p.pfApplicable) return false;
      if (status === 'OptedOut' && p.pfApplicable) return false;
      if (!term) return true;
      const haystack = `${this.employeeName(p.employeeId)} ${p.uan}`.toLowerCase();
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

  enrolledCount = computed(() => this.profiles().filter((p) => p.pfApplicable).length);
  optedOutCount = computed(() => this.profiles().filter((p) => !p.pfApplicable).length);

  // Edit modal
  editingProfile = signal<PfProfile | null>(null);
  editForm: UpdatePfProfileRequest = { uan: '', pensionApplicable: true, voluntaryPfPercentage: 0, effectiveFrom: today() };
  editSaving = signal(false);
  editError = signal('');

  // Opt-out confirmation modal
  optOutTarget = signal<PfProfile | null>(null);
  optOutSaving = signal(false);

  // Add modal
  addingProfile = signal(false);
  addForm = { employeeId: '', uan: '', pensionApplicable: true, voluntaryPfPercentage: 0, effectiveFrom: today() };
  addSaving = signal(false);
  addError = signal('');

  constructor() {
    effect(() => {
      this.filteredProfiles();
      this.page.set(1);
    });
  }

  private sortValue(profile: PfProfile, key: string): string | number {
    switch (key) {
      case 'employee': return this.employeeName(profile.employeeId).toLowerCase();
      case 'uan': return profile.uan;
      case 'effectiveFrom': return profile.effectiveFrom;
      case 'status': return profile.pfApplicable ? 'Enrolled' : 'OptedOut';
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
      const [profiles, employees] = await Promise.all([this.pfProfileService.getAll(), this.employeeService.getAll()]);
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

  startEdit(profile: PfProfile): void {
    this.editForm = {
      uan: profile.uan,
      pensionApplicable: profile.pensionApplicable,
      voluntaryPfPercentage: profile.voluntaryPfPercentage,
      effectiveFrom: profile.effectiveFrom,
    };
    this.editError.set('');
    this.editingProfile.set(profile);
  }

  cancelEdit(): void {
    this.editingProfile.set(null);
  }

  async confirmEdit(): Promise<void> {
    const profile = this.editingProfile();
    if (!profile || !this.editForm.uan.trim()) {
      this.editError.set('UAN is required.');
      return;
    }
    this.editSaving.set(true);
    this.editError.set('');
    try {
      await this.pfProfileService.update(profile.employeeId, {
        uan: this.editForm.uan.trim(),
        pensionApplicable: this.editForm.pensionApplicable,
        voluntaryPfPercentage: Number(this.editForm.voluntaryPfPercentage),
        effectiveFrom: this.editForm.effectiveFrom,
      });
      this.toast.success('PF profile updated.');
      this.editingProfile.set(null);
      await this.refresh();
    } catch {
      this.editError.set('Could not update this profile — try again.');
    } finally {
      this.editSaving.set(false);
    }
  }

  startAdd(): void {
    this.addForm = { employeeId: this.employeeOptions()[0]?.value ?? '', uan: '', pensionApplicable: true, voluntaryPfPercentage: 0, effectiveFrom: today() };
    this.addError.set('');
    this.addingProfile.set(true);
  }

  cancelAdd(): void {
    this.addingProfile.set(false);
  }

  async confirmAdd(): Promise<void> {
    if (!this.addForm.employeeId || !this.addForm.uan.trim()) {
      this.addError.set('Choose an employee and enter a UAN.');
      return;
    }
    this.addSaving.set(true);
    this.addError.set('');
    try {
      await this.pfProfileService.enrol({
        employeeId: this.addForm.employeeId,
        uan: this.addForm.uan.trim(),
        pensionApplicable: this.addForm.pensionApplicable,
        voluntaryPfPercentage: Number(this.addForm.voluntaryPfPercentage),
        effectiveFrom: this.addForm.effectiveFrom,
      });
      this.toast.success(`${this.employeeName(this.addForm.employeeId)} enrolled in PF.`);
      this.addingProfile.set(false);
      await this.refresh();
    } catch {
      this.addError.set('Could not enrol this employee — check the UAN and try again.');
    } finally {
      this.addSaving.set(false);
    }
  }

  optOut(profile: PfProfile): void {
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
      await this.pfProfileService.optOut(profile.employeeId);
      this.toast.success(`${this.employeeName(profile.employeeId)} opted out of PF.`);
      this.optOutTarget.set(null);
      await this.refresh();
    } catch {
      this.toast.error('Could not opt this employee out of PF.');
    } finally {
      this.optOutSaving.set(false);
      this.optingOutId.set(null);
    }
  }
}
