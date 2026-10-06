import { NgTemplateOutlet } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AvatarComponent } from '../../../shared/components/avatar.component';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { exportToCsv } from '../../../shared/utils/csv-export';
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

function flattenTree(nodes: OrgNode[], managerName: string | null): Record<string, string>[] {
  return nodes.flatMap((node) => [
    {
      Name: `${node.employee.firstName} ${node.employee.lastName}`,
      Designation: node.employee.designationName ?? '',
      Department: node.employee.departmentName ?? '',
      'Reports To': managerName ?? '',
      'Direct Reports': String(node.children.length),
    },
    ...flattenTree(node.children, `${node.employee.firstName} ${node.employee.lastName}`),
  ]);
}

function treeDepth(nodes: OrgNode[]): number {
  if (nodes.length === 0) return 0;
  return 1 + Math.max(...nodes.map((n) => treeDepth(n.children)));
}

function collectParentIds(nodes: OrgNode[], into: string[]): void {
  for (const node of nodes) {
    if (node.children.length > 0) {
      into.push(node.employee.id);
      collectParentIds(node.children, into);
    }
  }
}

@Component({
  selector: 'app-org-chart',
  standalone: true,
  imports: [
    FormsModule, NgTemplateOutlet, RouterLink, AvatarComponent, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './org-chart.component.html',
})
export class OrgChartComponent implements OnInit {
  protected readonly employeeService = inject(EmployeeService);

  readonly breadcrumbs = [{ label: 'HR' }];

  loading = signal(true);
  employees = signal<Employee[]>([]);
  roots = computed(() => buildTree(this.employees()));

  activeCount = computed(() => this.employees().filter((e) => e.status !== 'Offboarded').length);
  levelsDeep = computed(() => treeDepth(this.roots()));
  departmentCount = computed(
    () => new Set(this.employees().filter((e) => e.status !== 'Offboarded').map((e) => e.departmentName).filter((d): d is string => !!d)).size,
  );

  private readonly allParentIds = computed(() => {
    const ids: string[] = [];
    collectParentIds(this.roots(), ids);
    return ids;
  });

  searchTerm = signal('');
  searching = computed(() => this.searchTerm().trim().length > 0);
  private readonly normalizedSearch = computed(() => this.searchTerm().trim().toLowerCase());

  collapsedIds = signal<Set<string>>(new Set());

  visibleRoots = computed(() => this.filterTree(this.roots()));
  matchCount = computed<number | null>(() => {
    if (!this.searching()) return null;
    return this.employees().filter((e) => e.status !== 'Offboarded' && this.employeeMatches(e)).length;
  });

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

  fullName(employee: Employee): string {
    return `${employee.firstName} ${employee.lastName}`;
  }

  isCollapsed(id: string): boolean {
    return !this.searching() && this.collapsedIds().has(id);
  }

  toggleCollapse(id: string): void {
    this.collapsedIds.update((set) => {
      const next = new Set(set);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  }

  expandAll(): void {
    this.collapsedIds.set(new Set());
  }

  collapseAll(): void {
    this.collapsedIds.set(new Set(this.allParentIds()));
  }

  isMatch(employee: Employee): boolean {
    return this.searching() && this.employeeMatches(employee);
  }

  private employeeMatches(employee: Employee): boolean {
    const term = this.normalizedSearch();
    if (!term) return false;
    return (
      this.fullName(employee).toLowerCase().includes(term) ||
      (employee.designationName?.toLowerCase().includes(term) ?? false) ||
      (employee.departmentName?.toLowerCase().includes(term) ?? false)
    );
  }

  // Keeps a node when it matches, or when any descendant does — so the path
  // down to a match stays visible for context instead of just the hit itself.
  private filterTree(nodes: OrgNode[]): OrgNode[] {
    if (!this.searching()) return nodes;

    const result: OrgNode[] = [];
    for (const node of nodes) {
      const filteredChildren = this.filterTree(node.children);
      if (this.employeeMatches(node.employee) || filteredChildren.length > 0) {
        result.push({ employee: node.employee, children: filteredChildren });
      }
    }
    return result;
  }

  exportCsv(): void {
    exportToCsv('Org-Chart.csv', flattenTree(this.roots(), null));
  }

  print(): void {
    window.print();
  }
}
