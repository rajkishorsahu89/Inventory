import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { PayrollRunService, PayrollSimulationItem } from '../runs/payroll-run.service';

type Step = 1 | 2 | 3 | 4;

const MONTH_OPTIONS: SelectOption[] = [
  { value: '1', label: 'January' }, { value: '2', label: 'February' },
  { value: '3', label: 'March' }, { value: '4', label: 'April' },
  { value: '5', label: 'May' }, { value: '6', label: 'June' },
  { value: '7', label: 'July' }, { value: '8', label: 'August' },
  { value: '9', label: 'September' }, { value: '10', label: 'October' },
  { value: '11', label: 'November' }, { value: '12', label: 'December' },
];

@Component({
  selector: 'app-final-settlement',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, InputComponent, PageHeaderComponent,
    SelectComponent, SkeletonComponent,
  ],
  templateUrl: './final-settlement.component.html',
})
export class FinalSettlementComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Payroll' }, { label: 'Final Settlement' }];
  readonly MONTH_OPTIONS = MONTH_OPTIONS;

  step = signal<Step>(1);
  loading = signal(true);
  previewing = signal(false);
  running = signal(false);

  employees = signal<Employee[]>([]);
  selectedEmployeeId = signal('');
  month = signal(String(new Date().getMonth() + 1));
  year = signal(String(new Date().getFullYear()));
  asOfDate = signal('');
  reason = signal('');

  simulation = signal<PayrollSimulationItem[]>([]);

  selectedEmployee = computed(() =>
    this.employees().find((e) => e.id === this.selectedEmployeeId())
  );

  simItem = computed(() => this.simulation()[0] ?? null);

  get employeeOptions(): SelectOption[] {
    return this.employees()
      .filter((e) => e.status === 'OnNoticePeriod' || e.status === 'Terminated')
      .map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName} (${e.employeeCode})` }));
  }

  get yearOptions(): SelectOption[] {
    const y = new Date().getFullYear();
    return [y - 1, y, y + 1].map((n) => ({ value: String(n), label: String(n) }));
  }

  async ngOnInit(): Promise<void> {
    const all = await this.employeeService.getAll();
    this.employees.set(all);
    const firstEligible = all.find((e) => e.status === 'OnNoticePeriod' || e.status === 'Terminated');
    if (firstEligible) this.selectedEmployeeId.set(firstEligible.id);
    this.loading.set(false);
  }

  goStep(s: Step): void {
    this.step.set(s);
  }

  async preview(): Promise<void> {
    this.previewing.set(true);
    try {
      const items = await this.payrollRunService.simulate(
        Number(this.month()), Number(this.year()), 'FinalSettlement', [this.selectedEmployeeId()]
      );
      this.simulation.set(items);
      this.step.set(3);
    } catch {
      this.toast.error('Could not load simulation. Ensure a salary structure is configured.');
    } finally {
      this.previewing.set(false);
    }
  }

  async run(): Promise<void> {
    this.running.set(true);
    try {
      const id = await this.payrollRunService.run({
        payPeriodMonth: Number(this.month()),
        payPeriodYear: Number(this.year()),
        runType: 'FinalSettlement',
        reason: this.reason().trim() || null,
        employeeIds: [this.selectedEmployeeId()],
        asOfDate: this.asOfDate() || null,
      });
      this.toast.success('Final settlement payroll run created.');
      await this.router.navigate(['/payroll/runs', id]);
    } catch {
      this.toast.error('Could not create payroll run.');
    } finally {
      this.running.set(false);
    }
  }
}
