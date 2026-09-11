import { NgTemplateOutlet } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Employee, EmployeeService } from '../employees/employee.service';

export interface OrgNode {
  employee: Employee;
  children: OrgNode[];
}

function buildTree(employees: Employee[]): OrgNode[] {
  const active = employees.filter((e) => e.status !== 'Offboarded');
  const byId = new Map(active.map((e) => [e.id, e]));
  const childrenOf = new Map<string, Employee[]>();

  for (const employee of active) {
    // Treat a manager reference that doesn't resolve to an active employee
    // (offboarded, or missing) as a root too — otherwise that employee's whole
    // subtree would silently vanish from the chart.
    const managerId = employee.managerId && byId.has(employee.managerId) ? employee.managerId : null;
    const key = managerId ?? '__root__';
    const list = childrenOf.get(key) ?? [];
    list.push(employee);
    childrenOf.set(key, list);
  }

  const toNode = (employee: Employee): OrgNode => ({
    employee,
    children: (childrenOf.get(employee.id) ?? [])
      .sort((a, b) => a.firstName.localeCompare(b.firstName))
      .map(toNode),
  });

  return (childrenOf.get('__root__') ?? []).sort((a, b) => a.firstName.localeCompare(b.firstName)).map(toNode);
}

@Component({
  selector: 'app-org-chart',
  standalone: true,
  imports: [NgTemplateOutlet, RouterLink, CardComponent, EmptyStateComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './org-chart.component.html',
})
export class OrgChartComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);

  loading = signal(true);
  employees = signal<Employee[]>([]);
  roots = computed(() => buildTree(this.employees()));

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.employees.set(await this.employeeService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  initials(employee: Employee): string {
    return `${employee.firstName[0] ?? ''}${employee.lastName[0] ?? ''}`.toUpperCase();
  }
}
