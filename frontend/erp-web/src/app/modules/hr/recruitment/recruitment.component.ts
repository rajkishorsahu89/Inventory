import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { RichHtmlEditorComponent } from '@richhtmleditor/angular';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { HumanizeStatusPipe } from '../../../shared/pipes/humanize-status.pipe';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';
import { AuthService } from '../../../core/auth/auth.service';
import { ThemeService } from '../../../core/theme/theme.service';
import { ToastService } from '../../../core/toast/toast.service';
import { Branch, BranchService } from '../branches/branch.service';
import { Department, DepartmentService } from '../departments/department.service';
import { Designation, DesignationService } from '../designations/designation.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { CandidateDocumentRequest, DocumentRequestService, isImageFile, isPreviewable } from './document-request.service';
import { FeedbackAreas, Interview, InterviewService } from './interview.service';
import { Offer, OfferService } from './offer.service';
import { Candidate, JobApplication, JobPosting, RecruitmentService } from './recruitment.service';

type RecruitmentTab = 'postings' | 'candidates';
type PostingStatusFilter = 'all' | 'Open' | 'Closed';
const PAGE_SIZE = 20;

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

const STAGE_ORDER = ['Applied', 'Screening', 'Interview', 'Offer'];

const STAGE_TONES: Record<string, BadgeTone> = {
  Applied: 'neutral',
  Screening: 'warning',
  Interview: 'warning',
  Offer: 'primary',
  Hired: 'success',
  Rejected: 'danger',
};

const SOURCE_LABELS: Record<string, string> = {
  CareerSite: 'Career site',
  Referral: 'Referral',
  JobBoard: 'Job board',
  Agency: 'Agency',
  SocialMedia: 'Social media',
  Other: 'Other',
};

const POSTING_STATUS_FILTER_OPTIONS: { value: PostingStatusFilter; label: string }[] = [
  { value: 'all', label: 'All' },
  { value: 'Open', label: 'Open' },
  { value: 'Closed', label: 'Closed' },
];

const EMPLOYMENT_TYPE_OPTIONS: SelectOption[] = [
  { value: 'FullTime', label: 'Full-time' },
  { value: 'PartTime', label: 'Part-time' },
  { value: 'Contract', label: 'Contract' },
  { value: 'Intern', label: 'Intern' },
];

@Component({
  selector: 'app-recruitment',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    HumanizeStatusPipe, IconComponent, InputComponent, ModalComponent, OrgCurrencyPipe, PageHeaderComponent, PaginationComponent,
    RichHtmlEditorComponent, SelectComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './recruitment.component.html',
})
export class RecruitmentComponent implements OnInit {
  private readonly recruitmentService = inject(RecruitmentService);
  private readonly departmentService = inject(DepartmentService);
  private readonly designationService = inject(DesignationService);
  private readonly branchService = inject(BranchService);
  private readonly employeeService = inject(EmployeeService);
  private readonly offerService = inject(OfferService);
  private readonly interviewService = inject(InterviewService);
  private readonly documentRequestService = inject(DocumentRequestService);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthService);
  protected readonly theme = inject(ThemeService);

  readonly employmentTypeOptions = EMPLOYMENT_TYPE_OPTIONS;
  readonly postingStatusFilterOptions = POSTING_STATUS_FILTER_OPTIONS;

  activeTab = signal<RecruitmentTab>('postings');
  loading = signal(true);

  postings = signal<JobPosting[]>([]);
  candidates = signal<Candidate[]>([]);
  departments = signal<Department[]>([]);
  designations = signal<Designation[]>([]);

  addingPosting = signal(false);
  savingPosting = signal(false);
  postingForm = { title: '', departmentId: '', designationId: '', description: '', employmentType: 'FullTime', positionsCount: 1 };

  addingCandidate = signal(false);
  savingCandidate = signal(false);
  candidateForm = { firstName: '', lastName: '', email: '', phone: '' };
  editingCandidateId = signal<string | null>(null);
  savingCandidateEdit = signal(false);
  candidateEditForm = { firstName: '', lastName: '', phone: '' };
  uploadingResumeId = signal<string | null>(null);
  downloadingResumeId = signal<string | null>(null);
  togglingPostingId = signal<string | null>(null);
  confirmingClosePosting = signal<JobPosting | null>(null);

  careersSlug = computed(() => {
    const name = this.auth.organisationName();
    return name.trim().toLowerCase()
      .replace(/[^a-z0-9\s-]/g, '')
      .replace(/[\s-]+/g, '-')
      .replace(/^-+|-+$/g, '');
  });

  openPostingsCount = computed(() => this.postings().filter((p) => p.status === 'Open').length);
  inPipelineCount = computed(() => this.postings().reduce((sum, p) => sum + p.applicationCount, 0));

  postingSearch = signal('');
  postingStatusFilter = signal<PostingStatusFilter>('all');
  filteredPostings = computed(() => {
    const term = this.postingSearch().trim().toLowerCase();
    const status = this.postingStatusFilter();
    return this.postings().filter((p) => {
      const matchesStatus = status === 'all' || p.status === status;
      const matchesTerm =
        !term ||
        p.title.toLowerCase().includes(term) ||
        (p.departmentName?.toLowerCase().includes(term) ?? false) ||
        (p.designationName?.toLowerCase().includes(term) ?? false);
      return matchesStatus && matchesTerm;
    });
  });

  candidateSearch = signal('');
  filteredCandidates = computed(() => {
    const term = this.candidateSearch().trim().toLowerCase();
    if (!term) return this.candidates();
    return this.candidates().filter(
      (c) =>
        `${c.firstName} ${c.lastName}`.toLowerCase().includes(term) ||
        c.email.toLowerCase().includes(term) ||
        (c.phone?.toLowerCase().includes(term) ?? false),
    );
  });

  postingsPage = signal(1);
  candidatesPage = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedPostings = computed(() => {
    const start = (this.postingsPage() - 1) * this.pageSize;
    return this.filteredPostings().slice(start, start + this.pageSize);
  });
  pagedCandidates = computed(() => {
    const start = (this.candidatesPage() - 1) * this.pageSize;
    return this.filteredCandidates().slice(start, start + this.pageSize);
  });

  setPostingSearch(term: string): void {
    this.postingSearch.set(term);
    this.postingsPage.set(1);
  }

  setPostingStatusFilter(status: PostingStatusFilter): void {
    this.postingStatusFilter.set(status);
    this.postingsPage.set(1);
  }

  setCandidateSearch(term: string): void {
    this.candidateSearch.set(term);
    this.candidatesPage.set(1);
  }

  departmentOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No department' },
    ...this.departments().map((d) => ({ value: d.id, label: d.name })),
  ]);

  designationOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No designation' },
    ...this.designations().map((d) => ({ value: d.id, label: d.name })),
  ]);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [postings, candidates, departments, designations] = await Promise.all([
        this.recruitmentService.getJobPostings(),
        this.recruitmentService.getCandidates(),
        this.departmentService.getAll(),
        this.designationService.getAll(),
      ]);
      this.postings.set(postings);
      this.candidates.set(candidates);
      this.departments.set(departments);
      this.designations.set(designations);
    } finally {
      this.loading.set(false);
    }
  }

  setTab(tab: RecruitmentTab): void {
    this.activeTab.set(tab);
  }

  async addPosting(): Promise<void> {
    if (!this.postingForm.title.trim()) return;

    this.savingPosting.set(true);
    try {
      await this.recruitmentService.createJobPosting({
        title: this.postingForm.title.trim(),
        departmentId: this.postingForm.departmentId || null,
        designationId: this.postingForm.designationId || null,
        description: this.postingForm.description.trim() || null,
        employmentType: this.postingForm.employmentType,
        positionsCount: Number(this.postingForm.positionsCount) || 1,
      });
      this.postingForm = { title: '', departmentId: '', designationId: '', description: '', employmentType: 'FullTime', positionsCount: 1 };
      this.addingPosting.set(false);
      this.postings.set(await this.recruitmentService.getJobPostings());
      this.toast.success('Job posting created.');
    } catch {
      this.toast.error('Could not create that job posting.');
    } finally {
      this.savingPosting.set(false);
    }
  }

  togglePosting(posting: JobPosting): void {
    if (posting.status === 'Open') {
      this.confirmingClosePosting.set(posting);
    } else {
      void this.executeReopenPosting(posting);
    }
  }

  async confirmClosePosting(): Promise<void> {
    const posting = this.confirmingClosePosting();
    if (!posting) return;
    this.confirmingClosePosting.set(null);
    this.togglingPostingId.set(posting.id);
    try {
      await this.recruitmentService.closeJobPosting(posting.id);
      this.postings.set(await this.recruitmentService.getJobPostings());
    } catch {
      this.toast.error('Could not close that job posting.');
    } finally {
      this.togglingPostingId.set(null);
    }
  }

  private async executeReopenPosting(posting: JobPosting): Promise<void> {
    this.togglingPostingId.set(posting.id);
    try {
      await this.recruitmentService.reopenJobPosting(posting.id);
      this.postings.set(await this.recruitmentService.getJobPostings());
    } catch {
      this.toast.error('Could not reopen that job posting.');
    } finally {
      this.togglingPostingId.set(null);
    }
  }

  async addCandidate(): Promise<void> {
    if (!this.candidateForm.firstName.trim() || !this.candidateForm.lastName.trim() || !this.candidateForm.email.trim()) return;

    this.savingCandidate.set(true);
    try {
      await this.recruitmentService.createCandidate({
        firstName: this.candidateForm.firstName.trim(),
        lastName: this.candidateForm.lastName.trim(),
        email: this.candidateForm.email.trim(),
        phone: this.candidateForm.phone.trim() || null,
      });
      this.candidateForm = { firstName: '', lastName: '', email: '', phone: '' };
      this.addingCandidate.set(false);
      this.candidates.set(await this.recruitmentService.getCandidates());
      this.toast.success('Candidate added.');
    } catch {
      this.toast.error('Could not add that candidate.');
    } finally {
      this.savingCandidate.set(false);
    }
  }

  startEditCandidate(candidate: Candidate): void {
    this.editingCandidateId.set(candidate.id);
    this.candidateEditForm = { firstName: candidate.firstName, lastName: candidate.lastName, phone: candidate.phone ?? '' };
  }

  cancelEditCandidate(): void {
    this.editingCandidateId.set(null);
  }

  async saveEditCandidate(candidate: Candidate): Promise<void> {
    if (!this.candidateEditForm.firstName.trim() || !this.candidateEditForm.lastName.trim()) return;

    this.savingCandidateEdit.set(true);
    try {
      await this.recruitmentService.updateCandidate(candidate.id, {
        firstName: this.candidateEditForm.firstName.trim(),
        lastName: this.candidateEditForm.lastName.trim(),
        phone: this.candidateEditForm.phone.trim() || null,
      });
      this.candidates.set(await this.recruitmentService.getCandidates());
      this.editingCandidateId.set(null);
      this.toast.success('Candidate updated.');
    } catch {
      this.toast.error('Could not update this candidate.');
    } finally {
      this.savingCandidateEdit.set(false);
    }
  }

  async onResumeSelected(event: Event, candidate: Candidate): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.uploadingResumeId.set(candidate.id);
    try {
      await this.recruitmentService.uploadResume(candidate.id, file);
      this.candidates.set(await this.recruitmentService.getCandidates());
      this.toast.success('Resume uploaded.');
    } catch {
      this.toast.error('Could not upload that resume — check it is a PDF or Word document under 10 MB.');
    } finally {
      this.uploadingResumeId.set(null);
      input.value = '';
    }
  }

  async downloadResume(candidate: Candidate): Promise<void> {
    if (!candidate.resumeFileName) return;
    this.downloadingResumeId.set(candidate.id);
    try {
      await this.recruitmentService.downloadResume(candidate.id, candidate.resumeFileName);
    } catch {
      this.toast.error('Could not download that resume.');
    } finally {
      this.downloadingResumeId.set(null);
    }
  }

  postingStatusTone(status: string): BadgeTone {
    return status === 'Open' ? 'success' : 'neutral';
  }

  stageTone(stage: string): BadgeTone {
    switch (stage) {
      case 'Hired': return 'success';
      case 'Offer': return 'warning';
      case 'Interview': return 'primary';
      case 'Rejected': return 'danger';
      default: return 'neutral';
    }
  }

  // ── Candidate application panel ──────────────────────────────────────────

  selectedCandidate = signal<Candidate | null>(null);
  panelApplications = signal<JobApplication[]>([]);
  panelLoading = signal(false);
  panelOffers = signal<Record<string, Offer | null>>({});

  branches = signal<Branch[]>([]);
  employees = signal<Employee[]>([]);
  private branchesLoaded = false;

  advancingAppId = signal<string | null>(null);
  confirmingAdvanceAppId = signal<string | null>(null);
  rejectingAppId = signal<string | null>(null);
  rejectReasonDraft: Record<string, string> = {};
  hiringAppId = signal<string | null>(null);
  hireForm = { dateOfJoining: todayIso(), branchId: '', managerId: '' };
  savingHire = signal(false);
  extendingOfferAppId = signal<string | null>(null);
  offerForm = {
    offeredCtc: '', proposedStartDate: '', notes: '',
    basicPct: 40, hraPct: 20, specialAllowancePct: 40,
    ltaMonthly: 0, mobileMonthly: 0, petrolMonthly: 0, driverMonthly: 0,
    professionalImprovementMonthly: 0, internetMonthly: 0,
  };
  offerLetterFile: File | null = null;
  savingOffer = signal(false);
  downloadingOfferId = signal<string | null>(null);

  branchOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No branch' },
    ...this.branches().map((b) => ({ value: b.id, label: b.name })),
  ]);

  managerOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'No manager' },
    ...this.employees()
      .filter((e) => e.status === 'Active')
      .map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  ]);

  async openCandidatePanel(candidate: Candidate): Promise<void> {
    this.selectedCandidate.set(candidate);
    this.panelApplications.set([]);
    this.panelOffers.set({});
    this.hiringAppId.set(null);
    this.rejectingAppId.set(null);
    this.extendingOfferAppId.set(null);
    this.interviewsByApp.set({});
    this.expandedInterviewsAppId.set(null);
    this.documentRequests.set([]);
    this.panelLoading.set(true);
    try {
      const [apps] = await Promise.all([
        this.recruitmentService.getApplicationsByCandidate(candidate.id),
        this.documentRequestService.getDocumentRequests(candidate.id).then((r) => this.documentRequests.set(r)).catch(() => {}),
      ]);
      this.panelApplications.set(apps);
      await this.refreshPanelOffers(apps);
    } catch {
      this.toast.error('Could not load applications for this candidate.');
    } finally {
      this.panelLoading.set(false);
    }
  }

  closeCandidatePanel(): void {
    this.selectedCandidate.set(null);
    this.hiringAppId.set(null);
    this.rejectingAppId.set(null);
    this.extendingOfferAppId.set(null);
  }

  private async refreshPanelApps(): Promise<void> {
    const candidate = this.selectedCandidate();
    if (!candidate) return;
    const apps = await this.recruitmentService.getApplicationsByCandidate(candidate.id);
    this.panelApplications.set(apps);
    await this.refreshPanelOffers(apps);
  }

  private async refreshPanelOffers(apps: JobApplication[]): Promise<void> {
    const relevant = apps.filter((a) => a.stage === 'Offer' || a.stage === 'Hired' || a.stage === 'Rejected');
    const results = await Promise.all(relevant.map((a) => this.offerService.getForApplication(a.id)));
    const map: Record<string, Offer | null> = {};
    relevant.forEach((a, i) => (map[a.id] = results[i]));
    this.panelOffers.set(map);
  }

  offerForApp(appId: string): Offer | null {
    return this.panelOffers()[appId] ?? null;
  }

  nextStage(stage: string): string | null {
    const idx = STAGE_ORDER.indexOf(stage);
    return idx >= 0 && idx < STAGE_ORDER.length - 1 ? STAGE_ORDER[idx + 1] : null;
  }

  isTerminal(stage: string): boolean {
    return stage === 'Hired' || stage === 'Rejected';
  }

  appStageTone(stage: string): BadgeTone {
    return STAGE_TONES[stage] ?? 'neutral';
  }

  offerStatusTone(status: string): BadgeTone {
    if (status === 'Accepted') return 'success';
    if (status === 'Declined') return 'danger';
    return 'warning';
  }

  canHire(app: JobApplication): boolean {
    return app.stage === 'Offer' && this.offerForApp(app.id)?.status === 'Accepted';
  }

  sourceLabel(source: string): string {
    return SOURCE_LABELS[source] ?? source;
  }

  async advanceApp(app: JobApplication): Promise<void> {
    const next = this.nextStage(app.stage);
    if (!next) return;
    this.advancingAppId.set(app.id);
    try {
      await this.recruitmentService.advanceStage(app.id, next, null);
      this.confirmingAdvanceAppId.set(null);
      await this.refreshPanelApps();
    } catch {
      this.toast.error('Could not advance this application.');
    } finally {
      this.advancingAppId.set(null);
    }
  }

  startReject(app: JobApplication): void {
    if (!this.rejectReasonDraft[app.id]) this.rejectReasonDraft[app.id] = '';
    this.rejectingAppId.set(app.id);
  }

  cancelReject(): void {
    this.rejectingAppId.set(null);
  }

  async confirmReject(app: JobApplication): Promise<void> {
    this.advancingAppId.set(app.id);
    try {
      await this.recruitmentService.rejectApplication(app.id, this.rejectReasonDraft[app.id]?.trim() || null);
      await this.refreshPanelApps();
      this.rejectingAppId.set(null);
      this.toast.info(`${app.candidateName}'s application rejected.`);
    } catch {
      this.toast.error('Could not reject this application.');
    } finally {
      this.advancingAppId.set(null);
    }
  }

  startHire(app: JobApplication): void {
    this.hireForm = { dateOfJoining: todayIso(), branchId: '', managerId: '' };
    this.hiringAppId.set(app.id);
    this.lazyLoadBranchesAndEmployees();
  }

  cancelHire(): void {
    this.hiringAppId.set(null);
  }

  private async lazyLoadBranchesAndEmployees(): Promise<void> {
    if (this.branchesLoaded) return;
    this.branchesLoaded = true;
    const [branches, employees] = await Promise.all([
      this.branchService.getAll(),
      this.employeeService.getAll(),
    ]);
    this.branches.set(branches);
    this.employees.set(employees);
  }

  async confirmHire(app: JobApplication): Promise<void> {
    this.savingHire.set(true);
    try {
      await this.recruitmentService.hireApplication(app.id, {
        dateOfJoining: this.hireForm.dateOfJoining,
        branchId: this.hireForm.branchId || null,
        managerId: this.hireForm.managerId || null,
      });
      await this.refreshPanelApps();
      this.hiringAppId.set(null);
      this.toast.success(`${app.candidateName} hired. Salary structure created from offered CTC.`);
    } catch {
      this.toast.error('Could not complete hiring — ensure the offer is accepted and try again.');
    } finally {
      this.savingHire.set(false);
    }
  }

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

  startExtendOffer(app: JobApplication): void {
    this.offerForm = {
      offeredCtc: '', proposedStartDate: '', notes: '',
      basicPct: 40, hraPct: 20, specialAllowancePct: 40,
      ltaMonthly: 0, mobileMonthly: 0, petrolMonthly: 0, driverMonthly: 0,
      professionalImprovementMonthly: 0, internetMonthly: 0,
    };
    this.offerLetterFile = null;
    this.extendingOfferAppId.set(app.id);
  }

  cancelExtendOffer(): void {
    this.offerLetterFile = null;
    this.extendingOfferAppId.set(null);
  }

  onOfferLetterSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.offerLetterFile = input.files?.[0] ?? null;
  }

  async confirmExtendOffer(app: JobApplication): Promise<void> {
    const ctc = Number(this.offerForm.offeredCtc);
    if (!ctc || ctc <= 0) return;
    this.savingOffer.set(true);
    try {
      const f = this.offerForm;
      const offerId = await this.offerService.extend({
        jobApplicationId: app.id,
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
      if (this.offerLetterFile) {
        try {
          await this.offerService.uploadLetter(offerId, this.offerLetterFile);
        } catch {
          this.toast.error('Offer extended, but the letter file could not be uploaded.');
        }
      }
      this.offerLetterFile = null;
      await this.refreshPanelApps();
      this.extendingOfferAppId.set(null);
      this.toast.success(`Offer extended to ${app.candidateName}.`);
    } catch {
      this.toast.error('Could not extend that offer.');
    } finally {
      this.savingOffer.set(false);
    }
  }

  async downloadOffer(app: JobApplication): Promise<void> {
    this.downloadingOfferId.set(app.id);
    try {
      await this.offerService.downloadLetter(app.id, `Offer-Letter-${app.candidateName}.pdf`);
    } catch {
      this.toast.error('Could not download the offer letter.');
    } finally {
      this.downloadingOfferId.set(null);
    }
  }

  // ── Interviews in candidate panel ────────────────────────────────────────

  interviewsByApp = signal<Record<string, Interview[]>>({});
  expandedInterviewsAppId = signal<string | null>(null);
  loadingInterviewsAppId = signal<string | null>(null);
  schedulingInterviewAppId = signal<string | null>(null);
  savingInterviewSchedule = signal(false);
  interviewScheduleForm = { interviewerEmployeeId: '', date: '', time: '10:00', roundLabel: '', notes: '' };
  submittingFeedbackInterviewId = signal<string | null>(null);
  interviewFeedbackDraft: Record<string, { rating: number; feedback: string; technicalRating: number; communicationRating: number; problemSolvingRating: number; cultureFitRating: number }> = {};

  interviewerOptions = computed<SelectOption[]>(() =>
    this.employees()
      .filter((e) => e.status === 'Active')
      .map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  );

  interviewsForApp(appId: string): Interview[] {
    return this.interviewsByApp()[appId] ?? [];
  }

  async toggleInterviewsForApp(app: JobApplication): Promise<void> {
    if (this.expandedInterviewsAppId() === app.id) {
      this.expandedInterviewsAppId.set(null);
      return;
    }
    this.expandedInterviewsAppId.set(app.id);
    if (this.interviewsByApp()[app.id]) return;
    this.loadingInterviewsAppId.set(app.id);
    try {
      const interviews = await this.interviewService.getForApplication(app.id);
      this.interviewsByApp.update((m) => ({ ...m, [app.id]: interviews }));
    } finally {
      this.loadingInterviewsAppId.set(null);
    }
  }

  startScheduleInterviewForApp(app: JobApplication): void {
    this.interviewScheduleForm = { interviewerEmployeeId: '', date: todayIso(), time: '10:00', roundLabel: '', notes: '' };
    this.schedulingInterviewAppId.set(app.id);
    this.lazyLoadBranchesAndEmployees();
  }

  cancelScheduleInterviewForApp(): void {
    this.schedulingInterviewAppId.set(null);
  }

  async confirmScheduleInterviewForApp(app: JobApplication): Promise<void> {
    if (!this.interviewScheduleForm.interviewerEmployeeId || !this.interviewScheduleForm.date) return;
    this.savingInterviewSchedule.set(true);
    try {
      const scheduledAt = new Date(`${this.interviewScheduleForm.date}T${this.interviewScheduleForm.time}`).toISOString();
      await this.interviewService.schedule({
        jobApplicationId: app.id,
        interviewerEmployeeId: this.interviewScheduleForm.interviewerEmployeeId,
        scheduledAt,
        roundLabel: this.interviewScheduleForm.roundLabel || null,
        notes: this.interviewScheduleForm.notes.trim() || null,
      });
      const interviews = await this.interviewService.getForApplication(app.id);
      this.interviewsByApp.update((m) => ({ ...m, [app.id]: interviews }));
      this.schedulingInterviewAppId.set(null);
      this.toast.success('Interview scheduled.');
    } catch {
      this.toast.error('Could not schedule that interview.');
    } finally {
      this.savingInterviewSchedule.set(false);
    }
  }

  feedbackForInterview(interview: Interview): { rating: number; feedback: string; technicalRating: number; communicationRating: number; problemSolvingRating: number; cultureFitRating: number } {
    return this.interviewFeedbackDraft[interview.id] ?? (this.interviewFeedbackDraft[interview.id] = { rating: 5, feedback: '', technicalRating: 0, communicationRating: 0, problemSolvingRating: 0, cultureFitRating: 0 });
  }

  async submitFeedbackForInterview(app: JobApplication, interview: Interview): Promise<void> {
    const draft = this.feedbackForInterview(interview);
    if (!draft.feedback.trim()) return;
    this.submittingFeedbackInterviewId.set(interview.id);
    try {
      await this.interviewService.submitFeedback(interview.id, draft.rating, draft.feedback.trim(), {
        technicalRating: draft.technicalRating || null,
        communicationRating: draft.communicationRating || null,
        problemSolvingRating: draft.problemSolvingRating || null,
        cultureFitRating: draft.cultureFitRating || null,
      });
      const interviews = await this.interviewService.getForApplication(app.id);
      this.interviewsByApp.update((m) => ({ ...m, [app.id]: interviews }));
      this.toast.success('Feedback submitted.');
    } catch {
      this.toast.error('Could not submit feedback.');
    } finally {
      this.submittingFeedbackInterviewId.set(null);
    }
  }

  // ── Document requests in candidate panel ─────────────────────────────────

  readonly docTypes = [
    '10th Certificate', '12th Certificate', 'Degree Certificate', 'Post-Graduate Certificate',
    'PAN Card', 'Aadhaar Card', 'Passport', 'Driving Licence',
    'Experience Letter', 'Relieving Letter', 'Payslip (Last 3 months)',
    'Offer Letter (Previous Employer)', 'Photo ID Proof', 'Address Proof',
    'Bank Account Details', 'Medical Certificate',
  ];
  showDocRequestModal = signal(false);
  docRequestForm = { selectedItems: [] as string[], customItems: [] as string[], description: '' };
  customDocDraft = '';
  savingDocRequest = signal(false);
  documentRequests = signal<CandidateDocumentRequest[]>([]);
  loadingDocRequests = signal(false);
  downloadingDocId = signal<string | null>(null);
  removingDocUploadId = signal<string | null>(null);

  private readonly sanitizer = inject(DomSanitizer);
  readonly isPreviewable = isPreviewable;
  readonly isImageFile = isImageFile;
  previewDocMeta = signal<{ id: string; title: string; fileName: string } | null>(null);
  previewDocLoading = signal(false);
  private previewDocRawUrl = signal<string | null>(null);
  previewDocSafeUrl = computed<SafeResourceUrl | null>(() => {
    const url = this.previewDocRawUrl();
    return url ? this.sanitizer.bypassSecurityTrustResourceUrl(url) : null;
  });

  async loadDocRequests(): Promise<void> {
    const candidate = this.selectedCandidate();
    if (!candidate) return;
    this.loadingDocRequests.set(true);
    try {
      const requests = await this.documentRequestService.getDocumentRequests(candidate.id);
      this.documentRequests.set(requests);
    } finally {
      this.loadingDocRequests.set(false);
    }
  }

  toggleDocType(label: string): void {
    const idx = this.docRequestForm.selectedItems.indexOf(label);
    if (idx >= 0) this.docRequestForm.selectedItems.splice(idx, 1);
    else this.docRequestForm.selectedItems.push(label);
  }

  isDocTypeSelected(label: string): boolean {
    return this.docRequestForm.selectedItems.includes(label);
  }

  addCustomDocItem(): void {
    const val = this.customDocDraft.trim();
    if (!val) return;
    const all = [...this.docRequestForm.selectedItems, ...this.docRequestForm.customItems];
    if (all.includes(val)) return;
    this.docRequestForm.customItems.push(val);
    this.customDocDraft = '';
  }

  removeCustomDocItem(item: string): void {
    this.docRequestForm.customItems = this.docRequestForm.customItems.filter((i) => i !== item);
  }

  totalDocCount(): number {
    return this.docRequestForm.selectedItems.length + this.docRequestForm.customItems.length;
  }

  openDocRequestModal(): void {
    this.docRequestForm = { selectedItems: [], customItems: [], description: '' };
    this.customDocDraft = '';
    this.showDocRequestModal.set(true);
  }

  closeDocRequestModal(): void {
    this.showDocRequestModal.set(false);
  }

  async saveDocRequest(): Promise<void> {
    const candidate = this.selectedCandidate();
    const allItems = [...this.docRequestForm.selectedItems, ...this.docRequestForm.customItems];
    if (!candidate || allItems.length === 0) return;
    this.savingDocRequest.set(true);
    try {
      const desc = this.docRequestForm.description.trim() || null;
      await Promise.all(
        allItems.map((title) =>
          this.documentRequestService.createDocumentRequest(candidate.id, title, desc),
        ),
      );
      await this.loadDocRequests();
      this.showDocRequestModal.set(false);
      this.toast.success(`${allItems.length} document request(s) sent to candidate.`);
    } catch {
      this.toast.error('Could not create document request.');
    } finally {
      this.savingDocRequest.set(false);
    }
  }

  async openDocPreview(request: CandidateDocumentRequest): Promise<void> {
    const candidate = this.selectedCandidate();
    if (!candidate || !request.originalFileName) return;
    this.previewDocMeta.set({ id: request.id, title: request.title, fileName: request.originalFileName });
    this.previewDocLoading.set(true);
    this.previewDocRawUrl.set(null);
    try {
      const url = await this.documentRequestService.getDocumentBlobUrl(candidate.id, request.id, request.originalFileName);
      this.previewDocRawUrl.set(url);
    } catch {
      this.toast.error('Could not load document preview.');
      this.previewDocMeta.set(null);
    } finally {
      this.previewDocLoading.set(false);
    }
  }

  async downloadPreviewedDoc(): Promise<void> {
    const meta = this.previewDocMeta();
    const candidate = this.selectedCandidate();
    if (!meta || !candidate) return;
    try {
      await this.documentRequestService.downloadDocument(candidate.id, meta.id, meta.fileName);
    } catch {
      this.toast.error('Could not download that document.');
    }
  }

  closeDocPreview(): void {
    const url = this.previewDocRawUrl();
    if (url) URL.revokeObjectURL(url);
    this.previewDocMeta.set(null);
    this.previewDocRawUrl.set(null);
  }

  async removeDocumentUpload(request: CandidateDocumentRequest): Promise<void> {
    const candidate = this.selectedCandidate();
    if (!candidate) return;
    this.removingDocUploadId.set(request.id);
    try {
      await this.documentRequestService.removeUpload(candidate.id, request.id);
      await this.loadDocRequests();
      this.toast.info('Upload removed — candidate can re-upload.');
    } catch {
      this.toast.error('Could not remove that upload.');
    } finally {
      this.removingDocUploadId.set(null);
    }
  }

  async downloadDocument(request: CandidateDocumentRequest): Promise<void> {
    if (!request.originalFileName) return;
    const candidate = this.selectedCandidate();
    if (!candidate) return;
    this.downloadingDocId.set(request.id);
    try {
      await this.documentRequestService.downloadDocument(candidate.id, request.id, request.originalFileName);
    } catch {
      this.toast.error('Could not download that document.');
    } finally {
      this.downloadingDocId.set(null);
    }
  }
}
