import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { InsurancePlanService, InsurancePlanType } from './insurance-plan.service';

const TYPE_OPTIONS: SelectOption[] = [
  { value: 'Health', label: 'Health' },
  { value: 'Life', label: 'Life' },
  { value: 'Accident', label: 'Accident' },
];

@Component({
  selector: 'app-insurance-plan-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './insurance-plan-form.component.html',
})
export class InsurancePlanFormComponent {
  private readonly planService = inject(InsurancePlanService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Insurance Plans', routerLink: '/payroll/insurance-plans' }, { label: 'New Plan' }];
  readonly typeOptions = TYPE_OPTIONS;

  saving = signal(false);
  error = signal('');

  form = { name: '', provider: '', type: 'Health', coverageAmount: 0, monthlyPremium: 0 };

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.planService.create({
        name: this.form.name.trim(),
        provider: this.form.provider.trim(),
        type: this.form.type as InsurancePlanType,
        coverageAmount: Number(this.form.coverageAmount),
        monthlyPremium: Number(this.form.monthlyPremium),
      });
      this.toast.success(`${this.form.name} added.`);
      await this.router.navigate(['/payroll/insurance-plans']);
    } catch {
      this.error.set('Could not add this plan — the name may already exist.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/payroll/insurance-plans']);
  }
}
