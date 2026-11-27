import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { EssService, Goal } from './ess.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Active: 'primary',
  Completed: 'success',
  Cancelled: 'neutral',
};

function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-my-goals',
  standalone: true,
  imports: [DatePipe, FormsModule, BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './my-goals.component.html',
})
export class MyGoalsComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  saving = signal(false);
  goals = signal<Goal[]>([]);

  showForm = signal(false);
  formError = signal('');
  form = signal({ title: '', description: '', dueDate: '' });

  showProgressModal = signal(false);
  selectedGoal = signal<Goal | null>(null);
  progressDraft = signal(0);
  updatingProgress = signal(false);

  cancellingId = signal<string | null>(null);

  readonly todayIso = todayIso();

  activeGoals = computed(() => this.goals().filter((g) => g.status === 'Active'));
  completedGoals = computed(() => this.goals().filter((g) => g.status === 'Completed'));
  cancelledGoals = computed(() => this.goals().filter((g) => g.status === 'Cancelled'));

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  async ngOnInit(): Promise<void> {
    this.goals.set(await this.ess.getMyGoals());
    this.loading.set(false);
  }

  openCreate(): void {
    this.form.set({ title: '', description: '', dueDate: '' });
    this.formError.set('');
    this.showForm.set(true);
  }

  async save(): Promise<void> {
    if (!this.form().title.trim()) { this.formError.set('Title is required.'); return; }
    this.saving.set(true);
    this.formError.set('');
    try {
      await this.ess.createGoal({
        title: this.form().title.trim(),
        description: this.form().description.trim() || null,
        dueDate: this.form().dueDate || null,
      });
      this.toast.success('Goal created.');
      this.showForm.set(false);
      this.goals.set(await this.ess.getMyGoals());
    } catch (err) {
      const msg = err instanceof HttpErrorResponse && typeof err.error?.error === 'string' ? err.error.error : 'Could not create goal.';
      this.formError.set(msg);
    } finally {
      this.saving.set(false);
    }
  }

  openProgress(g: Goal): void {
    this.selectedGoal.set(g);
    this.progressDraft.set(g.progressPercent);
    this.showProgressModal.set(true);
  }

  async updateProgress(): Promise<void> {
    const g = this.selectedGoal();
    if (!g) return;
    this.updatingProgress.set(true);
    try {
      await this.ess.updateGoalProgress(g.id, this.progressDraft());
      this.toast.success('Progress updated.');
      this.showProgressModal.set(false);
      this.goals.set(await this.ess.getMyGoals());
    } catch {
      this.toast.error('Could not update progress.');
    } finally {
      this.updatingProgress.set(false);
    }
  }

  async cancel(g: Goal): Promise<void> {
    this.cancellingId.set(g.id);
    try {
      await this.ess.cancelGoal(g.id);
      this.toast.success('Goal cancelled.');
      this.goals.set(await this.ess.getMyGoals());
    } catch {
      this.toast.error('Could not cancel goal.');
    } finally {
      this.cancellingId.set(null);
    }
  }
}
