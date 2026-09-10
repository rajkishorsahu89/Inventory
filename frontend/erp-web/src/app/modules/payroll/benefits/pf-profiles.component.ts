import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { PfProfile, PfProfileService } from './pf-profile.service';

@Component({
  selector: 'app-pf-profiles',
  standalone: true,
  imports: [DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './pf-profiles.component.html',
})
export class PfProfilesComponent implements OnInit {
  private readonly pfProfileService = inject(PfProfileService);
  private readonly employeeService = inject(EmployeeService);

  profiles = signal<PfProfile[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [profiles, employees] = await Promise.all([this.pfProfileService.getAll(), this.employeeService.getAll()]);
      this.profiles.set(profiles);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
    }
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }
}
