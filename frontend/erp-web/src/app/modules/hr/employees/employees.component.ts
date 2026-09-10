import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Employee, EmployeeService } from './employee.service';

@Component({
  selector: 'app-employees',
  standalone: true,
  imports: [RouterLink, CardComponent, ButtonComponent, BadgeComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './employees.component.html',
})
export class EmployeesComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly auth = inject(AuthService);

  employees = signal<Employee[]>([]);
  loading = signal(true);
  linkingId = signal<string | null>(null);
  linkMessage = signal('');

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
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

  async linkToMe(employee: Employee): Promise<void> {
    const userId = this.auth.userId();
    if (!userId) return;

    this.linkingId.set(employee.id);
    this.linkMessage.set('');
    try {
      await this.employeeService.linkUser(employee.id, userId);
      this.linkMessage.set(`Linked ${employee.firstName} ${employee.lastName} to your account — see My Workspace.`);
    } finally {
      this.linkingId.set(null);
    }
  }
}
