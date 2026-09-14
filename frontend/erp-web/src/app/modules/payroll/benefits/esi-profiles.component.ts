import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { EsiProfile, EsiProfileService } from './esi-profile.service';

type StatusFilter = 'All' | 'Enrolled' | 'OptedOut';

@Component({
  selector: 'app-esi-profiles',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './esi-profiles.component.html',
})
export class EsiProfilesComponent implements OnInit {
  private readonly esiProfileService = inject(EsiProfileService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  profiles = signal<EsiProfile[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  optingOutId = signal<string | null>(null);

  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Enrolled', label: 'Enrolled' },
    { value: 'OptedOut', label: 'Opted out' },
  ];

  filteredProfiles = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.profiles().filter((p) => {
      if (status === 'Enrolled' && !p.esiApplicable) return false;
      if (status === 'OptedOut' && p.esiApplicable) return false;
      if (!term) return true;
      const haystack = `${this.employeeName(p.employeeId)} ${p.esiNumber}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [profiles, employees] = await Promise.all([this.esiProfileService.getAll(), this.employeeService.getAll()]);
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

  async optOut(profile: EsiProfile): Promise<void> {
    this.optingOutId.set(profile.id);
    try {
      await this.esiProfileService.optOut(profile.employeeId);
      this.toast.success(`${this.employeeName(profile.employeeId)} opted out of ESI.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not opt this employee out of ESI.');
    } finally {
      this.optingOutId.set(null);
    }
  }
}
