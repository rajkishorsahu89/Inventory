import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Employee, EmployeeService } from '../employees/employee.service';

@Component({
  selector: 'app-employee-directory',
  standalone: true,
  imports: [
    FormsModule, RouterLink,
    BadgeComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './employee-directory.component.html',
})
export class EmployeeDirectoryComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);

  loading = signal(true);
  employees = signal<Employee[]>([]);
  search = signal('');
  selectedDept = signal('');
  showAll = signal(false);

  readonly departments = computed(() => {
    const depts = new Set(
      this.employees()
        .filter((e) => e.status === 'Active')
        .map((e) => e.departmentName ?? 'Unassigned'),
    );
    return ['', ...([...depts].sort())];
  });

  readonly filtered = computed(() => {
    const q = this.search().toLowerCase();
    const dept = this.selectedDept();
    const active = !this.showAll();
    return this.employees().filter((e) => {
      if (active && e.status !== 'Active') return false;
      if (dept && (e.departmentName ?? 'Unassigned') !== dept) return false;
      if (q) {
        const name = `${e.firstName} ${e.lastName}`.toLowerCase();
        return (
          name.includes(q) ||
          e.email.toLowerCase().includes(q) ||
          e.employeeCode.toLowerCase().includes(q) ||
          (e.designationName ?? '').toLowerCase().includes(q) ||
          (e.departmentName ?? '').toLowerCase().includes(q)
        );
      }
      return true;
    });
  });

  readonly activeCount = computed(() => this.employees().filter((e) => e.status === 'Active').length);

  initials(emp: Employee): string {
    return `${emp.firstName[0]}${emp.lastName[0]}`.toUpperCase();
  }

  colorClass(emp: Employee): string {
    const colors = [
      'bg-primary/10 text-primary',
      'bg-accent/10 text-accent',
      'bg-success/10 text-success',
      'bg-warning/10 text-warning',
    ];
    let hash = 0;
    for (const c of emp.id) hash = (hash * 31 + c.charCodeAt(0)) & 0xffffff;
    return colors[Math.abs(hash) % colors.length];
  }

  async ngOnInit(): Promise<void> {
    const emps = await this.employeeService.getAll();
    emps.sort((a, b) => `${a.firstName} ${a.lastName}`.localeCompare(`${b.firstName} ${b.lastName}`));
    this.employees.set(emps);
    this.loading.set(false);
  }
}
