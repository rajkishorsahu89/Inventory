import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { AttendanceAdminService, AttendanceRecordAdmin } from '../attendance/attendance-admin.service';
import { LeaveAdminService, LeaveBalance, LeaveRequestAdmin } from '../leave/leave-admin.service';
import { PfProfile, PfProfileService } from '../../payroll/benefits/pf-profile.service';
import { SalaryStructure, SalaryStructureService } from '../../payroll/salary-structures/salary-structure.service';
import { Employee, EmployeeService } from './employee.service';

const LEAVE_STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

@Component({
  selector: 'app-employee-detail',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './employee-detail.component.html',
})
export class EmployeeDetailComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly attendanceAdminService = inject(AttendanceAdminService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly salaryStructureService = inject(SalaryStructureService);
  private readonly pfProfileService = inject(PfProfileService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly employeeId = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  offboarding = signal(false);

  employee = signal<Employee | null>(null);
  manager = signal<Employee | null>(null);
  attendance = signal<AttendanceRecordAdmin[]>([]);
  leave = signal<LeaveRequestAdmin[]>([]);
  balance = signal<LeaveBalance[]>([]);
  salaryStructure = signal<SalaryStructure | null>(null);
  pfProfile = signal<PfProfile | null>(null);

  async ngOnInit(): Promise<void> {
    const [employee, attendance, leave, balance, salaryStructure, pfProfile] = await Promise.all([
      this.employeeService.getById(this.employeeId),
      this.attendanceAdminService.getForEmployee(this.employeeId),
      this.leaveAdminService.getForEmployee(this.employeeId),
      this.leaveAdminService.getBalance(this.employeeId),
      this.salaryStructureService.getByEmployeeId(this.employeeId),
      this.pfProfileService.getByEmployeeId(this.employeeId),
    ]);

    this.employee.set(employee);
    this.attendance.set(attendance.slice(0, 10));
    this.leave.set(leave.slice(0, 10));
    this.balance.set(balance);
    this.salaryStructure.set(salaryStructure);
    this.pfProfile.set(pfProfile);

    if (employee.managerId) {
      this.manager.set(await this.employeeService.getById(employee.managerId));
    }

    this.loading.set(false);
  }

  async offboard(): Promise<void> {
    const employee = this.employee();
    if (!employee) return;

    this.offboarding.set(true);
    try {
      await this.employeeService.offboard(employee.id);
      this.toast.success(`${employee.firstName} ${employee.lastName} has been offboarded.`);
      this.employee.set({ ...employee, status: 'Offboarded' });
    } catch {
      this.toast.error('Could not offboard this employee.');
    } finally {
      this.offboarding.set(false);
    }
  }

  initials(employee: Employee): string {
    return `${employee.firstName[0] ?? ''}${employee.lastName[0] ?? ''}`.toUpperCase();
  }

  leaveStatusTone(status: string): BadgeTone {
    return LEAVE_STATUS_TONES[status] ?? 'neutral';
  }
}
