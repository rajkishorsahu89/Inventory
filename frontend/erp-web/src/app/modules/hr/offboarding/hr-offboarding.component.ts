import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { Employee, EmployeeService } from '../employees/employee.service';

@Component({
  selector: 'app-hr-offboarding',
  standalone: true,
  imports: [
    DatePipe, RouterLink, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './hr-offboarding.component.html',
})
export class HrOffboardingComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);

  readonly breadcrumbs = [{ label: 'HR' }];

  loading = signal(true);
  employees = signal<Employee[]>([]);
  search = signal('');

  readonly today = new Date();

  offboardedEmployees = computed(() => this.employees().filter((e) => e.status === 'Offboarded'));

  offboardedThisYear = computed(() => {
    const start = new Date(this.today.getFullYear(), 0, 1);
    return this.offboardedEmployees().filter((e) => new Date(e.dateOfJoining) >= start).length;
  });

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

  tenureLabel(employee: Employee): string {
    const days = Math.floor(
      (this.today.getTime() - new Date(employee.dateOfJoining).getTime()) / 86_400_000,
    );
    if (days >= 365) return `${Math.floor(days / 365)}y tenure`;
    if (days >= 30) return `${Math.floor(days / 30)}mo tenure`;
    return `${days}d tenure`;
  }
}
