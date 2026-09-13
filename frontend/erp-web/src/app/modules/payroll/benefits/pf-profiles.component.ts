import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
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
  private readonly toast = inject(ToastService);

  profiles = signal<PfProfile[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  optingOutId = signal<string | null>(null);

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

  async optOut(profile: PfProfile): Promise<void> {
    this.optingOutId.set(profile.id);
    try {
      await this.pfProfileService.optOut(profile.employeeId);
      this.toast.success(`${this.employeeName(profile.employeeId)} opted out of PF.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not opt this employee out of PF.');
    } finally {
      this.optingOutId.set(null);
    }
  }
}
