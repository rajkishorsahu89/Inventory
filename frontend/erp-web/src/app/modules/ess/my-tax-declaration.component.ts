import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Employee } from '../hr/employees/employee.service';
import { currentFinancialYearStartYear, financialYearDisplay } from '../payroll/tax-slabs/tax-slab.service';
import { EmployeeTaxDeclaration, EssService, PayrollItemPeriod, PriorEmployerIncome, SalaryStructure, TaxComputationResult, TaxRegime } from './ess.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

const STATUS_TONES: Record<string, BadgeTone> = {
  Submitted: 'warning',
  Verified: 'success',
  Rejected: 'danger',
};

const SECTION_80C_CAP = 150000;

function emptyForm() {
  return {
    rentPaidAnnual: 0,
    isMetroCity: false,
    ppfAmount: 0,
    elssAmount: 0,
    lifeInsurancePremiumAmount: 0,
    homeLoanPrincipalAmount: 0,
    tuitionFeesAmount: 0,
    otherSection80CAmount: 0,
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
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
    OrgCurrencyPipe],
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

  payrollSummaryAvailable = signal(true);
  salaryStructure = signal<SalaryStructure | null>(null);
  earnings = signal<PayrollItemPeriod[]>([]);
  taxComputation = signal<TaxComputationResult | null>(null);

  annualCtc = computed(() => (this.salaryStructure()?.gross ?? 0) * 12);
  ytdGross = computed(() => this.earnings().reduce((sum, e) => sum + e.grossPay, 0));
  ytdTaxDeducted = computed(() => this.earnings().reduce((sum, e) => sum + e.taxDeducted, 0));
  monthlyEarnings = computed(() => [...this.earnings()].sort((a, b) => a.payPeriodYear - b.payPeriodYear || a.payPeriodMonth - b.payPeriodMonth));

  projectedMonthlyBreakdown = computed(() => {
    const tc = this.taxComputation();
    if (!tc?.isProjected) return [];
    const structure = this.salaryStructure();
    if (!structure) return [];
    const monthlyTds = tc.breakup.totalTaxLiability / 12;
    return Array.from({ length: 12 }, (_, i) => {
      const month = ((3 + i) % 12) + 1;
      const year = month >= 4 ? this.financialYearStartYear : this.financialYearStartYear + 1;
      return { year, month, gross: structure.gross, tds: monthlyTds };
    });
  });

  displayGross = computed(() => (this.taxComputation()?.isProjected ? this.annualCtc() : this.ytdGross()));
  displayGrossHint = computed(() => (this.taxComputation()?.isProjected ? 'projected annual' : this.financialYearLabel));
  displayTds = computed(() => (this.taxComputation()?.isProjected ? (this.taxComputation()!.breakup.totalTaxLiability) : this.ytdTaxDeducted()));
  displayTdsHint = computed(() => (this.taxComputation()?.isProjected ? 'est. for year' : this.financialYearLabel));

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

  downloadingForm16 = signal(false);
  form16FinancialYearStartYear = this.financialYearStartYear;
  readonly form16FinancialYearOptions = [this.financialYearStartYear - 1, this.financialYearStartYear].map((year) => ({
    value: year,
    label: financialYearDisplay(year),
  }));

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
            ppfAmount: existing.ppfAmount,
            elssAmount: existing.elssAmount,
            lifeInsurancePremiumAmount: existing.lifeInsurancePremiumAmount,
            homeLoanPrincipalAmount: existing.homeLoanPrincipalAmount,
            tuitionFeesAmount: existing.tuitionFeesAmount,
            otherSection80CAmount: existing.otherSection80CAmount,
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

      try {
        const [salaryStructure, earnings] = await Promise.all([
          this.ess.getMySalaryStructure(),
          this.ess.getMyEarnings(this.financialYearStartYear),
        ]);
        this.salaryStructure.set(salaryStructure);
        this.earnings.set(earnings);
      } catch {
        this.payrollSummaryAvailable.set(false);
      }

      try {
        this.taxComputation.set(await this.ess.getMyTaxComputation(this.financialYearStartYear));
      } catch {
        // Tax computation shares the Tax module gate with the declaration above —
        // if that already failed, this would too, so this just stays null.
      }
    }

    this.loading.set(false);
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') return err.error.error;
    return null;
  }

  get section80CDeclaredTotal(): number {
    return (
      this.form.ppfAmount +
      this.form.elssAmount +
      this.form.lifeInsurancePremiumAmount +
      this.form.homeLoanPrincipalAmount +
      this.form.tuitionFeesAmount +
      this.form.otherSection80CAmount
    );
  }

  get section80CCappedTotal(): number {
    return Math.min(this.section80CDeclaredTotal, SECTION_80C_CAP);
  }

  async submit(): Promise<void> {
    this.formError.set('');
    if (this.form.rentPaidAnnual < 0) {
      this.formError.set('Rent paid cannot be negative.');
      return;
    }
    const section80CFields: [string, number][] = [
      ['PPF', this.form.ppfAmount],
      ['ELSS', this.form.elssAmount],
      ['Life insurance premium', this.form.lifeInsurancePremiumAmount],
      ['Home loan principal', this.form.homeLoanPrincipalAmount],
      ['Tuition fees', this.form.tuitionFeesAmount],
      ['Other', this.form.otherSection80CAmount],
    ];
    const negativeField = section80CFields.find(([, amount]) => amount < 0);
    if (negativeField) {
      this.formError.set(`${negativeField[0]} cannot be negative.`);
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
        ppfAmount: this.form.ppfAmount,
        elssAmount: this.form.elssAmount,
        lifeInsurancePremiumAmount: this.form.lifeInsurancePremiumAmount,
        homeLoanPrincipalAmount: this.form.homeLoanPrincipalAmount,
        tuitionFeesAmount: this.form.tuitionFeesAmount,
        otherSection80CAmount: this.form.otherSection80CAmount,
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

  async downloadForm16(): Promise<void> {
    this.downloadingForm16.set(true);
    try {
      const fileName = `Form16-FY${this.form16FinancialYearStartYear}-${this.form16FinancialYearStartYear + 1}.pdf`;
      await this.ess.downloadMyForm16(this.form16FinancialYearStartYear, fileName);
    } catch {
      // silently ignore — button re-enables for retry
    } finally {
      this.downloadingForm16.set(false);
    }
  }
}
