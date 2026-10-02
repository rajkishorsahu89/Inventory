import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AvatarComponent } from '../../../shared/components/avatar.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService, OffboardingTaskEntry } from '../employees/employee.service';

@Component({
  selector: 'app-hr-offboarding',
  standalone: true,
  imports: [
    DatePipe, RouterLink, AvatarComponent, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './hr-offboarding.component.html',
})
export class HrOffboardingComponent implements OnInit {
  protected readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'HR' }];

  loading = signal(true);
  employees = signal<Employee[]>([]);
  search = signal('');

  expandedId = signal<string | null>(null);
  expandedTasks = signal<Record<string, OffboardingTaskEntry[]>>({});
  loadingDetail = signal<string | null>(null);
  togglingTaskId = signal<string | null>(null);

  readonly today = new Date();

  offboardedEmployees = computed(() => this.employees().filter((e) => e.status === 'Offboarded'));

  pendingExitCount = computed(() =>
    Object.values(this.expandedTasks()).reduce(
      (sum, tasks) => sum + tasks.filter((t) => t.status !== 'Completed').length,
      0,
    ),
  );

  filteredEmployees = computed(() => {
    const term = this.search().trim().toLowerCase();
    return this.offboardedEmployees()
      .filter((e) => {
        if (!term) return true;
        const name = `${e.firstName} ${e.lastName}`.toLowerCase();
        return name.includes(term) || (e.departmentName ?? '').toLowerCase().includes(term);
      })
      .sort((a, b) => b.firstName.localeCompare(a.firstName));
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
      const tasks = await this.employeeService.getOffboardingTasks(employee.id);
      this.expandedTasks.update((m) => ({ ...m, [employee.id]: tasks }));
    } finally {
      this.loadingDetail.set(null);
    }
  }

  async toggleTask(employee: Employee, task: OffboardingTaskEntry): Promise<void> {
    this.togglingTaskId.set(task.id);
    try {
      if (task.status === 'Completed') {
        await this.employeeService.reopenOffboardingTask(employee.id, task.id);
      } else {
        await this.employeeService.completeOffboardingTask(employee.id, task.id);
      }
      const updated = await this.employeeService.getOffboardingTasks(employee.id);
      this.expandedTasks.update((m) => ({ ...m, [employee.id]: updated }));
    } catch {
      this.toast.error('Could not update this task.');
    } finally {
      this.togglingTaskId.set(null);
    }
  }

  tasksFor(employeeId: string): OffboardingTaskEntry[] {
    return this.expandedTasks()[employeeId] ?? [];
  }

  completedCount(employeeId: string): number {
    return this.tasksFor(employeeId).filter((t) => t.status === 'Completed').length;
  }

  tenureLabel(employee: Employee): string {
    const days = Math.floor(
      (this.today.getTime() - new Date(employee.dateOfJoining).getTime()) / 86_400_000,
    );
    if (days >= 365) return `${Math.floor(days / 365)}y tenure`;
    if (days >= 30) return `${Math.floor(days / 30)}mo tenure`;
    return `${days}d tenure`;
  }
}
