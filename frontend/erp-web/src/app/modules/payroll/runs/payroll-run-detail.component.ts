import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { PayrollRunDetail, PayrollRunService } from './payroll-run.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'warning',
  Completed: 'success',
};

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

@Component({
  selector: 'app-payroll-run-detail',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, BadgeComponent, CardComponent, IconComponent, SkeletonComponent],
  templateUrl: './payroll-run-detail.component.html',
})
export class PayrollRunDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly employeeService = inject(EmployeeService);

  run = signal<PayrollRunDetail | null>(null);
  employees = signal<Employee[]>([]);
  loading = signal(true);

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id')!;
    const [run, employees] = await Promise.all([this.payrollRunService.getById(id), this.employeeService.getAll()]);
    this.run.set(run);
    this.employees.set(employees);
    this.loading.set(false);
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
