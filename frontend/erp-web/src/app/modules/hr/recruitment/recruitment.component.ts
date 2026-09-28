import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { RichHtmlEditorComponent } from '@richhtmleditor/angular';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { HumanizeStatusPipe } from '../../../shared/pipes/humanize-status.pipe';
import { AuthService } from '../../../core/auth/auth.service';
import { ThemeService } from '../../../core/theme/theme.service';
import { ToastService } from '../../../core/toast/toast.service';
import { Department, DepartmentService } from '../departments/department.service';
import { Designation, DesignationService } from '../designations/designation.service';
import { Candidate, JobPosting, RecruitmentService } from './recruitment.service';

type RecruitmentTab = 'postings' | 'candidates';
type PostingStatusFilter = 'all' | 'Open' | 'Closed';
const PAGE_SIZE = 20;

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
    FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    HumanizeStatusPipe, IconComponent, InputComponent, PageHeaderComponent, PaginationComponent, RichHtmlEditorComponent,
    SelectComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './recruitment.component.html',
})
export class RecruitmentComponent implements OnInit {
  private readonly recruitmentService = inject(RecruitmentService);
  private readonly departmentService = inject(DepartmentService);
  private readonly designationService = inject(DesignationService);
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

  async togglePosting(posting: JobPosting): Promise<void> {
    this.togglingPostingId.set(posting.id);
    try {
      if (posting.status === 'Open') {
        await this.recruitmentService.closeJobPosting(posting.id);
      } else {
        await this.recruitmentService.reopenJobPosting(posting.id);
      }
      this.postings.set(await this.recruitmentService.getJobPostings());
    } catch {
      this.toast.error('Could not update that job posting.');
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
}
