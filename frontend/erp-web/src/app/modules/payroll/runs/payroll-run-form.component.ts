import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { ToastService } from '../../../core/toast/toast.service';
import { PayrollRunService } from './payroll-run.service';

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

function currentPeriod() {
  const now = new Date();
  return { month: now.getMonth() + 1, year: now.getFullYear() };
}

@Component({
  selector: 'app-payroll-run-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent],
  templateUrl: './payroll-run-form.component.html',
})
export class PayrollRunFormComponent {
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Payroll Runs', routerLink: '/payroll/runs' }, { label: 'Run Payroll' }];

  running = signal(false);
  error = signal('');

  form = currentPeriod();

  async run(): Promise<void> {
    this.running.set(true);
    this.error.set('');
    try {
      const runId = await this.payrollRunService.run({ payPeriodMonth: Number(this.form.month), payPeriodYear: Number(this.form.year) });
      this.toast.success(`Payroll run started for ${this.monthName(Number(this.form.month))} ${this.form.year}.`);
      await this.router.navigate(['/payroll/runs', runId]);
    } catch {
      this.error.set('Could not run payroll — a run for this period may already exist, or no salary structures are set.');
    } finally {
      this.running.set(false);
    }
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  cancel(): void {
    this.router.navigate(['/payroll/runs']);
  }
}
