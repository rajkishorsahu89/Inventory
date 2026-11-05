import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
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
import { EmployeeTaxDeclaration, EssService, PayrollItemPeriod, PriorEmployerIncome, ProofSubmission, SalaryStructure, TaxComputationResult, TaxProofDocument, TaxRegime } from './ess.service';
import { TaxDeclarationWindow, TaxDeclarationWindowService } from '../payroll/tax-declaration-windows/tax-declaration-window.service';
import { ProofUploadWindow, ProofUploadWindowService } from '../payroll/proof-upload-windows/proof-upload-window.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { ToastService } from '../../core/toast/toast.service';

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

interface ProofRow {
  category: string;
  label: string;
  declaredAmount: number;
  docs: TaxProofDocument[];
  pendingFile: File | null;
  pendingMonth: number | null;
  pendingYear: number | null;
  pendingReferenceNumber: string;
  uploading: boolean;
  error: string;
}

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
    homeLoanInterestAmount: 0,
    npsContributionAmount: 0,
    educationLoanInterestAmount: 0,
    donation80GAmount: 0,
    regime: 'Old' as TaxRegime,
  };
}

function emptyEntryForm() {
  return { employerName: '', incomeEarned: 0, taxDeducted: 0 };
}

@Component({
  selector: 'app-my-tax-declaration',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
    OrgCurrencyPipe],
  templateUrl: './my-tax-declaration.component.html',
})
export class MyTaxDeclarationComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);
  private readonly windowService = inject(TaxDeclarationWindowService);
  private readonly proofWindowService = inject(ProofUploadWindowService);

  activeWindow = signal<TaxDeclarationWindow | null>(null);
  activeProofWindow = signal<ProofUploadWindow | null>(null);
  proofDocuments = signal<TaxProofDocument[]>([]);
  proofRows = signal<ProofRow[]>([]);
  showAddRowPicker = signal(false);
  newRowCategory = '';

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

  proofWindowDaysLeft = computed(() => {
    const w = this.activeProofWindow();
    if (!w || !w.isOpen) return null;
    const diff = new Date(w.endsAt).getTime() - Date.now();
    return Math.ceil(diff / (1000 * 60 * 60 * 24));
  });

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
  savingDraft = signal(false);
  formError = signal('');

  proofSubmission = signal<ProofSubmission | null>(null);
  proofLocked = computed(() => this.proofSubmission()?.status === 'Approved');
  savingProofDraft = signal(false);
  submittingProofs = signal(false);
  form = emptyForm();

  entriesAvailable = signal(true);
  entries = signal<PriorEmployerIncome[]>([]);
  showEntryForm = signal(false);
  submittingEntry = signal(false);
  entryFormError = signal('');
  amendingEntryId = signal<string | null>(null);
  entryForm = emptyEntryForm();

  earningsExpanded = signal(false);
  activeDeclarationTab = signal<string>('regime');
  readonly declarationTabs: { id: string; label: string }[] = [
    { id: 'regime', label: 'Regime' },
    { id: 'hra', label: 'HRA & Rent' },
    { id: '80c', label: 'Section 80C' },
    { id: 'others', label: '80D & Others' },
  ];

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

    this.activeWindow.set(await this.windowService.getActiveForEmployee(this.financialYearStartYear));
    this.activeProofWindow.set(await this.proofWindowService.getActiveForEmployee(this.financialYearStartYear));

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
            homeLoanInterestAmount: existing.homeLoanInterestAmount ?? 0,
            npsContributionAmount: existing.npsContributionAmount ?? 0,
            educationLoanInterestAmount: existing.educationLoanInterestAmount ?? 0,
            donation80GAmount: existing.donation80GAmount ?? 0,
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
        const docs = await this.ess.getMyProofDocuments(this.financialYearStartYear);
        this.proofDocuments.set(docs);
        this.buildProofRows(docs);
      } catch {
        // proof docs are optional — silently ignore if unavailable
      }

      try {
        this.proofSubmission.set(await this.ess.getMyProofSubmission(this.financialYearStartYear));
      } catch {
        // proof submission status is optional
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

  proofWindowEndDateLabel(): string {
    const w = this.activeProofWindow();
    if (!w) return '';
    return new Date(w.endsAt).toLocaleDateString('en-IN', { day: 'numeric', month: 'long', year: 'numeric' });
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

  private buildDeclarationPayload() {
    return {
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
      homeLoanInterestAmount: this.form.homeLoanInterestAmount,
      npsContributionAmount: this.form.npsContributionAmount,
      educationLoanInterestAmount: this.form.educationLoanInterestAmount,
      donation80GAmount: this.form.donation80GAmount,
      regime: this.form.regime,
    };
  }

  async saveDraft(): Promise<void> {
    this.formError.set('');
    this.savingDraft.set(true);
    try {
      await this.ess.saveTaxDeclarationDraft(this.buildDeclarationPayload());
      this.declaration.set(await this.ess.getMyTaxDeclaration(this.financialYearStartYear));
    } catch (err) {
      this.formError.set(this.extractErrorMessage(err) ?? 'Could not save draft.');
    } finally {
      this.savingDraft.set(false);
    }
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
      await this.ess.submitTaxDeclaration(this.buildDeclarationPayload());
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

  readonly proofCategories = [
    { value: 'Rent', label: 'Rent receipts (HRA)' },
    { value: 'LifeInsurance', label: 'Life insurance premium (80C)' },
    { value: 'PPF', label: 'PPF passbook (80C)' },
    { value: 'ELSS', label: 'ELSS statement (80C)' },
    { value: 'HomeLoanPrincipal', label: 'Home loan principal certificate (80C)' },
    { value: 'TuitionFees', label: 'Tuition fee receipt (80C)' },
    { value: 'HealthInsuranceSelf', label: 'Health insurance — self & family (80D)' },
    { value: 'HealthInsuranceParents', label: 'Health insurance — parents (80D)' },
    { value: 'HomeLoanInterest', label: 'Home loan interest certificate (24B)' },
    { value: 'NPS', label: 'NPS contribution statement (80CCD(1B))' },
    { value: 'EducationLoan', label: 'Education loan interest certificate (80E)' },
    { value: 'Donation', label: 'Donation receipt (80G)' },
    { value: 'Other', label: 'Other' },
  ];

  readonly categoryReferenceLabel: Partial<Record<string, string>> = {
    LifeInsurance: 'Policy number',
    HealthInsuranceSelf: 'Policy number',
    HealthInsuranceParents: 'Policy number',
    EducationLoan: 'Loan account number',
  };

  private readonly categoryToField: Partial<Record<string, keyof ReturnType<typeof emptyForm>>> = {
    Rent: 'rentPaidAnnual',
    LifeInsurance: 'lifeInsurancePremiumAmount',
    PPF: 'ppfAmount',
    ELSS: 'elssAmount',
    HomeLoanPrincipal: 'homeLoanPrincipalAmount',
    TuitionFees: 'tuitionFeesAmount',
    HealthInsuranceSelf: 'section80DSelfAndFamily',
    HealthInsuranceParents: 'section80DParents',
    HomeLoanInterest: 'homeLoanInterestAmount',
    NPS: 'npsContributionAmount',
    EducationLoan: 'educationLoanInterestAmount',
    Donation: 'donation80GAmount',
  };

  get availableCategoriesToAdd() {
    const existing = new Set(this.proofRows().map(r => r.category));
    // Rent is excluded from "add" picker since it's always pre-shown; all others
    // disappear once a row exists for them.
    return this.proofCategories.filter(c => c.value !== 'Rent' && !existing.has(c.value));
  }

  buildProofRows(docs: TaxProofDocument[]): void {
    const formAmounts: Record<string, number> = {
      Rent: this.form.rentPaidAnnual,
      LifeInsurance: this.form.lifeInsurancePremiumAmount,
      PPF: this.form.ppfAmount,
      ELSS: this.form.elssAmount,
      HomeLoanPrincipal: this.form.homeLoanPrincipalAmount,
      TuitionFees: this.form.tuitionFeesAmount,
      HealthInsuranceSelf: this.form.section80DSelfAndFamily,
      HealthInsuranceParents: this.form.section80DParents,
      HomeLoanInterest: this.form.homeLoanInterestAmount,
      NPS: this.form.npsContributionAmount,
      EducationLoan: this.form.educationLoanInterestAmount,
      Donation: this.form.donation80GAmount,
    };

    const existing = new Map(this.proofRows().map(r => [r.category, r]));
    const allCats = new Set([
      'Rent', // always show Rent row so multiple monthly receipts can be added
      ...Object.entries(formAmounts).filter(([, v]) => (v ?? 0) > 0).map(([k]) => k),
      ...docs.map(d => d.category),
      ...this.proofRows().map(r => r.category),
    ]);

    const rows: ProofRow[] = [];
    for (const cat of allCats) {
      const def = this.proofCategories.find(c => c.value === cat);
      if (!def) continue;
      const ex = existing.get(cat);
      rows.push({
        category: cat,
        label: def.label,
        declaredAmount: formAmounts[cat] ?? 0,
        docs: docs.filter(d => d.category === cat),
        pendingFile: ex?.pendingFile ?? null,
        pendingMonth: ex?.pendingMonth ?? null,
        pendingYear: ex?.pendingYear ?? null,
        pendingReferenceNumber: ex?.pendingReferenceNumber ?? '',
        uploading: ex?.uploading ?? false,
        error: ex?.error ?? '',
      });
    }
    this.proofRows.set(rows);
  }

  addProofRow(): void {
    if (!this.newRowCategory) return;
    if (this.proofRows().some(r => r.category === this.newRowCategory)) {
      this.showAddRowPicker.set(false);
      return;
    }
    const def = this.proofCategories.find(c => c.value === this.newRowCategory);
    if (!def) return;
    this.proofRows.update(rows => [...rows, {
      category: this.newRowCategory, label: def.label,
      declaredAmount: 0, docs: [], pendingFile: null, pendingMonth: null, pendingYear: null,
      pendingReferenceNumber: '', uploading: false, error: '',
    }]);
    this.showAddRowPicker.set(false);
    this.newRowCategory = '';
  }

  removeProofRow(category: string): void {
    this.proofRows.update(rows => rows.filter(r => r.category !== category));
  }

  updateDeclaredAmount(category: string, value: number): void {
    const field = this.categoryToField[category];
    if (field) (this.form as Record<string, unknown>)[field] = value || 0;
    this.proofRows.update(rows =>
      rows.map(r => r.category === category ? { ...r, declaredAmount: value || 0 } : r)
    );
  }

  get rentMonthOptions(): { value: number; year: number; label: string }[] {
    const opts: { value: number; year: number; label: string }[] = [];
    for (let i = 0; i < 12; i++) {
      const month = ((3 + i) % 12) + 1; // April=4 … March=3
      const year = month >= 4 ? this.financialYearStartYear : this.financialYearStartYear + 1;
      opts.push({ value: month, year, label: `${MONTH_NAMES[month - 1]} ${year}` });
    }
    return opts;
  }

  setRentPeriod(category: string, month: number, year: number): void {
    this.proofRows.update(rows =>
      rows.map(r => r.category === category ? { ...r, pendingMonth: month, pendingYear: year } : r)
    );
  }

  onRentPeriodChange(category: string, value: string): void {
    if (value) {
      const [m, y] = value.split('-').map(Number);
      this.setRentPeriod(category, m, y);
    } else {
      this.proofRows.update(rows =>
        rows.map(r => r.category === category ? { ...r, pendingMonth: null, pendingYear: null } : r)
      );
    }
  }

  setReferenceNumber(category: string, value: string): void {
    this.proofRows.update(rows =>
      rows.map(r => r.category === category ? { ...r, pendingReferenceNumber: value } : r)
    );
  }

  onProofFileSelected(category: string, event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0] ?? null;
    this.proofRows.update(rows =>
      rows.map(r => r.category === category ? { ...r, pendingFile: file, error: '' } : r)
    );
  }

  clearPendingFile(category: string): void {
    this.proofRows.update(rows =>
      rows.map(r => r.category === category ? { ...r, pendingFile: null, error: '' } : r)
    );
  }

  async uploadRowDoc(category: string): Promise<void> {
    const row = this.proofRows().find(r => r.category === category);
    if (!row?.pendingFile) return;
    if (category === 'Rent' && (row.pendingMonth == null || row.pendingYear == null)) {
      this.proofRows.update(rows => rows.map(r => r.category === category ? { ...r, error: 'Select a month and year for this rent receipt.' } : r));
      return;
    }
    this.proofRows.update(rows => rows.map(r => r.category === category ? { ...r, uploading: true, error: '' } : r));
    try {
      const month = category === 'Rent' ? row.pendingMonth ?? undefined : undefined;
      const year = category === 'Rent' ? row.pendingYear ?? undefined : undefined;
      const refNum = row.pendingReferenceNumber || undefined;
      await this.ess.uploadProofDocument(this.financialYearStartYear, category, row.pendingFile, month, year, refNum);
      const docs = await this.ess.getMyProofDocuments(this.financialYearStartYear);
      this.proofDocuments.set(docs);
      this.proofRows.update(rows => rows.map(r => r.category === category
        ? { ...r, docs: docs.filter(d => d.category === category), pendingFile: null, pendingMonth: null, pendingYear: null, pendingReferenceNumber: '', uploading: false }
        : r));
    } catch (err) {
      this.proofRows.update(rows => rows.map(r => r.category === category
        ? { ...r, uploading: false, error: this.extractErrorMessage(err) ?? 'Upload failed.' }
        : r));
    }
  }

  async downloadRowDoc(doc: TaxProofDocument): Promise<void> {
    await this.ess.downloadProofDocument(doc);
  }

  async deleteRowDoc(category: string, doc: TaxProofDocument): Promise<void> {
    try {
      await this.ess.deleteProofDocument(doc.id);
      const docs = this.proofDocuments().filter(d => d.id !== doc.id);
      this.proofDocuments.set(docs);
      this.proofRows.update(rows => rows.map(r => r.category === category
        ? { ...r, docs: r.docs.filter(d => d.id !== doc.id) }
        : r));
    } catch {
      // silently ignore
    }
  }

  tdsProgressPct(ytd: number, total: number): number {
    return total > 0 ? Math.min(100, (ytd / total) * 100) : 0;
  }

  formatBytes(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  private async flushPendingReferenceNumbers(): Promise<void> {
    const rows = this.proofRows();
    await Promise.all(
      rows
        .filter(r => r.pendingReferenceNumber.trim() && r.docs.length > 0)
        .map(r => {
          const latestDoc = r.docs[r.docs.length - 1];
          return this.ess.updateProofDocumentReferenceNumber(latestDoc.id, r.pendingReferenceNumber.trim())
            .then(() => {
              this.proofRows.update(rows2 => rows2.map(r2 => r2.category === r.category
                ? { ...r2, docs: r2.docs.map((d, i) => i === r2.docs.length - 1 ? { ...d, referenceNumber: r.pendingReferenceNumber.trim() } : d), pendingReferenceNumber: '' }
                : r2));
            });
        })
    );
  }

  async saveProofDraft(): Promise<void> {
    this.savingProofDraft.set(true);
    try {
      await this.flushPendingReferenceNumbers();
      await this.ess.saveMyProofDraft(this.financialYearStartYear);
      this.proofSubmission.set(await this.ess.getMyProofSubmission(this.financialYearStartYear));
      this.toast.success('Proof documents saved as draft.');
    } catch {
      this.toast.error('Could not save proof draft.');
    } finally {
      this.savingProofDraft.set(false);
    }
  }

  async submitProofs(): Promise<void> {
    this.submittingProofs.set(true);
    try {
      await this.flushPendingReferenceNumbers();
      await this.ess.submitMyProofs(this.financialYearStartYear);
      this.proofSubmission.set(await this.ess.getMyProofSubmission(this.financialYearStartYear));
      this.toast.success('Proof documents submitted successfully.');
    } catch {
      this.toast.error('Could not submit proof documents.');
    } finally {
      this.submittingProofs.set(false);
    }
  }

  proofSubmissionStatusTone(): BadgeTone {
    const s = this.proofSubmission()?.status;
    if (s === 'Approved') return 'success';
    if (s === 'Submitted') return 'warning';
    if (s === 'ResubmissionRequired') return 'danger';
    return 'neutral';
  }

  proofSubmissionStatusLabel(): string {
    const s = this.proofSubmission()?.status;
    if (s === 'Approved') return 'Approved';
    if (s === 'Submitted') return 'Under review';
    if (s === 'ResubmissionRequired') return 'Resubmission required';
    return 'Draft';
  }
}
