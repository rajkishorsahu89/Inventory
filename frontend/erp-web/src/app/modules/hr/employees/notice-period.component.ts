import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from './employee.service';

type NoticeFilter = 'all' | 'active' | 'ending_soon';

function daysUntilLwd(emp: Employee): number | null {
  if (!emp.lastWorkingDay) return null;
  const target = new Date(emp.lastWorkingDay);
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  return Math.ceil((target.getTime() - today.getTime()) / 86_400_000);
}

function isOnNotice(emp: Employee): boolean {
  return emp.resignationDate != null && emp.lastWorkingDay != null;
}

@Component({
  selector: 'app-notice-period',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
    TableToolbarComponent,
  ],
  templateUrl: './notice-period.component.html',
})
export class NoticePeriodComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  employees = signal<Employee[]>([]);
  search = signal('');
  filter = signal<NoticeFilter>('all');

  editingId = signal<string | null>(null);
  cancellingId = signal<string | null>(null);
  cancelConfirmEmp = signal<Employee | null>(null);

  showEmpPicker = signal(false);
  empSearch = signal('');
  selectedEmployeeId = signal('');

  form = { resignationDate: '', noticePeriodDays: 30 };

  readonly FILTER_OPTIONS: SelectOption[] = [
    { value: 'all', label: 'All on notice' },
    { value: 'ending_soon', label: 'Ending in 14 days' },
  ];

  readonly onNotice = computed(() => this.employees().filter(isOnNotice));

  readonly endingSoon = computed(() =>
    this.onNotice().filter((e) => {
      const d = daysUntilLwd(e);
      return d !== null && d >= 0 && d <= 14;
    }),
  );

  readonly filtered = computed(() => {
    const q = this.search().toLowerCase();
    const f = this.filter();
    return this.employees()
      .filter((e) => {
        if (f === 'ending_soon') {
          const d = daysUntilLwd(e);
          return isOnNotice(e) && d !== null && d >= 0 && d <= 14;
        }
        // 'all' shows only on-notice employees (the other rows are not useful here)
        return isOnNotice(e);
      })
      .filter(
        (e) =>
          !q ||
          `${e.firstName} ${e.lastName}`.toLowerCase().includes(q) ||
          (e.departmentName ?? '').toLowerCase().includes(q),
      );
  });

  // All active employees not yet on notice — shown when adding a new resignation
  readonly availableToAdd = computed(() => this.employees().filter((e) => !isOnNotice(e)));

  readonly selectedEmployee = computed(() =>
    this.availableToAdd().find((e) => e.id === this.selectedEmployeeId()) ?? null,
  );

  readonly filteredAvailable = computed(() => {
    const q = this.empSearch().toLowerCase().trim();
    if (!q) return this.availableToAdd();
    return this.availableToAdd().filter((e) =>
      `${e.firstName} ${e.lastName}`.toLowerCase().includes(q) ||
      (e.designationName ?? '').toLowerCase().includes(q),
    );
  });

  get availableOptions(): SelectOption[] {
    return this.availableToAdd().map((e) => ({
      value: e.id,
      label: `${e.firstName} ${e.lastName}${e.designationName ? ' — ' + e.designationName : ''}`,
    }));
  }

  selectEmployee(emp: Employee): void {
    this.selectedEmployeeId.set(emp.id);
    this.showEmpPicker.set(false);
  }

  clearEmployee(): void {
    this.selectedEmployeeId.set('');
    this.empSearch.set('');
  }

  async ngOnInit(): Promise<void> {
    try {
      const all = await this.employeeService.getAll();
      this.employees.set(all.filter((e) => e.status === 'Active' || e.status === 'OnNoticePeriod'));
    } finally {
      this.loading.set(false);
    }
  }

  daysLeft(emp: Employee): number | null {
    return daysUntilLwd(emp);
  }

  statusTone(emp: Employee): BadgeTone {
    const d = daysUntilLwd(emp);
    if (d === null) return 'neutral';
    if (d < 0) return 'neutral';
    if (d <= 7) return 'danger';
    if (d <= 14) return 'warning';
    return 'primary';
  }

  statusLabel(emp: Employee): string {
    const d = daysUntilLwd(emp);
    if (d === null) return '—';
    if (d < 0) return 'LWD passed';
    if (d === 0) return 'Last day today';
    return `${d}d remaining`;
  }

  openEdit(emp: Employee): void {
    this.selectedEmployeeId.set(emp.id);
    this.form.resignationDate = emp.resignationDate ?? '';
    this.form.noticePeriodDays = emp.noticePeriodDays ?? 30;
    this.editingId.set(emp.id);
  }

  async saveNotice(): Promise<void> {
    const isNew = this.editingId() === '__new__';
    const id = isNew ? this.selectedEmployeeId() : this.editingId();
    if (!id || !this.form.resignationDate) return;
    try {
      await this.employeeService.startNoticePeriod(id, this.form.resignationDate, this.form.noticePeriodDays);
      const updated = await this.employeeService.getAll();
      this.employees.set(updated.filter((e) => e.status === 'Active' || e.status === 'OnNoticePeriod'));
      this.editingId.set(null);
      this.showEmpPicker.set(false);
      this.toast.success('Notice period updated.');
    } catch {
      this.toast.error('Could not update notice period.');
    }
  }

  async cancelNotice(emp: Employee): Promise<void> {
    this.cancellingId.set(emp.id);
    try {
      await this.employeeService.cancelNoticePeriod(emp.id);
      this.employees.update((list) =>
        list.map((e) =>
          e.id === emp.id ? { ...e, resignationDate: null, noticePeriodDays: null, lastWorkingDay: null } : e,
        ),
      );
      this.toast.success(`Notice period for ${emp.firstName} ${emp.lastName} cancelled.`);
    } catch {
      this.toast.error('Could not cancel notice period.');
    } finally {
      this.cancellingId.set(null);
    }
  }
}
