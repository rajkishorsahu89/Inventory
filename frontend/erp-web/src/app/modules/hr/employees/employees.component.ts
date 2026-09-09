import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { DialogComponent } from '../../../shared/components/dialog.component';
import { InputComponent } from '../../../shared/components/input.component';
import { Employee, EmployeeService } from './employee.service';

@Component({
  selector: 'app-employees',
  standalone: true,
  imports: [FormsModule, CardComponent, ButtonComponent, DialogComponent, InputComponent, BadgeComponent],
  templateUrl: './employees.component.html',
})
export class EmployeesComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly auth = inject(AuthService);

  employees = signal<Employee[]>([]);
  loading = signal(true);
  dialogOpen = signal(false);
  creating = signal(false);
  createError = signal('');
  linkingId = signal<string | null>(null);
  linkMessage = signal('');

  form = { firstName: '', lastName: '', email: '', dateOfJoining: '' };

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

  async createEmployee(): Promise<void> {
    this.creating.set(true);
    this.createError.set('');
    try {
      await this.employeeService.create(this.form);
      this.dialogOpen.set(false);
      this.form = { firstName: '', lastName: '', email: '', dateOfJoining: '' };
      await this.refresh();
    } catch {
      this.createError.set('Could not create employee — check the details and try again.');
    } finally {
      this.creating.set(false);
    }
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
