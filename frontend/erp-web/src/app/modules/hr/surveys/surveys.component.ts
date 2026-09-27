import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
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
    DatePipe, DecimalPipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './surveys.component.html',
})
export class SurveysComponent implements OnInit {
  private readonly surveyService = inject(SurveyService);
  private readonly toast = inject(ToastService);

  readonly statusFilterOptions = STATUS_FILTER_OPTIONS;

  surveys = signal<Survey[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  statusFilter = signal<StatusFilter>('All');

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
  surveyForm = { title: '', description: '' };

  expandedSurveyId = signal<string | null>(null);
  resultsBySurvey = signal<Record<string, SurveyResults>>({});

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.surveys.set(await this.surveyService.getAll());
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

  openAddModal(): void {
    this.surveyForm = { title: '', description: '' };
    this.showAddModal.set(true);
  }

  closeAddModal(): void {
    this.showAddModal.set(false);
  }

  async addSurvey(): Promise<void> {
    if (!this.surveyForm.title.trim()) return;

    this.savingSurvey.set(true);
    try {
      await this.surveyService.create({ title: this.surveyForm.title.trim(), description: this.surveyForm.description.trim() || null });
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
}
