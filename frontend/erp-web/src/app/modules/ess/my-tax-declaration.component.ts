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
import { EmployeeTaxDeclaration, EssService, PriorEmployerIncome, TaxRegime } from './ess.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Submitted: 'warning',
  Verified: 'success',
  Rejected: 'danger',
};

function emptyForm() {
  return {
    rentPaidAnnual: 0,
    isMetroCity: false,
    section80CAmount: 0,
    section80DSelfAndFamily: 0,
    section80DParents: 0,
    regime: 'Old' as TaxRegime,
  };
}

function emptyEntryForm() {
  return { employerName: '', incomeEarned: 0, taxDeducted: 0 };
}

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
  form = emptyForm();

  entriesAvailable = signal(true);
  entries = signal<PriorEmployerIncome[]>([]);
  showEntryForm = signal(false);
  submittingEntry = signal(false);
  entryFormError = signal('');
  amendingEntryId = signal<string | null>(null);
  entryForm = emptyEntryForm();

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
          this.form = {
            rentPaidAnnual: existing.rentPaidAnnual,
            isMetroCity: existing.isMetroCity,
            section80CAmount: existing.section80CAmount,
            section80DSelfAndFamily: existing.section80DSelfAndFamily,
            section80DParents: existing.section80DParents,
            regime: existing.regime,
          };
        }
      } catch {
        this.declarationAvailable.set(false);
      }

      try {
        this.entries.set(await this.ess.getMyPriorEmployerIncomes(this.financialYearStartYear));
      } catch {
        this.entriesAvailable.set(false);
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
    if (this.form.section80CAmount > 150000) {
      this.formError.set('Section 80C cannot exceed 1,50,000.');
      return;
    }
    if (this.form.section80DSelfAndFamily > 25000) {
      this.formError.set('Section 80D (self and family) cannot exceed 25,000.');
      return;
    }
    if (this.form.section80DParents > 50000) {
      this.formError.set('Section 80D (parents) cannot exceed 50,000.');
      return;
    }

    this.submitting.set(true);
    try {
      await this.ess.submitTaxDeclaration({
        financialYearStartYear: this.financialYearStartYear,
        rentPaidAnnual: this.form.rentPaidAnnual,
        isMetroCity: this.form.isMetroCity,
        section80CAmount: this.form.section80CAmount,
        section80DSelfAndFamily: this.form.section80DSelfAndFamily,
        section80DParents: this.form.section80DParents,
        regime: this.form.regime,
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

  startAddEntry(): void {
    this.entryForm = emptyEntryForm();
    this.amendingEntryId.set(null);
    this.entryFormError.set('');
    this.showEntryForm.set(true);
  }

  startAmendEntry(entry: PriorEmployerIncome): void {
    this.entryForm = { employerName: entry.employerName, incomeEarned: entry.incomeEarned, taxDeducted: entry.taxDeducted };
    this.amendingEntryId.set(entry.id);
    this.entryFormError.set('');
    this.showEntryForm.set(true);
  }

  async submitEntryForm(): Promise<void> {
    this.entryFormError.set('');
    if (!this.entryForm.employerName.trim()) {
      this.entryFormError.set("Enter the prior employer's name.");
      return;
    }
    if (this.entryForm.taxDeducted > this.entryForm.incomeEarned) {
      this.entryFormError.set('Tax deducted cannot exceed income earned.');
      return;
    }

    this.submittingEntry.set(true);
    try {
      const amendingId = this.amendingEntryId();
      if (amendingId) {
        await this.ess.amendPriorEmployerIncome(amendingId, {
          employerName: this.entryForm.employerName.trim(),
          incomeEarned: this.entryForm.incomeEarned,
          taxDeducted: this.entryForm.taxDeducted,
        });
      } else {
        await this.ess.submitPriorEmployerIncome({
          financialYearStartYear: this.financialYearStartYear,
          employerName: this.entryForm.employerName.trim(),
          incomeEarned: this.entryForm.incomeEarned,
          taxDeducted: this.entryForm.taxDeducted,
        });
      }
      this.entries.set(await this.ess.getMyPriorEmployerIncomes(this.financialYearStartYear));
      this.showEntryForm.set(false);
    } catch (err) {
      this.entryFormError.set(this.extractErrorMessage(err) ?? 'Could not save this entry.');
    } finally {
      this.submittingEntry.set(false);
    }
  }
}
