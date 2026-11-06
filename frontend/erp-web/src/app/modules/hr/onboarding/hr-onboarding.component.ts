import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { SalaryStructure, SalaryStructureService } from '../../payroll/salary-structures/salary-structure.service';
import { Employee, EmployeeService, OnboardingTaskEntry } from '../employees/employee.service';

type PeriodFilter = '30' | '60' | '90' | 'all';

const PERIOD_OPTIONS: { value: PeriodFilter; label: string }[] = [
  { value: '30', label: 'Last 30 days' },
  { value: '60', label: 'Last 60 days' },
  { value: '90', label: 'Last 90 days' },
  { value: 'all', label: 'All time' },
];

@Component({
  selector: 'app-hr-onboarding',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './hr-onboarding.component.html',
})
export class HrOnboardingComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly salaryStructureService = inject(SalaryStructureService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'HR' }];
  readonly periodOptions = PERIOD_OPTIONS;

  loading = signal(true);
  employees = signal<Employee[]>([]);
  search = signal('');
  periodFilter = signal<PeriodFilter>('90');

  expandedId = signal<string | null>(null);
  expandedTasks = signal<Record<string, OnboardingTaskEntry[]>>({});
  expandedSalary = signal<Record<string, SalaryStructure | null>>({});
  loadingDetail = signal<string | null>(null);
  togglingTaskId = signal<string | null>(null);

  addingTaskForId = signal<string | null>(null);
  addTaskForm = { title: '', category: 'General', dueDate: '' };
  addTaskSaving = signal(false);
  deletingTaskId = signal<string | null>(null);

  readonly today = new Date();

  newThisMonth = computed(() => {
    const start = new Date(this.today.getFullYear(), this.today.getMonth(), 1);
    return this.employees().filter((e) => e.status === 'Active' && new Date(e.dateOfJoining) >= start).length;
  });

  recentHires = computed(() => {
    const cutoff = new Date(this.today);
    cutoff.setDate(cutoff.getDate() - 90);
    return this.employees().filter((e) => e.status === 'Active' && new Date(e.dateOfJoining) >= cutoff).length;
  });

  filteredEmployees = computed(() => {
    const term = this.search().trim().toLowerCase();
    const period = this.periodFilter();
    const cutoff = new Date(this.today);
    if (period !== 'all') cutoff.setDate(cutoff.getDate() - Number(period));

    return this.employees()
      .filter((e) => {
        if (e.status !== 'Active' && e.status !== 'Probation') return false;
        if (period !== 'all' && new Date(e.dateOfJoining) < cutoff) return false;
        if (term) {
          const name = `${e.firstName} ${e.lastName}`.toLowerCase();
          return name.includes(term) || (e.departmentName ?? '').toLowerCase().includes(term);
        }
        return true;
      })
      .sort((a, b) => new Date(b.dateOfJoining).getTime() - new Date(a.dateOfJoining).getTime());
  });

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.employees.set(await this.employeeService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  async toggleExpand(employee: Employee): Promise<void> {
    if (this.expandedId() === employee.id) {
      this.expandedId.set(null);
      return;
    }
    this.expandedId.set(employee.id);
    if (this.expandedTasks()[employee.id] !== undefined) return;

    this.loadingDetail.set(employee.id);
    try {
      const [tasks, salary] = await Promise.all([
        this.employeeService.getOnboardingTasks(employee.id),
        this.salaryStructureService.getByEmployeeId(employee.id),
      ]);
      this.expandedTasks.update((m) => ({ ...m, [employee.id]: tasks }));
      this.expandedSalary.update((m) => ({ ...m, [employee.id]: salary }));
    } finally {
      this.loadingDetail.set(null);
    }
  }

  async toggleTask(employee: Employee, task: OnboardingTaskEntry): Promise<void> {
    this.togglingTaskId.set(task.id);
    try {
      if (task.status === 'Completed') {
        await this.employeeService.reopenOnboardingTask(employee.id, task.id);
      } else {
        await this.employeeService.completeOnboardingTask(employee.id, task.id);
      }
      const updated = await this.employeeService.getOnboardingTasks(employee.id);
      this.expandedTasks.update((m) => ({ ...m, [employee.id]: updated }));
    } catch {
      this.toast.error('Could not update this task.');
    } finally {
      this.togglingTaskId.set(null);
    }
  }

  startAddTask(employeeId: string): void {
    this.addTaskForm = { title: '', category: 'General', dueDate: '' };
    this.addingTaskForId.set(employeeId);
  }

  cancelAddTask(): void {
    this.addingTaskForId.set(null);
  }

  async submitAddTask(employee: Employee): Promise<void> {
    const title = this.addTaskForm.title.trim();
    if (!title) return;
    this.addTaskSaving.set(true);
    try {
      await this.employeeService.createOnboardingTask(employee.id, {
        title,
        category: this.addTaskForm.category || 'General',
        dueDate: this.addTaskForm.dueDate || null,
      });
      const updated = await this.employeeService.getOnboardingTasks(employee.id);
      this.expandedTasks.update((m) => ({ ...m, [employee.id]: updated }));
      this.addingTaskForId.set(null);
    } catch {
      this.toast.error('Could not add task.');
    } finally {
      this.addTaskSaving.set(false);
    }
  }

  async deleteTask(employee: Employee, task: OnboardingTaskEntry): Promise<void> {
    this.deletingTaskId.set(task.id);
    try {
      await this.employeeService.deleteOnboardingTask(employee.id, task.id);
      const updated = await this.employeeService.getOnboardingTasks(employee.id);
      this.expandedTasks.update((m) => ({ ...m, [employee.id]: updated }));
    } catch {
      this.toast.error('Could not delete task.');
    } finally {
      this.deletingTaskId.set(null);
    }
  }

  tasksFor(employeeId: string): OnboardingTaskEntry[] {
    return this.expandedTasks()[employeeId] ?? [];
  }

  salaryFor(employeeId: string): SalaryStructure | null | undefined {
    return this.expandedSalary()[employeeId];
  }

  completedCount(employeeId: string): number {
    return this.tasksFor(employeeId).filter((t) => t.status === 'Completed').length;
  }

  activeCount = computed(() => this.employees().filter((e) => e.status === 'Active').length);
  probationCount = computed(() => this.employees().filter((e) => e.status === 'Probation').length);

  topDepartments = computed(() => {
    const map = new Map<string, number>();
    for (const e of this.filteredEmployees()) {
      const dept = e.departmentName ?? 'Unassigned';
      map.set(dept, (map.get(dept) ?? 0) + 1);
    }
    return [...map.entries()].sort((a, b) => b[1] - a[1]).slice(0, 5);
  });

  totalExpandedTasks = computed(() =>
    Object.values(this.expandedTasks()).reduce((s, t) => s + t.length, 0),
  );

  totalCompletedTasks = computed(() =>
    Object.values(this.expandedTasks()).reduce(
      (s, t) => s + t.filter((x) => x.status === 'Completed').length,
      0,
    ),
  );

  daysSinceJoining(employee: Employee): number {
    return Math.floor((this.today.getTime() - new Date(employee.dateOfJoining).getTime()) / 86_400_000);
  }
}
