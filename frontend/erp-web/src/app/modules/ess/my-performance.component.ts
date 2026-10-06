import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { EssService, Goal, Review } from './ess.service';

const GOAL_STATUS_TONES: Record<string, BadgeTone> = {
  Active: 'primary',
  Completed: 'success',
  Cancelled: 'neutral',
};

const REVIEW_STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'warning',
  Submitted: 'primary',
  Acknowledged: 'success',
};

function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-my-performance',
  standalone: true,
  imports: [
    DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './my-performance.component.html',
})
export class MyPerformanceComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  goals = signal<Goal[]>([]);
  reviews = signal<Review[]>([]);

  // Goal modal
  showGoalModal = signal(false);
  submittingGoal = signal(false);
  goalFormError = signal('');
  goalForm = { title: '', description: '', dueDate: '' };

  // Progress modal
  showProgressModal = signal(false);
  selectedGoal = signal<Goal | null>(null);
  progressDraft = signal(0);
  updatingProgress = signal(false);

  // Cancel goal
  cancellingGoalId = signal<string | null>(null);

  // Self-assessment modal
  showAssessModal = signal(false);
  selectedReview = signal<Review | null>(null);
  assessForm = { selfRating: 0, selfComments: '' };
  submittingAssess = signal(false);
  assessFormError = signal('');

  // Acknowledge modal
  showAckModal = signal(false);
  selectedAckReview = signal<Review | null>(null);
  ackCommentsDraft = '';
  submittingAck = signal(false);

  readonly todayIso = todayIso();

  activeGoals = computed(() => this.goals().filter((g) => g.status === 'Active'));
  completedGoals = computed(() => this.goals().filter((g) => g.status === 'Completed'));
  pendingReviews = computed(() =>
    this.reviews().filter((r) => r.status === 'Draft' || r.status === 'Submitted'),
  );
  avgRating = computed(() => {
    const rated = this.reviews().filter((r) => r.overallRating !== null);
    if (rated.length === 0) return '—';
    const avg = rated.reduce((s, r) => s + (r.overallRating ?? 0), 0) / rated.length;
    return avg.toFixed(1);
  });

  async ngOnInit(): Promise<void> {
    await Promise.all([this.refreshGoals(), this.refreshReviews()]);
    this.loading.set(false);
  }

  private async refreshGoals(): Promise<void> {
    this.goals.set(await this.ess.getMyGoals());
  }

  private async refreshReviews(): Promise<void> {
    this.reviews.set(await this.ess.getMyReviews());
  }

  // ── Goals ────────────────────────────────────────────────────────────────

  openGoalModal(): void {
    this.goalForm = { title: '', description: '', dueDate: '' };
    this.goalFormError.set('');
    this.showGoalModal.set(true);
  }

  closeGoalModal(): void {
    this.showGoalModal.set(false);
  }

  async submitGoal(): Promise<void> {
    if (!this.goalForm.title.trim()) {
      this.goalFormError.set('Title is required.');
      return;
    }
    this.submittingGoal.set(true);
    this.goalFormError.set('');
    try {
      await this.ess.createGoal({
        title: this.goalForm.title.trim(),
        description: this.goalForm.description.trim() || null,
        dueDate: this.goalForm.dueDate || null,
      });
      this.toast.success('Goal created.');
      this.closeGoalModal();
      await this.refreshGoals();
    } catch (err) {
      const msg = err instanceof HttpErrorResponse && typeof err.error?.error === 'string'
        ? err.error.error
        : 'Could not create goal.';
      this.goalFormError.set(msg);
    } finally {
      this.submittingGoal.set(false);
    }
  }

  openProgressModal(goal: Goal): void {
    this.selectedGoal.set(goal);
    this.progressDraft.set(goal.progressPercent);
    this.showProgressModal.set(true);
  }

  closeProgressModal(): void {
    this.showProgressModal.set(false);
    this.selectedGoal.set(null);
  }

  async saveProgress(): Promise<void> {
    const goal = this.selectedGoal();
    if (!goal) return;
    this.updatingProgress.set(true);
    try {
      await this.ess.updateGoalProgress(goal.id, this.progressDraft());
      this.toast.success('Progress updated.');
      this.closeProgressModal();
      await this.refreshGoals();
    } catch {
      this.toast.error('Could not update progress.');
    } finally {
      this.updatingProgress.set(false);
    }
  }

  async cancelGoal(goal: Goal): Promise<void> {
    this.cancellingGoalId.set(goal.id);
    try {
      await this.ess.cancelGoal(goal.id);
      this.toast.info('Goal cancelled.');
      await this.refreshGoals();
    } catch {
      this.toast.error('Could not cancel goal.');
    } finally {
      this.cancellingGoalId.set(null);
    }
  }

  goalStatusTone(status: string): BadgeTone {
    return GOAL_STATUS_TONES[status] ?? 'neutral';
  }

  // ── Reviews ──────────────────────────────────────────────────────────────

  canSelfAssess(review: Review): boolean {
    return review.status === 'Draft' && review.selfAssessedAt === null;
  }

  canAcknowledge(review: Review): boolean {
    return review.status === 'Submitted' && review.acknowledgedAt === null;
  }

  openAssessModal(review: Review): void {
    this.selectedReview.set(review);
    this.assessForm = { selfRating: review.selfRating ?? 0, selfComments: review.selfComments ?? '' };
    this.assessFormError.set('');
    this.showAssessModal.set(true);
  }

  closeAssessModal(): void {
    this.showAssessModal.set(false);
    this.selectedReview.set(null);
  }

  async submitSelfAssessment(): Promise<void> {
    const review = this.selectedReview();
    if (!review) return;
    if (!this.assessForm.selfRating) {
      this.assessFormError.set('Please select a rating.');
      return;
    }
    this.submittingAssess.set(true);
    this.assessFormError.set('');
    try {
      await this.ess.submitSelfAssessment(review.id, this.assessForm.selfRating, this.assessForm.selfComments.trim() || null);
      this.toast.success('Self-assessment submitted.');
      this.closeAssessModal();
      await this.refreshReviews();
    } catch (err) {
      const msg = err instanceof HttpErrorResponse && typeof err.error?.error === 'string'
        ? err.error.error
        : 'Could not submit assessment.';
      this.assessFormError.set(msg);
    } finally {
      this.submittingAssess.set(false);
    }
  }

  openAckModal(review: Review): void {
    this.selectedAckReview.set(review);
    this.ackCommentsDraft = review.employeeComments ?? '';
    this.showAckModal.set(true);
  }

  closeAckModal(): void {
    this.showAckModal.set(false);
    this.selectedAckReview.set(null);
  }

  async acknowledgeReview(): Promise<void> {
    const review = this.selectedAckReview();
    if (!review) return;
    this.submittingAck.set(true);
    try {
      await this.ess.acknowledgeReview(review.id, this.ackCommentsDraft.trim() || null);
      this.toast.success('Review acknowledged.');
      this.closeAckModal();
      await this.refreshReviews();
    } catch {
      this.toast.error('Could not acknowledge review.');
    } finally {
      this.submittingAck.set(false);
    }
  }

  reviewStatusTone(status: string): BadgeTone {
    return REVIEW_STATUS_TONES[status] ?? 'neutral';
  }

  ratingStars(rating: number | null): number[] {
    return rating ? [1, 2, 3, 4, 5] : [];
  }

  setAssessRating(r: number): void {
    this.assessForm.selfRating = r;
  }
}
