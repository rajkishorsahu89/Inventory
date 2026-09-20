import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Survey, SurveyResults, SurveyService } from './survey.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral',
  Published: 'success',
  Closed: 'warning',
};

@Component({
  selector: 'app-surveys',
  standalone: true,
  imports: [DatePipe, DecimalPipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './surveys.component.html',
})
export class SurveysComponent implements OnInit {
  private readonly surveyService = inject(SurveyService);
  private readonly toast = inject(ToastService);

  surveys = signal<Survey[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);

  addingSurvey = signal(false);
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

  async addSurvey(): Promise<void> {
    if (!this.surveyForm.title.trim()) return;

    this.savingSurvey.set(true);
    try {
      await this.surveyService.create({ title: this.surveyForm.title.trim(), description: this.surveyForm.description.trim() || null });
      this.surveyForm = { title: '', description: '' };
      this.addingSurvey.set(false);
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
