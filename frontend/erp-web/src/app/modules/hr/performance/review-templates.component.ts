import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { ReviewCycleService, ReviewTemplate } from './review-cycle.service';

@Component({
  selector: 'app-review-templates',
  standalone: true,
  imports: [
    DatePipe, FormsModule, ButtonComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './review-templates.component.html',
})
export class ReviewTemplatesComponent implements OnInit {
  private readonly service = inject(ReviewCycleService);
  private readonly toast = inject(ToastService);

  templates = signal<ReviewTemplate[]>([]);
  loading = signal(true);
  saving = signal(false);

  showModal = signal(false);
  expandedId = signal<string | null>(null);
  totalQuestions = computed(() => this.templates().reduce((acc, t) => acc + t.questions.length, 0));

  form = { name: '', questions: [''] };

  readonly breadcrumbs = [
    { label: 'HR', routerLink: '/hr/dashboard' },
    { label: 'Review Cycles', routerLink: '/hr/review-cycles' },
    { label: 'Templates' },
  ];

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  private async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.templates.set(await this.service.getTemplates());
    } finally {
      this.loading.set(false);
    }
  }

  openModal(): void {
    this.form = { name: '', questions: [''] };
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
  }

  addQuestion(): void {
    this.form.questions = [...this.form.questions, ''];
  }

  removeQuestion(index: number): void {
    if (this.form.questions.length <= 1) return;
    this.form.questions = this.form.questions.filter((_, i) => i !== index);
  }

  updateQuestion(index: number, value: string): void {
    const updated = [...this.form.questions];
    updated[index] = value;
    this.form.questions = updated;
  }

  async save(): Promise<void> {
    const questions = this.form.questions.map((q) => q.trim()).filter(Boolean);
    if (!this.form.name.trim() || questions.length === 0) return;

    this.saving.set(true);
    try {
      await this.service.createTemplate({ name: this.form.name.trim(), questions });
      this.toast.success('Template created.');
      this.closeModal();
      await this.load();
    } catch {
      this.toast.error('Could not create template.');
    } finally {
      this.saving.set(false);
    }
  }

  toggleExpand(id: string): void {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }
}
