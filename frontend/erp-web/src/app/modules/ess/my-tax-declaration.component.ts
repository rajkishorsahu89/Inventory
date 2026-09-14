import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { Employee } from '../hr/employees/employee.service';
import { currentFinancialYearStartYear, financialYearDisplay } from '../payroll/tax-slabs/tax-slab.service';
import { EmployeeTaxDeclaration, EssService } from './ess.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Submitted: 'warning',
  Verified: 'success',
  Rejected: 'danger',
};

@Component({
  selector: 'app-my-tax-declaration',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './my-tax-declaration.component.html',
})
export class MyTaxDeclarationComponent implements OnInit {
  private readonly ess = inject(EssService);

  readonly financialYearStartYear = currentFinancialYearStartYear();
  readonly financialYearLabel = `FY ${financialYearDisplay(this.financialYearStartYear)}`;

  loading = signal(true);
  profile = signal<Employee | null>(null);
  declarationAvailable = signal(true);
  declaration = signal<EmployeeTaxDeclaration | null>(null);

  submitting = signal(false);
  formError = signal('');
  form = { rentPaidAnnual: 0, isMetroCity: false };

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
    } catch {
      this.profile.set(null);
    }

    if (this.profile()) {
      try {
        const existing = await this.ess.getMyTaxDeclaration(this.financialYearStartYear);
        this.declaration.set(existing);
        if (existing) {
          this.form = { rentPaidAnnual: existing.rentPaidAnnual, isMetroCity: existing.isMetroCity };
        }
      } catch {
        this.declarationAvailable.set(false);
      }
    }

    this.loading.set(false);
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') return err.error.error;
    return null;
  }

  async submit(): Promise<void> {
    this.formError.set('');
    if (this.form.rentPaidAnnual < 0) {
      this.formError.set('Rent paid cannot be negative.');
      return;
    }

    this.submitting.set(true);
    try {
      await this.ess.submitTaxDeclaration({
        financialYearStartYear: this.financialYearStartYear,
        rentPaidAnnual: this.form.rentPaidAnnual,
        isMetroCity: this.form.isMetroCity,
      });
      this.declaration.set(await this.ess.getMyTaxDeclaration(this.financialYearStartYear));
    } catch (err) {
      this.formError.set(this.extractErrorMessage(err) ?? 'Could not submit this declaration.');
    } finally {
      this.submitting.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
