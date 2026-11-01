import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AvatarComponent } from '../../../shared/components/avatar.component';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { ProficiencyMeterComponent } from '../../../shared/components/proficiency-meter.component';
import { SelectComponent } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TabItem, TabsComponent } from '../../../shared/components/tabs.component';
import { HumanizeStatusPipe } from '../../../shared/pipes/humanize-status.pipe';
import { ToastService } from '../../../core/toast/toast.service';
import { ASSET_CONDITION_OPTIONS, Asset, AssetService } from '../assets/asset.service';
import { AttendanceAdminService, AttendanceRecordAdmin } from '../attendance/attendance-admin.service';
import { EmployeeCase } from '../employee-cases/employee-case.service';
import { LeaveAdminService, LeaveBalance, LeaveRequestAdmin } from '../leave/leave-admin.service';
import { Review } from '../../ess/ess.service';
import { ReviewCycleService } from '../performance/review-cycle.service';
import { Certification, EmployeeSkill, Skill, SkillService } from '../skills/skill.service';
import { Shift, ShiftService } from '../shifts/shift.service';

const PROFICIENCY_OPTIONS = [
  { value: 'Beginner', label: 'Beginner' },
  { value: 'Intermediate', label: 'Intermediate' },
  { value: 'Advanced', label: 'Advanced' },
  { value: 'Expert', label: 'Expert' },
];
import { PfProfile, PfProfileService } from '../../payroll/benefits/pf-profile.service';
import { ComplianceExportService } from '../../payroll/compliance-exports/compliance-export.service';
import { GratuityEstimate, GratuityService } from '../../payroll/gratuity/gratuity.service';
import { PayrollRunService } from '../../payroll/runs/payroll-run.service';
import { PayslipService, PayslipSummary } from '../../payroll/payslips/payslip.service';
import { SalaryStructure, SalaryStructureService } from '../../payroll/salary-structures/salary-structure.service';
import { currentFinancialYearStartYear, financialYearDisplay } from '../../payroll/tax-slabs/tax-slab.service';
import {
  AddDependentRequest,
  AddNominationRequest,
  Employee,
  EmployeeDependent,
  EmployeeDocumentEntry,
  EmployeeJobHistoryEntry,
  EmployeeNomination,
  EmployeeService,
  ExitInterviewEntry,
  OffboardingTaskEntry,
  OnboardingTaskEntry,
  PriorEmploymentEntry,
} from './employee.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

const EXIT_REASON_OPTIONS = [
  { value: 'BetterOpportunity', label: 'Better opportunity' },
  { value: 'Compensation', label: 'Compensation' },
  { value: 'WorkLifeBalance', label: 'Work-life balance' },
  { value: 'ManagementIssues', label: 'Management issues' },
  { value: 'CareerGrowth', label: 'Career growth' },
  { value: 'Relocation', label: 'Relocation' },
  { value: 'Personal', label: 'Personal' },
  { value: 'Other', label: 'Other' },
];

const EXIT_SENTIMENT_OPTIONS = [
  { value: 'Positive', label: 'Positive' },
  { value: 'Neutral', label: 'Neutral' },
  { value: 'Negative', label: 'Negative' },
];

const DOCUMENT_CATEGORY_OPTIONS = [
  { value: 'Pan', label: 'PAN card' },
  { value: 'Aadhar', label: 'Aadhar card' },
  { value: 'Passport', label: 'Passport' },
  { value: 'DrivingLicense', label: 'Driving license' },
  { value: 'IdProof', label: 'Other ID proof' },
  { value: 'Contract', label: 'Contract' },
  { value: 'Resume', label: 'Resume' },
  { value: 'Certificate', label: 'Certificate' },
  { value: 'Other', label: 'Other' },
];

const ONBOARDING_CATEGORY_OPTIONS = [
  { value: 'Documentation', label: 'Documentation' },
  { value: 'AccountSetup', label: 'Account setup' },
  { value: 'Equipment', label: 'Equipment' },
  { value: 'Training', label: 'Training' },
  { value: 'Other', label: 'Other' },
];

const OFFBOARDING_CATEGORY_OPTIONS = [
  { value: 'AssetReturn', label: 'Asset return' },
  { value: 'AccessRevocation', label: 'Access revocation' },
  { value: 'FinalSettlement', label: 'Final settlement' },
  { value: 'Documentation', label: 'Documentation' },
  { value: 'Other', label: 'Other' },
];

const LEAVE_STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

@Component({
  selector: 'app-employee-detail',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink, AvatarComponent, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    HumanizeStatusPipe, IconComponent, InputComponent, ModalComponent, PageHeaderComponent, ProficiencyMeterComponent, SelectComponent,
    SkeletonComponent, StatCardComponent, TabsComponent,
    OrgCurrencyPipe],
  templateUrl: './employee-detail.component.html',
})
export class EmployeeDetailComponent implements OnInit {
  protected readonly employeeService = inject(EmployeeService);
  private readonly assetService = inject(AssetService);
  private readonly reviewCycleService = inject(ReviewCycleService);
  private readonly skillService = inject(SkillService);
  private readonly attendanceAdminService = inject(AttendanceAdminService);
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly salaryStructureService = inject(SalaryStructureService);
  private readonly pfProfileService = inject(PfProfileService);
  private readonly payslipService = inject(PayslipService);
  private readonly complianceExportService = inject(ComplianceExportService);
  private readonly gratuityService = inject(GratuityService);
  private readonly payrollRunService = inject(PayrollRunService);
  private readonly shiftService = inject(ShiftService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly employeeId = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  offboarding = signal(false);

  availableShifts = signal<Shift[]>([]);
  assigningShift = signal(false);
  selectedShiftId = signal<string>('');

  // Defaults to Onboarding, but a link can deep-link to any tab via ?tab=... —
  // used by the edit form's "attach a scan" pointer to the Documents tab.
  activeTab = signal(this.route.snapshot.queryParamMap.get('tab') ?? 'onboarding');

  tabs = computed<TabItem[]>(() => {
    const items: TabItem[] = [
      { id: 'onboarding', label: this.employee()?.status === 'Offboarded' ? 'Onboarding & exit' : 'Onboarding', icon: 'check-circle', count: this.onboardingTasks().length },
      { id: 'attendance', label: 'Attendance & leave', icon: 'clock' },
      { id: 'personal', label: 'Personal', icon: 'user-circle' },
      { id: 'job-history', label: 'Job history', icon: 'clipboard-list' },
      { id: 'documents', label: 'Documents', icon: 'file-text', count: this.documents().length },
      { id: 'assets', label: 'Assets', icon: 'briefcase', count: this.assets().length },
      { id: 'skills', label: 'Skills & certs', icon: 'star', count: this.employeeSkills().length + this.certifications().length },
      { id: 'performance', label: 'Performance', icon: 'trending-up', count: this.reviews().length || undefined },
    ];
    items.push({ id: 'dependents', label: 'Dependents', icon: 'users', count: this.dependents().length || undefined });
    items.push({ id: 'nominations', label: 'Nominations', icon: 'award', count: this.nominations().length || undefined });
    if (this.casesAvailable()) {
      items.push({ id: 'cases', label: 'Cases', icon: 'alert-circle', count: this.cases().length });
    }
    return items;
  });

  employee = signal<Employee | null>(null);
  manager = signal<Employee | null>(null);
  attendance = signal<AttendanceRecordAdmin[]>([]);
  leave = signal<LeaveRequestAdmin[]>([]);
  balance = signal<LeaveBalance[]>([]);
  salaryStructure = signal<SalaryStructure | null>(null);
  pfProfile = signal<PfProfile | null>(null);
  payslips = signal<PayslipSummary[]>([]);
  downloadingPayslipId = signal<string | null>(null);
  downloadingForm16 = signal(false);
  private readonly currentFy = currentFinancialYearStartYear();
  readonly form16FinancialYearOptions = [this.currentFy - 1, this.currentFy].map((year) => ({
    value: year,
    label: `FY ${financialYearDisplay(year)}`,
  }));
  form16FinancialYearStartYear = this.currentFy;

  gratuityAsOfDate = new Date().toISOString().slice(0, 10);
  gratuityEstimate = signal<GratuityEstimate | null>(null);
  calculatingGratuity = signal(false);
  gratuityError = signal('');

  // Same as-of date drives both the gratuity preview above and the settlement
  // run below — one date picker, not two, since they're the same real-world
  // "last working day" concept.
  finalSettlementReason = '';
  runningFinalSettlement = signal(false);
  finalSettlementError = signal('');

  // Client-side estimate only, from data already loaded on this page — the
  // authoritative figure is computed server-side (against the as-of date's
  // year) when the settlement run actually executes.
  leaveEncashmentPreview = computed(() => {
    const structure = this.salaryStructure();
    const earned = this.balance().find((b) => b.leaveType === 'Earned');
    if (!structure || !earned || earned.remaining <= 0) return 0;
    return Math.round((earned.remaining * structure.basic) / 26 * 100) / 100;
  });

  jobHistory = signal<EmployeeJobHistoryEntry[]>([]);
  priorEmployment = signal<PriorEmploymentEntry[]>([]);

  addingPriorEmployment = signal(false);
  savingPriorEmployment = signal(false);
  priorEmploymentForm = { companyName: '', jobTitle: '', startDate: '', endDate: '' };

  dependents = signal<EmployeeDependent[]>([]);
  showDependentModal = signal(false);
  editingDependentId = signal<string | null>(null);
  savingDependent = signal(false);
  deletingDependentId = signal<string | null>(null);
  dependentForm: AddDependentRequest = { name: '', relationship: 'Spouse', dateOfBirth: null, gender: null };

  nominations = signal<EmployeeNomination[]>([]);
  showNominationModal = signal(false);
  editingNominationId = signal<string | null>(null);
  savingNomination = signal(false);
  deletingNominationId = signal<string | null>(null);
  nominationForm: AddNominationRequest = { name: '', relationship: 'Spouse', sharePercentage: 100, nominationType: 'PF', dateOfBirth: null };

  readonly documentCategoryOptions = DOCUMENT_CATEGORY_OPTIONS;
  documents = signal<EmployeeDocumentEntry[]>([]);
  uploadCategory = 'Other';
  uploadRequiresSignature = false;
  uploading = signal(false);
  downloadingId = signal<string | null>(null);
  deletingDocumentId = signal<string | null>(null);
  documentError = signal('');

  readonly onboardingCategoryOptions = ONBOARDING_CATEGORY_OPTIONS;
  onboardingTasks = signal<OnboardingTaskEntry[]>([]);
  addingOnboardingTask = signal(false);
  savingOnboardingTask = signal(false);
  onboardingTaskForm = { title: '', category: 'Other', dueDate: '' };
  togglingTaskId = signal<string | null>(null);
  deletingTaskId = signal<string | null>(null);

  onboardingCompletedCount = computed(() => this.onboardingTasks().filter((t) => t.status === 'Completed').length);

  editingProbation = signal(false);
  probationDateDraft = '';
  savingProbation = signal(false);
  confirmingEmployee = signal(false);

  probationStatus = computed<'none' | 'confirmed' | 'overdue' | 'active'>(() => {
    const employee = this.employee();
    if (!employee) return 'none';
    if (employee.confirmedAt) return 'confirmed';
    if (!employee.probationEndDate) return 'none';
    return employee.probationEndDate < new Date().toISOString().slice(0, 10) ? 'overdue' : 'active';
  });

  readonly offboardingCategoryOptions = OFFBOARDING_CATEGORY_OPTIONS;
  offboardingTasks = signal<OffboardingTaskEntry[]>([]);
  addingOffboardingTask = signal(false);
  savingOffboardingTask = signal(false);
  offboardingTaskForm = { title: '', category: 'Other', dueDate: '' };
  togglingOffboardingTaskId = signal<string | null>(null);
  deletingOffboardingTaskId = signal<string | null>(null);

  offboardingCompletedCount = computed(() => this.offboardingTasks().filter((t) => t.status === 'Completed').length);

  confirmingOnboardingCloseId = signal<string | null>(null);
  confirmingOffboardingCloseId = signal<string | null>(null);
  confirmingDeleteOnboardingTaskId = signal<string | null>(null);
  confirmingDeleteOffboardingTaskId = signal<string | null>(null);

  readonly confirmingOnboardingCloseTask = computed(() =>
    this.onboardingTasks().find((t) => t.id === this.confirmingOnboardingCloseId()) ?? null
  );
  readonly confirmingOffboardingCloseTask = computed(() =>
    this.offboardingTasks().find((t) => t.id === this.confirmingOffboardingCloseId()) ?? null
  );
  readonly confirmingDeleteOnboardingTask = computed(() =>
    this.onboardingTasks().find((t) => t.id === this.confirmingDeleteOnboardingTaskId()) ?? null
  );
  readonly confirmingDeleteOffboardingTask = computed(() =>
    this.offboardingTasks().find((t) => t.id === this.confirmingDeleteOffboardingTaskId()) ?? null
  );

  readonly totalLeaveConsumed = computed(() => this.balance().reduce((s, b) => s + b.used, 0));
  readonly totalLeaveEntitlement = computed(() => this.balance().reduce((s, b) => s + b.entitlement, 0));
  readonly leaveDonutDash = computed(() => {
    const total = this.totalLeaveEntitlement() || 1;
    return (this.totalLeaveConsumed() / total) * 238.76;
  });

  readonly assetConditionOptions = ASSET_CONDITION_OPTIONS;
  assets = signal<Asset[]>([]);
  returningAssetId = signal<string | null>(null);
  returnCondition = 'Good';

  readonly exitReasonOptions = EXIT_REASON_OPTIONS;
  readonly exitSentimentOptions = EXIT_SENTIMENT_OPTIONS;
  exitInterview = signal<ExitInterviewEntry | null>(null);
  addingExitInterview = signal(false);
  savingExitInterview = signal(false);
  exitInterviewForm = { reason: 'BetterOpportunity', feedback: '', rehireEligible: true, sentiment: 'Neutral' };

  // Hidden entirely (not just empty) for a viewer without EmployeeCase.View — the
  // fetch failing is how we find out, the same shape as insuranceAvailable on the
  // ESS page for a module that isn't active.
  casesAvailable = signal(true);
  cases = signal<EmployeeCase[]>([]);

  reviews = signal<Review[]>([]);
  readonly pendingReviews = computed(() => this.reviews().filter((r) => r.status === 'Draft' && !r.selfAssessedAt));
  readonly avgRating = computed(() => {
    const rated = this.reviews().filter((r) => r.overallRating !== null);
    if (rated.length === 0) return null;
    return Math.round((rated.reduce((s, r) => s + r.overallRating!, 0) / rated.length) * 10) / 10;
  });

  readonly proficiencyOptions = PROFICIENCY_OPTIONS;
  allSkills = signal<Skill[]>([]);
  employeeSkills = signal<EmployeeSkill[]>([]);
  addingSkill = signal(false);
  savingSkill = signal(false);
  skillAssignForm = { skillId: '', proficiency: 'Beginner' };
  removingSkillId = signal<string | null>(null);

  certifications = signal<Certification[]>([]);
  addingCertification = signal(false);
  savingCertification = signal(false);
  certificationForm = { name: '', issuingOrganization: '', issuedOn: '', expiresOn: '' };
  deletingCertificationId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    const [employee, attendance, leave, balance, salaryStructure, pfProfile, payslips, jobHistory, priorEmployment, documents, onboardingTasks, offboardingTasks, assets] =
      await Promise.all([
        this.employeeService.getById(this.employeeId),
        this.attendanceAdminService.getForEmployee(this.employeeId),
        this.leaveAdminService.getForEmployee(this.employeeId),
        this.leaveAdminService.getBalance(this.employeeId),
        this.salaryStructureService.getByEmployeeId(this.employeeId),
        this.pfProfileService.getByEmployeeId(this.employeeId),
        this.payslipService.getForEmployee(this.employeeId),
        this.employeeService.getJobHistory(this.employeeId),
        this.employeeService.getPriorEmployment(this.employeeId),
        this.employeeService.getDocuments(this.employeeId),
        this.employeeService.getOnboardingTasks(this.employeeId),
        this.employeeService.getOffboardingTasks(this.employeeId),
        this.employeeService.getAssets(this.employeeId),
      ]);

    this.employee.set(employee);
    this.attendance.set(attendance.slice(0, 10));
    this.leave.set(leave.slice(0, 10));
    this.balance.set(balance);
    this.salaryStructure.set(salaryStructure);
    this.pfProfile.set(pfProfile);
    this.payslips.set(payslips);
    this.jobHistory.set(jobHistory);
    this.priorEmployment.set(priorEmployment);
    this.documents.set(documents);
    this.onboardingTasks.set(onboardingTasks);
    this.offboardingTasks.set(offboardingTasks);
    this.assets.set(assets);

    if (employee.managerId) {
      this.manager.set(await this.employeeService.getById(employee.managerId));
    }

    if (employee.status === 'Offboarded') {
      this.exitInterview.set(await this.employeeService.getExitInterview(this.employeeId));
    }

    try {
      this.cases.set(await this.employeeService.getCases(this.employeeId));
    } catch {
      this.casesAvailable.set(false);
    }

    const [allSkills, employeeSkills, certifications, allReviews, dependents, nominations] = await Promise.all([
      this.skillService.getAll(),
      this.employeeService.getSkills(this.employeeId),
      this.employeeService.getCertifications(this.employeeId),
      this.reviewCycleService.getAll().catch(() => [] as Review[]),
      this.employeeService.getDependents(this.employeeId),
      this.employeeService.getNominations(this.employeeId),
    ]);
    this.allSkills.set(allSkills);
    this.employeeSkills.set(employeeSkills);
    this.certifications.set(certifications);
    this.reviews.set(allReviews.filter((r) => r.employeeId === this.employeeId));
    this.dependents.set(dependents);
    this.nominations.set(nominations);

    this.availableShifts.set(await this.shiftService.getAll().catch(() => [] as Shift[]));
    this.selectedShiftId.set(employee.shiftId ?? '');

    this.loading.set(false);
  }

  async assignShift(): Promise<void> {
    const emp = this.employee();
    if (!emp) return;
    this.assigningShift.set(true);
    try {
      const shiftId = this.selectedShiftId() || null;
      await this.employeeService.assignShift(emp.id, shiftId);
      const updated = await this.employeeService.getById(emp.id);
      this.employee.set(updated);
      this.toast.success(shiftId ? 'Shift assigned.' : 'Shift removed.');
    } catch {
      this.toast.error('Could not update the shift assignment.');
    } finally {
      this.assigningShift.set(false);
    }
  }

  async addPriorEmployment(): Promise<void> {
    this.savingPriorEmployment.set(true);
    try {
      await this.employeeService.addPriorEmployment(this.employeeId, {
        companyName: this.priorEmploymentForm.companyName,
        jobTitle: this.priorEmploymentForm.jobTitle,
        startDate: this.priorEmploymentForm.startDate,
        endDate: this.priorEmploymentForm.endDate || null,
      });
      this.priorEmployment.set(await this.employeeService.getPriorEmployment(this.employeeId));
      this.priorEmploymentForm = { companyName: '', jobTitle: '', startDate: '', endDate: '' };
      this.addingPriorEmployment.set(false);
      this.toast.success('Prior employment added.');
    } catch {
      this.toast.error('Could not add this entry — check the dates and try again.');
    } finally {
      this.savingPriorEmployment.set(false);
    }
  }

  async offboard(): Promise<void> {
    const employee = this.employee();
    if (!employee) return;

    this.offboarding.set(true);
    try {
      await this.employeeService.offboard(employee.id);
      this.toast.success(`${employee.firstName} ${employee.lastName} has been offboarded.`);
      this.employee.set({ ...employee, status: 'Offboarded' });
      this.offboardingTasks.set(await this.employeeService.getOffboardingTasks(this.employeeId));
    } catch {
      this.toast.error('Could not offboard this employee.');
    } finally {
      this.offboarding.set(false);
    }
  }

  startEditProbation(): void {
    this.probationDateDraft = this.employee()?.probationEndDate ?? '';
    this.editingProbation.set(true);
  }

  cancelEditProbation(): void {
    this.editingProbation.set(false);
  }

  async saveProbation(): Promise<void> {
    const employee = this.employee();
    if (!employee) return;

    this.savingProbation.set(true);
    try {
      const probationEndDate = this.probationDateDraft || null;
      await this.employeeService.setProbation(employee.id, probationEndDate);
      this.employee.set({ ...employee, probationEndDate });
      this.editingProbation.set(false);
      this.toast.success('Probation end date updated.');
    } catch {
      this.toast.error('Could not update the probation end date.');
    } finally {
      this.savingProbation.set(false);
    }
  }

  async confirmEmployeeAction(): Promise<void> {
    const employee = this.employee();
    if (!employee) return;

    this.confirmingEmployee.set(true);
    try {
      await this.employeeService.confirmEmployee(employee.id);
      this.employee.set({ ...employee, confirmedAt: new Date().toISOString() });
      this.toast.success(`${employee.firstName} ${employee.lastName} has been confirmed.`);
    } catch {
      this.toast.error('Could not confirm this employee.');
    } finally {
      this.confirmingEmployee.set(false);
    }
  }

  async onFileSelected(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.documentError.set('');
    this.uploading.set(true);
    try {
      await this.employeeService.uploadDocument(this.employeeId, file, this.uploadCategory, this.uploadRequiresSignature);
      this.documents.set(await this.employeeService.getDocuments(this.employeeId));
      this.toast.success('Document uploaded.');
    } catch {
      this.documentError.set('Could not upload that file — check it is a PDF, image, or Word document under 10 MB.');
    } finally {
      this.uploading.set(false);
      input.value = '';
    }
  }

  async downloadDocument(document: EmployeeDocumentEntry): Promise<void> {
    this.downloadingId.set(document.id);
    try {
      await this.employeeService.downloadDocument(this.employeeId, document);
    } catch {
      this.toast.error('Could not download this document.');
    } finally {
      this.downloadingId.set(null);
    }
  }

  async deleteDocument(document: EmployeeDocumentEntry): Promise<void> {
    this.deletingDocumentId.set(document.id);
    try {
      await this.employeeService.deleteDocument(this.employeeId, document.id);
      this.documents.update((list) => list.filter((d) => d.id !== document.id));
      this.toast.success('Document deleted.');
    } catch {
      this.toast.error('Could not delete this document.');
    } finally {
      this.deletingDocumentId.set(null);
    }
  }

  async addOnboardingTask(): Promise<void> {
    if (!this.onboardingTaskForm.title.trim()) return;

    this.savingOnboardingTask.set(true);
    try {
      await this.employeeService.createOnboardingTask(this.employeeId, {
        title: this.onboardingTaskForm.title.trim(),
        category: this.onboardingTaskForm.category,
        dueDate: this.onboardingTaskForm.dueDate || null,
      });
      this.onboardingTasks.set(await this.employeeService.getOnboardingTasks(this.employeeId));
      this.onboardingTaskForm = { title: '', category: 'Other', dueDate: '' };
      this.addingOnboardingTask.set(false);
      this.toast.success('Onboarding task added.');
    } catch {
      this.toast.error('Could not add that task.');
    } finally {
      this.savingOnboardingTask.set(false);
    }
  }

  async toggleOnboardingTask(task: OnboardingTaskEntry): Promise<void> {
    this.togglingTaskId.set(task.id);
    try {
      if (task.status === 'Completed') {
        await this.employeeService.reopenOnboardingTask(this.employeeId, task.id);
      } else {
        await this.employeeService.completeOnboardingTask(this.employeeId, task.id);
      }
      this.onboardingTasks.set(await this.employeeService.getOnboardingTasks(this.employeeId));
    } catch {
      this.toast.error('Could not update that task.');
    } finally {
      this.togglingTaskId.set(null);
    }
  }

  async deleteOnboardingTask(task: OnboardingTaskEntry): Promise<void> {
    this.deletingTaskId.set(task.id);
    try {
      await this.employeeService.deleteOnboardingTask(this.employeeId, task.id);
      this.onboardingTasks.update((list) => list.filter((t) => t.id !== task.id));
    } catch {
      this.toast.error('Could not delete that task.');
    } finally {
      this.deletingTaskId.set(null);
    }
  }

  confirmCloseOnboardingTask(): void {
    const task = this.confirmingOnboardingCloseTask();
    if (!task) return;
    this.confirmingOnboardingCloseId.set(null);
    void this.toggleOnboardingTask(task);
  }

  confirmCloseOffboardingTask(): void {
    const task = this.confirmingOffboardingCloseTask();
    if (!task) return;
    this.confirmingOffboardingCloseId.set(null);
    void this.toggleOffboardingTask(task);
  }

  confirmDeleteOnboardingTask(): void {
    const task = this.confirmingDeleteOnboardingTask();
    if (!task) return;
    this.confirmingDeleteOnboardingTaskId.set(null);
    void this.deleteOnboardingTask(task);
  }

  confirmDeleteOffboardingTask(): void {
    const task = this.confirmingDeleteOffboardingTask();
    if (!task) return;
    this.confirmingDeleteOffboardingTaskId.set(null);
    void this.deleteOffboardingTask(task);
  }

  async addOffboardingTask(): Promise<void> {
    if (!this.offboardingTaskForm.title.trim()) return;

    this.savingOffboardingTask.set(true);
    try {
      await this.employeeService.createOffboardingTask(this.employeeId, {
        title: this.offboardingTaskForm.title.trim(),
        category: this.offboardingTaskForm.category,
        dueDate: this.offboardingTaskForm.dueDate || null,
      });
      this.offboardingTasks.set(await this.employeeService.getOffboardingTasks(this.employeeId));
      this.offboardingTaskForm = { title: '', category: 'Other', dueDate: '' };
      this.addingOffboardingTask.set(false);
      this.toast.success('Offboarding task added.');
    } catch {
      this.toast.error('Could not add that task.');
    } finally {
      this.savingOffboardingTask.set(false);
    }
  }

  async toggleOffboardingTask(task: OffboardingTaskEntry): Promise<void> {
    this.togglingOffboardingTaskId.set(task.id);
    try {
      if (task.status === 'Completed') {
        await this.employeeService.reopenOffboardingTask(this.employeeId, task.id);
      } else {
        await this.employeeService.completeOffboardingTask(this.employeeId, task.id);
      }
      this.offboardingTasks.set(await this.employeeService.getOffboardingTasks(this.employeeId));
    } catch {
      this.toast.error('Could not update that task.');
    } finally {
      this.togglingOffboardingTaskId.set(null);
    }
  }

  async deleteOffboardingTask(task: OffboardingTaskEntry): Promise<void> {
    this.deletingOffboardingTaskId.set(task.id);
    try {
      await this.employeeService.deleteOffboardingTask(this.employeeId, task.id);
      this.offboardingTasks.update((list) => list.filter((t) => t.id !== task.id));
    } catch {
      this.toast.error('Could not delete that task.');
    } finally {
      this.deletingOffboardingTaskId.set(null);
    }
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  documentCategoryLabel(category: string): string {
    return this.documentCategoryOptions.find((o) => o.value === category)?.label ?? category;
  }

  // Colored by file type so the list is scannable at a glance, matching the
  // upload accept list (.pdf,.jpg,.jpeg,.png,.doc,.docx) — anything else
  // falls back to a neutral generic file icon.
  documentIcon(fileName: string): { icon: IconName; badgeClass: string } {
    const ext = fileName.split('.').pop()?.toLowerCase() ?? '';
    if (ext === 'pdf') return { icon: 'file-text', badgeClass: 'bg-danger-bg text-danger' };
    if (ext === 'doc' || ext === 'docx') return { icon: 'file-text', badgeClass: 'bg-primary-bg text-primary' };
    if (ext === 'jpg' || ext === 'jpeg' || ext === 'png') return { icon: 'photo', badgeClass: 'bg-success-bg text-success' };
    return { icon: 'file-text', badgeClass: 'bg-surface-hover text-fg-muted' };
  }

  initials(employee: Employee): string {
    return `${employee.firstName[0] ?? ''}${employee.lastName[0] ?? ''}`.toUpperCase();
  }

  leaveStatusTone(status: string): BadgeTone {
    return LEAVE_STATUS_TONES[status] ?? 'neutral';
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  async downloadPayslip(payslip: PayslipSummary): Promise<void> {
    this.downloadingPayslipId.set(payslip.payrollRunId);
    try {
      const fileName = `Payslip-${this.monthName(payslip.payPeriodMonth)}-${payslip.payPeriodYear}.pdf`;
      await this.payslipService.downloadPdf(this.employeeId, payslip.payrollRunId, fileName);
    } catch {
      this.toast.error('Could not download this payslip.');
    } finally {
      this.downloadingPayslipId.set(null);
    }
  }

  async calculateGratuity(): Promise<void> {
    this.gratuityError.set('');
    this.calculatingGratuity.set(true);
    try {
      this.gratuityEstimate.set(await this.gratuityService.getEstimate(this.employeeId, this.gratuityAsOfDate));
    } catch {
      this.gratuityEstimate.set(null);
      this.gratuityError.set('Could not calculate gratuity — check the employee has a salary structure and the date is after their joining date.');
    } finally {
      this.calculatingGratuity.set(false);
    }
  }

  async runFinalSettlement(): Promise<void> {
    const employee = this.employee();
    if (!employee) return;

    this.finalSettlementError.set('');
    this.runningFinalSettlement.set(true);
    try {
      const asOf = new Date(this.gratuityAsOfDate);
      const runId = await this.payrollRunService.run({
        payPeriodMonth: asOf.getMonth() + 1,
        payPeriodYear: asOf.getFullYear(),
        runType: 'FinalSettlement',
        reason: this.finalSettlementReason.trim() || 'Full and final settlement',
        employeeIds: [employee.id],
        asOfDate: this.gratuityAsOfDate,
      });
      this.toast.success('Final settlement run created — review and approve it from Payroll Runs.');
      await this.router.navigate(['/payroll/runs', runId]);
    } catch {
      this.finalSettlementError.set(
        'Could not run the final settlement — check the employee has a salary structure and the as-of date is after their joining date.',
      );
    } finally {
      this.runningFinalSettlement.set(false);
    }
  }

  async downloadForm16(): Promise<void> {
    this.downloadingForm16.set(true);
    try {
      const fileName = `Form16-${financialYearDisplay(this.form16FinancialYearStartYear)}.pdf`;
      await this.complianceExportService.downloadForm16(this.employeeId, this.form16FinancialYearStartYear, fileName);
    } catch {
      this.toast.error('Could not generate Form 16 — this employee may have no completed payroll for that financial year.');
    } finally {
      this.downloadingForm16.set(false);
    }
  }

  startReturnAsset(asset: Asset): void {
    this.returningAssetId.set(asset.id);
    this.returnCondition = 'Good';
  }

  async confirmReturnAsset(asset: Asset): Promise<void> {
    try {
      await this.assetService.return(asset.id, this.returnCondition);
      this.returningAssetId.set(null);
      this.assets.set(await this.employeeService.getAssets(this.employeeId));
      this.toast.success(`${asset.name} returned.`);
    } catch {
      this.toast.error('Could not return this asset.');
    }
  }

  // Seeds skillId with the first unassigned option rather than leaving it ''
  // — a native <select> always renders *some* option as selected (the
  // browser defaults to the first one), so if the model starts empty and the
  // user never touches the dropdown (e.g. only one skill is left to assign),
  // no (change) event ever fires and skillId stays '' forever, leaving Save
  // permanently disabled despite the UI showing a skill picked.
  startAssignSkill(): void {
    this.skillAssignForm = { skillId: this.unassignedSkillOptions()[0]?.value ?? '', proficiency: 'Beginner' };
    this.addingSkill.set(true);
  }

  async assignSkill(): Promise<void> {
    if (!this.skillAssignForm.skillId) return;

    this.savingSkill.set(true);
    try {
      await this.employeeService.assignSkill(this.employeeId, this.skillAssignForm.skillId, this.skillAssignForm.proficiency);
      this.employeeSkills.set(await this.employeeService.getSkills(this.employeeId));
      this.addingSkill.set(false);
      this.skillAssignForm = { skillId: '', proficiency: 'Beginner' };
      this.toast.success('Skill assigned.');
    } catch {
      this.toast.error('Could not assign this skill.');
    } finally {
      this.savingSkill.set(false);
    }
  }

  async removeSkill(employeeSkill: EmployeeSkill): Promise<void> {
    this.removingSkillId.set(employeeSkill.id);
    try {
      await this.employeeService.removeSkill(this.employeeId, employeeSkill.id);
      this.employeeSkills.update((list) => list.filter((s) => s.id !== employeeSkill.id));
      this.toast.success('Skill removed.');
    } catch {
      this.toast.error('Could not remove this skill.');
    } finally {
      this.removingSkillId.set(null);
    }
  }

  async addCertification(): Promise<void> {
    if (!this.certificationForm.name.trim() || !this.certificationForm.issuedOn) return;

    this.savingCertification.set(true);
    try {
      await this.employeeService.addCertification(this.employeeId, {
        name: this.certificationForm.name.trim(),
        issuingOrganization: this.certificationForm.issuingOrganization.trim() || null,
        issuedOn: this.certificationForm.issuedOn,
        expiresOn: this.certificationForm.expiresOn || null,
      });
      this.certifications.set(await this.employeeService.getCertifications(this.employeeId));
      this.addingCertification.set(false);
      this.certificationForm = { name: '', issuingOrganization: '', issuedOn: '', expiresOn: '' };
      this.toast.success('Certification added.');
    } catch {
      this.toast.error('Could not add this certification.');
    } finally {
      this.savingCertification.set(false);
    }
  }

  async deleteCertification(certification: Certification): Promise<void> {
    this.deletingCertificationId.set(certification.id);
    try {
      await this.employeeService.deleteCertification(this.employeeId, certification.id);
      this.certifications.update((list) => list.filter((c) => c.id !== certification.id));
      this.toast.success('Certification deleted.');
    } catch {
      this.toast.error('Could not delete this certification.');
    } finally {
      this.deletingCertificationId.set(null);
    }
  }

  unassignedSkillOptions(): { value: string; label: string }[] {
    const assignedSkillIds = new Set(this.employeeSkills().map((es) => es.skillId));
    return this.allSkills()
      .filter((s) => !assignedSkillIds.has(s.id))
      .map((s) => ({ value: s.id, label: s.name }));
  }


  openAddDependent(): void {
    this.editingDependentId.set(null);
    this.dependentForm = { name: '', relationship: 'Spouse', dateOfBirth: null, gender: null };
    this.showDependentModal.set(true);
  }

  openEditDependent(dep: EmployeeDependent): void {
    this.editingDependentId.set(dep.id);
    this.dependentForm = { name: dep.name, relationship: dep.relationship, dateOfBirth: dep.dateOfBirth, gender: dep.gender };
    this.showDependentModal.set(true);
  }

  async saveDependent(): Promise<void> {
    if (!this.dependentForm.name.trim()) return;
    this.savingDependent.set(true);
    try {
      const editId = this.editingDependentId();
      if (editId) {
        await this.employeeService.updateDependent(this.employeeId, editId, this.dependentForm);
      } else {
        await this.employeeService.addDependent(this.employeeId, this.dependentForm);
      }
      this.dependents.set(await this.employeeService.getDependents(this.employeeId));
      this.showDependentModal.set(false);
      this.toast.success(editId ? 'Dependent updated.' : 'Dependent added.');
    } catch {
      this.toast.error('Could not save this dependent.');
    } finally {
      this.savingDependent.set(false);
    }
  }

  async deleteDependent(dep: EmployeeDependent): Promise<void> {
    this.deletingDependentId.set(dep.id);
    try {
      await this.employeeService.deleteDependent(this.employeeId, dep.id);
      this.dependents.update((list) => list.filter((d) => d.id !== dep.id));
      this.toast.success('Dependent removed.');
    } catch {
      this.toast.error('Could not remove this dependent.');
    } finally {
      this.deletingDependentId.set(null);
    }
  }

  openAddNomination(): void {
    this.editingNominationId.set(null);
    this.nominationForm = { name: '', relationship: 'Spouse', sharePercentage: 100, nominationType: 'PF', dateOfBirth: null };
    this.showNominationModal.set(true);
  }

  openEditNomination(nom: EmployeeNomination): void {
    this.editingNominationId.set(nom.id);
    this.nominationForm = { name: nom.name, relationship: nom.relationship, sharePercentage: nom.sharePercentage, nominationType: nom.nominationType, dateOfBirth: nom.dateOfBirth };
    this.showNominationModal.set(true);
  }

  async saveNomination(): Promise<void> {
    if (!this.nominationForm.name.trim()) return;
    this.savingNomination.set(true);
    try {
      const editId = this.editingNominationId();
      if (editId) {
        await this.employeeService.updateNomination(this.employeeId, editId, this.nominationForm);
      } else {
        await this.employeeService.addNomination(this.employeeId, this.nominationForm);
      }
      this.nominations.set(await this.employeeService.getNominations(this.employeeId));
      this.showNominationModal.set(false);
      this.toast.success(editId ? 'Nomination updated.' : 'Nomination added.');
    } catch {
      this.toast.error('Could not save this nomination.');
    } finally {
      this.savingNomination.set(false);
    }
  }

  async deleteNomination(nom: EmployeeNomination): Promise<void> {
    this.deletingNominationId.set(nom.id);
    try {
      await this.employeeService.deleteNomination(this.employeeId, nom.id);
      this.nominations.update((list) => list.filter((n) => n.id !== nom.id));
      this.toast.success('Nomination removed.');
    } catch {
      this.toast.error('Could not remove this nomination.');
    } finally {
      this.deletingNominationId.set(null);
    }
  }

  async addExitInterview(): Promise<void> {
    if (!this.exitInterviewForm.feedback.trim()) return;

    this.savingExitInterview.set(true);
    try {
      await this.employeeService.recordExitInterview(this.employeeId, {
        reason: this.exitInterviewForm.reason,
        feedback: this.exitInterviewForm.feedback.trim(),
        rehireEligible: this.exitInterviewForm.rehireEligible,
        sentiment: this.exitInterviewForm.sentiment,
      });
      this.exitInterview.set(await this.employeeService.getExitInterview(this.employeeId));
      this.addingExitInterview.set(false);
      this.toast.success('Exit interview recorded.');
    } catch {
      this.toast.error('Could not record this exit interview.');
    } finally {
      this.savingExitInterview.set(false);
    }
  }
}
