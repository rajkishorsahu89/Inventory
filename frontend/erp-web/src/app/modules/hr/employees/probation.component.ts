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

type ProbationFilter = 'all' | 'active' | 'overdue' | 'confirmed';

function daysUntil(dateStr: string): number {
  const target = new Date(dateStr);
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  return Math.ceil((target.getTime() - today.getTime()) / 86_400_000);
}

function probationStatus(emp: Employee): 'confirmed' | 'overdue' | 'active' | 'none' {
  if (emp.confirmedAt) return 'confirmed';
  if (!emp.probationEndDate) return 'none';
  return daysUntil(emp.probationEndDate) < 0 ? 'overdue' : 'active';
}

@Component({
  selector: 'app-probation',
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
  templateUrl: './probation.component.html',
})
export class ProbationComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  employees = signal<Employee[]>([]);
  search = signal('');
  statusFilter = signal<ProbationFilter>('all');

  settingProbationId = signal<string | null>(null);
  confirmingId = signal<string | null>(null);
  probationForm = { probationEndDate: '' };

  readonly STATUS_OPTIONS: SelectOption[] = [
    { value: 'all', label: 'All' },
    { value: 'overdue', label: 'Overdue' },
    { value: 'active', label: 'On probation' },
    { value: 'confirmed', label: 'Confirmed' },
  ];

  onProbation = computed(() =>
    this.employees().filter((e) => probationStatus(e) === 'active' || probationStatus(e) === 'overdue'),
  );

  overdue = computed(() => this.employees().filter((e) => probationStatus(e) === 'overdue'));

  endingIn30Days = computed(() =>
    this.employees().filter((e) => {
      if (!e.probationEndDate || e.confirmedAt) return false;
      const d = daysUntil(e.probationEndDate);
      return d >= 0 && d <= 30;
    }),
  );

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    const f = this.statusFilter();
    return this.employees()
      .filter((e) => {
        const status = probationStatus(e);
        if (f === 'active') return status === 'active';
        if (f === 'overdue') return status === 'overdue';
        if (f === 'confirmed') return status === 'confirmed';
        return status !== 'none';
      })
      .filter((e) =>
        !q ||
        `${e.firstName} ${e.lastName}`.toLowerCase().includes(q) ||
        (e.departmentName ?? '').toLowerCase().includes(q) ||
        (e.designationName ?? '').toLowerCase().includes(q),
      );
  });

  async ngOnInit(): Promise<void> {
    try {
      const all = await this.employeeService.getAll();
      this.employees.set(all.filter((e) => e.status === 'Active'));
    } finally {
      this.loading.set(false);
    }
  }

  statusOf(emp: Employee): 'confirmed' | 'overdue' | 'active' | 'none' {
    return probationStatus(emp);
  }

  statusTone(emp: Employee): BadgeTone {
    const s = probationStatus(emp);
    if (s === 'confirmed') return 'success';
    if (s === 'overdue') return 'danger';
    return 'warning';
  }

  statusLabel(emp: Employee): string {
    const s = probationStatus(emp);
    if (s === 'confirmed') return 'Confirmed';
    if (s === 'overdue') return 'Overdue';
    if (s === 'active') {
      const d = daysUntil(emp.probationEndDate!);
      return d === 0 ? 'Due today' : `${d}d left`;
    }
    return '—';
  }

  openSetProbation(emp: Employee): void {
    this.probationForm.probationEndDate = emp.probationEndDate ?? '';
    this.settingProbationId.set(emp.id);
  }

  async saveProbation(): Promise<void> {
    const id = this.settingProbationId();
    if (!id || !this.probationForm.probationEndDate) return;
    try {
      await this.employeeService.setProbation(id, this.probationForm.probationEndDate);
      const updated = await this.employeeService.getAll();
      this.employees.set(updated.filter((e) => e.status === 'Active'));
      this.settingProbationId.set(null);
      this.toast.success('Probation end date updated.');
    } catch {
      this.toast.error('Could not update probation.');
    }
  }

  async confirmEmployee(emp: Employee): Promise<void> {
    this.confirmingId.set(emp.id);
    try {
      await this.employeeService.confirmEmployee(emp.id);
      this.employees.update((list) =>
        list.map((e) =>
          e.id === emp.id ? { ...e, confirmedAt: new Date().toISOString() } : e,
        ),
      );
      this.toast.success(`${emp.firstName} ${emp.lastName} confirmed.`);
    } catch {
      this.toast.error('Could not confirm this employee.');
    } finally {
      this.confirmingId.set(null);
    }
  }
}
