import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { RichHtmlEditorComponent } from '@richhtmleditor/angular';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ThemeService } from '../../../core/theme/theme.service';
import { ToastService } from '../../../core/toast/toast.service';
import { Branch, BranchService } from '../branches/branch.service';
import { Department, DepartmentService } from '../departments/department.service';
import { Designation, DesignationService } from '../designations/designation.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { FeedbackAreas, Interview, InterviewService } from './interview.service';
import { Offer, OfferService } from './offer.service';
import { Candidate, JobApplication, JobPosting, RecruitmentService } from './recruitment.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

const STAGE_ORDER = ['Applied', 'Screening', 'Interview', 'Offer'];

const STAGE_TONES: Record<string, BadgeTone> = {
  Applied: 'neutral',
  Screening: 'warning',
  Interview: 'warning',
  Offer: 'primary',
  Hired: 'success',
  Rejected: 'danger',
};

// Full funnel including the two terminal stages — unlike STAGE_ORDER (which
// only covers the "still moving forward" states an application can be
// advanced through), the chart should show where candidates ended up too.
const ALL_STAGES = ['Applied', 'Screening', 'Interview', 'Offer', 'Hired', 'Rejected'];

// Same color language as STAGE_TONES's badge colors, as hex — a <canvas> bar
// chart can't resolve the app's CSS custom properties, so each stage's chart
// color is spelled out again here rather than shared with the badge tones.
const STAGE_CHART_COLORS: Record<string, string> = {
  Applied: '#9498b0',
  Screening: '#d97706',
  Interview: '#d97706',
  Offer: '#4f46e5',
  Hired: '#16a34a',
  Rejected: '#dc2626',
};

const SOURCE_OPTIONS: SelectOption[] = [
  { value: 'CareerSite', label: 'Career site' },
  { value: 'Referral', label: 'Referral' },
  { value: 'JobBoard', label: 'Job board' },
  { value: 'Agency', label: 'Agency' },
  { value: 'SocialMedia', label: 'Social media' },
  { value: 'Other', label: 'Other' },
];

const SOURCE_LABELS: Record<string, string> = {
  CareerSite: 'Career site',
  Referral: 'Referral',
  JobBoard: 'Job board',
  Agency: 'Agency',
  SocialMedia: 'Social media',
  Other: 'Other',
};

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-job-posting-detail',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink, RichHtmlEditorComponent, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, InputComponent, ModalComponent, PageHeaderComponent, SelectComponent, SkeletonComponent,
    BaseChartDirective, OrgCurrencyPipe],
  templateUrl: './job-posting-detail.component.html',
})
export class JobPostingDetailComponent implements OnInit {
  private readonly recruitmentService = inject(RecruitmentService);
  private readonly employeeService = inject(EmployeeService);
  private readonly branchService = inject(BranchService);
  private readonly departmentService = inject(DepartmentService);
  private readonly designationService = inject(DesignationService);
  private readonly interviewService = inject(InterviewService);
  private readonly offerService = inject(OfferService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  protected readonly theme = inject(ThemeService);

  private readonly postingId = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  posting = signal<JobPosting | null>(null);
  applications = signal<JobApplication[]>([]);
  candidates = signal<Candidate[]>([]);
  employees = signal<Employee[]>([]);
  branches = signal<Branch[]>([]);
  departments = signal<Department[]>([]);
  designations = signal<Designation[]>([]);

  editingPosting = signal(false);
  savingEdit = signal(false);
  editForm = { title: '', departmentId: '', designationId: '', description: '', employmentType: 'FullTime', positionsCount: 1 };

  readonly employmentTypeOptions: SelectOption[] = [
    { value: 'FullTime', label: 'Full-time' },
    { value: 'PartTime', label: 'Part-time' },
    { value: 'Contract', label: 'Contract' },
    { value: 'Intern', label: 'Intern' },
  ];

  addingToPipeline = signal(false);
  savingAddToPipeline = signal(false);
  selectedCandidateId = '';
  selectedSource = 'CareerSite';
  selectedSourceDetail = '';
  readonly sourceOptions = SOURCE_OPTIONS;

  advancingId = signal<string | null>(null);
  confirmingAdvanceId = signal<string | null>(null);
  rejectingId = signal<string | null>(null);
  rejectReasonDraft: Record<string, string> = {};
  confirmingRejectApplication = signal<JobApplication | null>(null);
  rejectReasonModal = signal('');
  hiringApplication = signal<JobApplication | null>(null);
  savingHire = signal(false);
  hireForm = { dateOfJoining: todayIso(), branchId: '', managerId: '' };

  expandedInterviewsId = signal<string | null>(null);
  interviewsByApplication = signal<Record<string, Interview[]>>({});
  interviewsLoading = signal(false);

  schedulingApplicationId = signal<string | null>(null);
  savingSchedule = signal(false);
  scheduleForm = { interviewerEmployeeId: '', date: todayIso(), time: '10:00', roundLabel: '', notes: '' };

  submittingFeedbackId = signal<string | null>(null);
  feedbackDraft: Record<string, { rating: number; feedback: string; technicalRating: number; communicationRating: number; problemSolvingRating: number; cultureFitRating: number }> = {};

  offersByApplication = signal<Record<string, Offer | null>>({});
  extendingOfferApplicationId = signal<string | null>(null);
  savingOffer = signal(false);
  offerForm = {
    offeredCtc: '', proposedStartDate: '', notes: '',
    basicPct: 40, hraPct: 20, specialAllowancePct: 40,
    ltaMonthly: 0, mobileMonthly: 0, petrolMonthly: 0, driverMonthly: 0,
    professionalImprovementMonthly: 0, internetMonthly: 0,
  };

  get offerCtcNum(): number { return Number(this.offerForm.offeredCtc) || 0; }

  get offerCorePct(): number {
    return (this.offerForm.basicPct || 0) + (this.offerForm.hraPct || 0) + (this.offerForm.specialAllowancePct || 0);
  }

  get offerAdditionalAnnual(): number {
    const f = this.offerForm;
    return ((f.ltaMonthly || 0) + (f.mobileMonthly || 0) + (f.petrolMonthly || 0)
      + (f.driverMonthly || 0) + (f.professionalImprovementMonthly || 0) + (f.internetMonthly || 0)) * 12;
  }

  get offerTotalAnnual(): number {
    return Math.round(this.offerCtcNum * this.offerCorePct / 100) + this.offerAdditionalAnnual;
  }

  offerCompAnnual(pct: number): number { return Math.round(this.offerCtcNum * (pct || 0) / 100); }
  offerCompMonthly(pct: number): number { return Math.round(this.offerCtcNum * (pct || 0) / 100 / 12); }
  offerField(key: string): number { return (this.offerForm as unknown as Record<string, number>)[key] || 0; }
  setOfferField(key: string, val: number): void { (this.offerForm as unknown as Record<string, number>)[key] = +val; }

  hasPipelineChartData = computed(() => this.applications().length > 0);

  pipelineStageChartData = computed<ChartData<'bar'>>(() => {
    const counts = new Map<string, number>(ALL_STAGES.map((s) => [s, 0]));
    for (const application of this.applications()) {
      counts.set(application.stage, (counts.get(application.stage) ?? 0) + 1);
    }
    return {
      labels: ALL_STAGES,
      datasets: [{
        data: ALL_STAGES.map((s) => counts.get(s) ?? 0),
        backgroundColor: ALL_STAGES.map((s) => STAGE_CHART_COLORS[s]),
        borderRadius: 4,
        barThickness: 18,
      }],
    };
  });

  barChartOptions: ChartConfiguration<'bar'>['options'] = {
    indexAxis: 'y',
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { beginAtZero: true, ticks: { precision: 0 }, grid: { display: false } },
      y: { grid: { display: false } },
    },
  };

  candidatesNotInPipeline = computed<Candidate[]>(() => {
    const inPipeline = new Set(this.applications().map((a) => a.candidateId));
    return this.candidates().filter((c) => !inPipeline.has(c.id));
  });

  candidateOptions = computed<SelectOption[]>(() =>
    this.candidatesNotInPipeline().map((c) => ({ value: c.id, label: `${c.firstName} ${c.lastName} (${c.email})` }))
  );

  branchOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No branch' },
    ...this.branches().map((b) => ({ value: b.id, label: b.name })),
  ]);

  departmentOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No department' },
    ...this.departments().map((d) => ({ value: d.id, label: d.name })),
  ]);

  designationOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No designation' },
    ...this.designations().map((d) => ({ value: d.id, label: d.name })),
  ]);

  managerOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No manager' },
    ...this.employees()
      .filter((e) => e.status === 'Active')
      .map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  ]);

  interviewerOptions = computed<SelectOption[]>(() =>
    this.employees()
      .filter((e) => e.status === 'Active')
      .map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  );

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [posting, applications, candidates, employees, branches, departments, designations] = await Promise.all([
        this.recruitmentService.getJobPosting(this.postingId),
        this.recruitmentService.getApplications(this.postingId),
        this.recruitmentService.getCandidates(),
        this.employeeService.getAll(),
        this.branchService.getAll(),
        this.departmentService.getAll(),
        this.designationService.getAll(),
      ]);
      this.posting.set(posting);
      this.applications.set(applications);
      this.candidates.set(candidates);
      this.employees.set(employees);
      this.branches.set(branches);
      this.departments.set(departments);
      this.designations.set(designations);
      await this.loadOffers();
    } finally {
      this.loading.set(false);
    }
  }

  private async refreshApplications(): Promise<void> {
    this.applications.set(await this.recruitmentService.getApplications(this.postingId));
    await this.loadOffers();
  }

  // Only applications that have reached the Offer stage (or moved past it) can
  // have an offer at all — fetching for the rest would just be a guaranteed 404
  // per card, so this narrows the batch to the ones actually worth asking about.
  private async loadOffers(): Promise<void> {
    const candidates = this.applications().filter((a) => a.stage === 'Offer' || a.stage === 'Hired' || a.stage === 'Rejected');
    const results = await Promise.all(candidates.map((a) => this.offerService.getForApplication(a.id)));
    this.offersByApplication.update((map) => {
      const next = { ...map };
      candidates.forEach((a, i) => (next[a.id] = results[i]));
      return next;
    });
  }

  nextStage(stage: string): string | null {
    const index = STAGE_ORDER.indexOf(stage);
    return index >= 0 && index < STAGE_ORDER.length - 1 ? STAGE_ORDER[index + 1] : null;
  }

  isTerminal(stage: string): boolean {
    return stage === 'Hired' || stage === 'Rejected';
  }

  stageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
  }

  async addToPipeline(): Promise<void> {
    if (!this.selectedCandidateId) return;

    this.savingAddToPipeline.set(true);
    try {
      await this.recruitmentService.addToPipeline(
        this.postingId, this.selectedCandidateId, this.selectedSource, this.selectedSourceDetail.trim() || null,
      );
      await this.refreshApplications();
      this.selectedCandidateId = '';
      this.selectedSource = 'CareerSite';
      this.selectedSourceDetail = '';
      this.addingToPipeline.set(false);
      this.toast.success('Candidate added to the pipeline.');
    } catch {
      this.toast.error('Could not add that candidate to the pipeline.');
    } finally {
      this.savingAddToPipeline.set(false);
    }
  }

  sourceLabel(source: string): string {
    return SOURCE_LABELS[source] ?? source;
  }

  async advance(application: JobApplication): Promise<void> {
    const next = this.nextStage(application.stage);
    if (!next) return;

    this.advancingId.set(application.id);
    try {
      await this.recruitmentService.advanceStage(application.id, next, null);
      this.confirmingAdvanceId.set(null);
      await this.refreshApplications();
    } catch {
      this.toast.error('Could not move that application forward.');
    } finally {
      this.advancingId.set(null);
    }
  }

  startReject(application: JobApplication): void {
    this.rejectReasonModal.set('');
    this.confirmingRejectApplication.set(application);
  }

  async confirmReject(): Promise<void> {
    const application = this.confirmingRejectApplication();
    if (!application) return;
    this.rejectingId.set(application.id);
    try {
      await this.recruitmentService.rejectApplication(application.id, this.rejectReasonModal().trim() || null);
      this.confirmingRejectApplication.set(null);
      await this.refreshApplications();
      this.toast.info(`${application.candidateName} was rejected.`);
    } catch {
      this.toast.error('Could not reject that application.');
    } finally {
      this.rejectingId.set(null);
    }
  }

  startEditPosting(): void {
    const p = this.posting();
    if (!p) return;
    this.editForm = {
      title: p.title,
      departmentId: p.departmentId ?? '',
      designationId: p.designationId ?? '',
      description: p.description ?? '',
      employmentType: p.employmentType,
      positionsCount: p.positionsCount,
    };
    this.editingPosting.set(true);
  }

  async saveEditPosting(): Promise<void> {
    if (!this.editForm.title.trim()) return;
    this.savingEdit.set(true);
    try {
      await this.recruitmentService.updateJobPosting(this.postingId, {
        title: this.editForm.title.trim(),
        departmentId: this.editForm.departmentId || null,
        designationId: this.editForm.designationId || null,
        description: this.editForm.description.trim() || null,
        employmentType: this.editForm.employmentType,
        positionsCount: Number(this.editForm.positionsCount) || 1,
      });
      const updated = await this.recruitmentService.getJobPosting(this.postingId);
      this.posting.set(updated);
      this.editingPosting.set(false);
      this.toast.success('Job posting updated.');
    } catch {
      this.toast.error('Could not update the job posting — please try again.');
    } finally {
      this.savingEdit.set(false);
    }
  }

  startHire(application: JobApplication): void {
    this.hireForm = { dateOfJoining: todayIso(), branchId: '', managerId: '' };
    this.hiringApplication.set(application);
  }

  async confirmHire(): Promise<void> {
    const application = this.hiringApplication();
    if (!application) return;
    this.savingHire.set(true);
    try {
      await this.recruitmentService.hireApplication(application.id, {
        dateOfJoining: this.hireForm.dateOfJoining,
        branchId: this.hireForm.branchId || null,
        managerId: this.hireForm.managerId || null,
      });
      await this.refreshApplications();
      this.hiringApplication.set(null);
      this.toast.success(`${application.candidateName} hired — check HR → Onboarding for their tasks.`);
    } catch {
      this.toast.error('Could not hire this candidate — check the date of joining and try again.');
    } finally {
      this.savingHire.set(false);
    }
  }

  interviewsFor(application: JobApplication): Interview[] {
    return this.interviewsByApplication()[application.id] ?? [];
  }

  // Lazily fetches interviews only on first expand, same pattern as
  // AttendanceAdminComponent.toggleSessions — a card never scheduled for
  // interview never needs the extra request.
  async toggleInterviews(application: JobApplication): Promise<void> {
    if (this.expandedInterviewsId() === application.id) {
      this.expandedInterviewsId.set(null);
      return;
    }

    this.expandedInterviewsId.set(application.id);
    if (this.interviewsByApplication()[application.id]) return;

    this.interviewsLoading.set(true);
    try {
      const interviews = await this.interviewService.getForApplication(application.id);
      this.interviewsByApplication.update((map) => ({ ...map, [application.id]: interviews }));
    } finally {
      this.interviewsLoading.set(false);
    }
  }

  startSchedule(application: JobApplication): void {
    this.scheduleForm = { interviewerEmployeeId: '', date: todayIso(), time: '10:00', roundLabel: '', notes: '' };
    this.schedulingApplicationId.set(application.id);
  }

  async confirmSchedule(application: JobApplication): Promise<void> {
    if (!this.scheduleForm.interviewerEmployeeId || !this.scheduleForm.date || !this.scheduleForm.time) return;

    this.savingSchedule.set(true);
    try {
      const scheduledAt = new Date(`${this.scheduleForm.date}T${this.scheduleForm.time}`).toISOString();
      await this.interviewService.schedule({
        jobApplicationId: application.id,
        interviewerEmployeeId: this.scheduleForm.interviewerEmployeeId,
        scheduledAt,
        roundLabel: this.scheduleForm.roundLabel || null,
        notes: this.scheduleForm.notes.trim() || null,
      });
      const interviews = await this.interviewService.getForApplication(application.id);
      this.interviewsByApplication.update((map) => ({ ...map, [application.id]: interviews }));
      this.schedulingApplicationId.set(null);
      this.toast.success('Interview scheduled.');
    } catch {
      this.toast.error('Could not schedule that interview.');
    } finally {
      this.savingSchedule.set(false);
    }
  }

  feedbackFor(interview: Interview): { rating: number; feedback: string; technicalRating: number; communicationRating: number; problemSolvingRating: number; cultureFitRating: number } {
    return this.feedbackDraft[interview.id] ?? (this.feedbackDraft[interview.id] = { rating: 5, feedback: '', technicalRating: 0, communicationRating: 0, problemSolvingRating: 0, cultureFitRating: 0 });
  }

  async submitFeedback(application: JobApplication, interview: Interview): Promise<void> {
    const draft = this.feedbackFor(interview);
    if (!draft.feedback.trim()) return;

    this.submittingFeedbackId.set(interview.id);
    try {
      await this.interviewService.submitFeedback(interview.id, draft.rating, draft.feedback.trim(), {
        technicalRating: draft.technicalRating || null,
        communicationRating: draft.communicationRating || null,
        problemSolvingRating: draft.problemSolvingRating || null,
        cultureFitRating: draft.cultureFitRating || null,
      });
      const interviews = await this.interviewService.getForApplication(application.id);
      this.interviewsByApplication.update((map) => ({ ...map, [application.id]: interviews }));
      this.toast.success('Feedback submitted.');
    } catch {
      this.toast.error('Could not submit feedback for that interview.');
    } finally {
      this.submittingFeedbackId.set(null);
    }
  }

  offerFor(application: JobApplication): Offer | null {
    return this.offersByApplication()[application.id] ?? null;
  }

  canHire(application: JobApplication): boolean {
    return application.stage === 'Offer' && this.offerFor(application)?.status === 'Accepted';
  }

  startExtendOffer(application: JobApplication): void {
    this.offerForm = {
      offeredCtc: '', proposedStartDate: '', notes: '',
      basicPct: 40, hraPct: 20, specialAllowancePct: 40,
      ltaMonthly: 0, mobileMonthly: 0, petrolMonthly: 0, driverMonthly: 0,
      professionalImprovementMonthly: 0, internetMonthly: 0,
    };
    this.extendingOfferApplicationId.set(application.id);
  }

  async confirmExtendOffer(application: JobApplication): Promise<void> {
    const ctc = Number(this.offerForm.offeredCtc);
    if (!ctc || ctc <= 0) return;

    this.savingOffer.set(true);
    try {
      const f = this.offerForm;
      await this.offerService.extend({
        jobApplicationId: application.id,
        offeredCtc: ctc,
        proposedStartDate: f.proposedStartDate || null,
        notes: f.notes.trim() || null,
        basicMonthly: this.offerCompMonthly(f.basicPct) || null,
        hraMonthly: this.offerCompMonthly(f.hraPct) || null,
        specialAllowanceMonthly: this.offerCompMonthly(f.specialAllowancePct) || null,
        ltaMonthly: f.ltaMonthly || null,
        mobileMonthly: f.mobileMonthly || null,
        petrolMonthly: f.petrolMonthly || null,
        driverMonthly: f.driverMonthly || null,
        professionalImprovementMonthly: f.professionalImprovementMonthly || null,
        internetMonthly: f.internetMonthly || null,
      });
      await this.refreshApplications();
      this.extendingOfferApplicationId.set(null);
      this.toast.success(`Offer extended to ${application.candidateName}.`);
    } catch {
      this.toast.error('Could not extend that offer.');
    } finally {
      this.savingOffer.set(false);
    }
  }

  offerStatusTone(status: string): BadgeTone {
    if (status === 'Accepted') return 'success';
    if (status === 'Declined') return 'danger';
    return 'warning';
  }

  async downloadOfferLetter(application: JobApplication): Promise<void> {
    try {
      await this.offerService.downloadLetter(application.id, `Offer-Letter-${application.candidateName}.pdf`);
    } catch {
      this.toast.error('Could not download the offer letter.');
    }
  }
}
