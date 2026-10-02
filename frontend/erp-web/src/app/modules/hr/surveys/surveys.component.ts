import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChartData, ChartConfiguration } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Branch, BranchService } from '../branches/branch.service';
import { Department, DepartmentService } from '../departments/department.service';
import { Survey, SurveyResults, SurveyService } from './survey.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral',
  Published: 'success',
  Closed: 'warning',
};

// One icon + tone per status, same treatment as Assets' category icons.
const STATUS_VISUALS: Record<string, { icon: IconName; badgeClass: string }> = {
  Draft: { icon: 'pencil', badgeClass: 'bg-surface-hover text-fg-muted' },
  Published: { icon: 'check-circle', badgeClass: 'bg-success-bg text-success' },
  Closed: { icon: 'x-circle', badgeClass: 'bg-warning-bg text-warning' },
};
const DEFAULT_STATUS_VISUAL = STATUS_VISUALS['Draft'];

type StatusFilter = 'All' | 'Draft' | 'Published' | 'Closed';

const STATUS_FILTER_OPTIONS: { value: StatusFilter; label: string }[] = [
  { value: 'All', label: 'All' },
  { value: 'Draft', label: 'Draft' },
  { value: 'Published', label: 'Published' },
  { value: 'Closed', label: 'Closed' },
];

@Component({
  selector: 'app-surveys',
  standalone: true,
  imports: [
    DatePipe, DecimalPipe, FormsModule, BaseChartDirective,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent,
    TableToolbarComponent,
  ],
  templateUrl: './surveys.component.html',
})
export class SurveysComponent implements OnInit {
  private readonly surveyService = inject(SurveyService);
  private readonly departmentService = inject(DepartmentService);
  private readonly branchService = inject(BranchService);
  private readonly toast = inject(ToastService);

  readonly statusFilterOptions = STATUS_FILTER_OPTIONS;

  surveys = signal<Survey[]>([]);
  departments = signal<Department[]>([]);
  branches = signal<Branch[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  departmentOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Whole org' },
    ...this.departments().map((d) => ({ value: d.id, label: d.name })),
  ]);

  branchOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Every branch' },
    ...this.branches().map((b) => ({ value: b.id, label: b.name })),
  ]);

  totalCount = computed(() => this.surveys().length);
  draftCount = computed(() => this.surveys().filter((s) => s.status === 'Draft').length);
  publishedCount = computed(() => this.surveys().filter((s) => s.status === 'Published').length);
  closedCount = computed(() => this.surveys().filter((s) => s.status === 'Closed').length);

  filteredSurveys = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.surveys().filter((s) => {
      if (status !== 'All' && s.status !== status) return false;
      if (!term) return true;
      return `${s.title} ${s.description ?? ''}`.toLowerCase().includes(term);
    });
  });

  showAddModal = signal(false);
  savingSurvey = signal(false);
  surveyForm = {
    title: '', description: '', question: '',
    questions: [''] as string[],
    departmentId: '', branchId: '', scheduledCloseDate: '',
  };

  expandedSurveyId = signal<string | null>(null);
  resultsBySurvey = signal<Record<string, SurveyResults>>({});

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [surveys, departments, branches] = await Promise.all([
        this.surveyService.getAll(),
        this.departmentService.getAll(),
        this.branchService.getAll(),
      ]);
      this.surveys.set(surveys);
      this.departments.set(departments);
      this.branches.set(branches);
    } finally {
      this.loading.set(false);
    }
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  statusVisual(status: string): { icon: IconName; badgeClass: string } {
    return STATUS_VISUALS[status] ?? DEFAULT_STATUS_VISUAL;
  }

  // Null when the survey has no targeting at all — the row simply omits the
  // audience line rather than showing "Whole org" for every single survey.
  targetingLabel(survey: Survey): string | null {
    if (!survey.departmentName && !survey.branchName) return null;
    return [survey.departmentName, survey.branchName].filter(Boolean).join(' · ');
  }

  openAddModal(): void {
    this.surveyForm = { title: '', description: '', question: '', questions: [''], departmentId: '', branchId: '', scheduledCloseDate: '' };
    this.showAddModal.set(true);
  }

  closeAddModal(): void {
    this.showAddModal.set(false);
  }

  addQuestion(): void {
    this.surveyForm.questions = [...this.surveyForm.questions, ''];
  }

  removeQuestion(index: number): void {
    this.surveyForm.questions = this.surveyForm.questions.filter((_, i) => i !== index);
    if (this.surveyForm.questions.length === 0) this.surveyForm.questions = [''];
  }

  trackByIndex(index: number): number {
    return index;
  }

  async addSurvey(): Promise<void> {
    if (!this.surveyForm.title.trim()) return;

    const questions = this.surveyForm.questions.map((q) => q.trim()).filter(Boolean);

    this.savingSurvey.set(true);
    try {
      await this.surveyService.create({
        title: this.surveyForm.title.trim(),
        description: this.surveyForm.description.trim() || null,
        question: questions.length === 0 ? this.surveyForm.question.trim() || null : null,
        questions,
        departmentId: this.surveyForm.departmentId || null,
        branchId: this.surveyForm.branchId || null,
        scheduledCloseDate: this.surveyForm.scheduledCloseDate || null,
      });
      this.showAddModal.set(false);
      await this.refresh();
      this.toast.success('Survey created as a draft.');
    } catch {
      this.toast.error('Could not create this survey.');
    } finally {
      this.savingSurvey.set(false);
    }
  }

  async publish(survey: Survey): Promise<void> {
    this.actingId.set(survey.id);
    try {
      await this.surveyService.publish(survey.id);
      await this.refresh();
      this.toast.success(`${survey.title} published — employees can now respond.`);
    } catch {
      this.toast.error('Could not publish this survey.');
    } finally {
      this.actingId.set(null);
    }
  }

  async close(survey: Survey): Promise<void> {
    this.actingId.set(survey.id);
    try {
      await this.surveyService.close(survey.id);
      await this.refresh();
      this.toast.info(`${survey.title} closed.`);
    } catch {
      this.toast.error('Could not close this survey.');
    } finally {
      this.actingId.set(null);
    }
  }

  async toggleResults(survey: Survey): Promise<void> {
    if (this.expandedSurveyId() === survey.id) {
      this.expandedSurveyId.set(null);
      return;
    }

    this.expandedSurveyId.set(survey.id);
    if (!this.resultsBySurvey()[survey.id]) {
      try {
        const results = await this.surveyService.getResults(survey.id);
        this.resultsBySurvey.update((byId) => ({ ...byId, [survey.id]: results }));
      } catch {
        this.toast.error('Could not load results for this survey.');
      }
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  resultShare(count: number, total: number): number {
    return total === 0 ? 0 : (count / total) * 100;
  }

  scoreDistributionChartData(dist: number[]): ChartData<'bar'> {
    const colors = dist.map((_, i) =>
      i >= 9 ? '#16a34a' : i >= 7 ? '#d97706' : '#ef4444'
    );
    return {
      labels: ['0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '10'],
      datasets: [{
        label: 'Responses',
        data: dist,
        backgroundColor: colors,
        borderRadius: 3,
        maxBarThickness: 28,
      }],
    };
  }

  readonly scoreDistributionChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false } },
      y: { ticks: { precision: 0 }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
    },
  };
}
