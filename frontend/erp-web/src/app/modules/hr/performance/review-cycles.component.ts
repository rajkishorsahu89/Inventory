import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Review } from '../../ess/ess.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { LaunchReviewCycleResult, PeerReview, ReviewCycleService, ReviewTemplate } from './review-cycle.service';

export interface ReviewCycleGroup {
  periodStart: string;
  periodEnd: string;
  reviews: Review[];
  total: number;
  submitted: number;
  draft: number;
  acknowledged: number;
  avgRating: number | null;
}

function groupByCycle(reviews: Review[]): ReviewCycleGroup[] {
  const map = new Map<string, Review[]>();
  for (const r of reviews) {
    const key = `${r.periodStart}__${r.periodEnd}`;
    const list = map.get(key) ?? [];
    list.push(r);
    map.set(key, list);
  }
  return [...map.entries()]
    .map(([, list]) => {
      const submitted = list.filter((r) => r.status === 'Submitted').length;
      const draft = list.filter((r) => r.status === 'Draft').length;
      const acknowledged = list.filter((r) => r.status === 'Acknowledged').length;
      const rated = list.filter((r) => r.overallRating !== null);
      const avgRating = rated.length > 0
        ? rated.reduce((s, r) => s + (r.overallRating ?? 0), 0) / rated.length
        : null;
      return {
        periodStart: list[0].periodStart,
        periodEnd: list[0].periodEnd,
        reviews: list,
        total: list.length,
        submitted,
        draft,
        acknowledged,
        avgRating,
      };
    })
    .sort((a, b) => (a.periodStart < b.periodStart ? 1 : -1));
}

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'warning',
  Submitted: 'primary',
  Acknowledged: 'success',
};

@Component({
  selector: 'app-review-cycles',
  standalone: true,
  imports: [
    DatePipe, DecimalPipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './review-cycles.component.html',
})
export class ReviewCyclesComponent implements OnInit {
  private readonly reviewCycleService = inject(ReviewCycleService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  form = { periodStart: todayIso(), periodEnd: todayIso() };
  launching = signal(false);
  lastResult = signal<LaunchReviewCycleResult | null>(null);

  loading = signal(true);
  allReviews = signal<Review[]>([]);
  cycleGroups = computed(() => groupByCycle(this.allReviews()));

  expandedCycle = signal<string | null>(null);

  // Templates
  templates = signal<ReviewTemplate[]>([]);
  templatesLoading = signal(false);
  showTemplateForm = signal(false);
  creatingTemplate = signal(false);
  templateForm = { name: '', questionsText: '' };

  // Peer reviews
  employees = signal<Employee[]>([]);
  expandedReviewId = signal<string | null>(null);
  peerReviewsMap = signal<Record<string, PeerReview[]>>({});
  peerReviewsLoading = signal<Record<string, boolean>>({});
  nominateModal = signal<{ reviewId: string; revieweeName: string } | null>(null);
  nominateEmployeeId = signal('');
  nominating = signal(false);
  submitPeerModal = signal<{ peerReview: PeerReview } | null>(null);
  peerSubmitForm = { rating: 0, comments: '' };
  submittingPeer = signal(false);

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map(e => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  async ngOnInit(): Promise<void> {
    await Promise.all([this.loadReviews(), this.loadTemplates(), this.loadEmployees()]);
  }

  async loadEmployees(): Promise<void> {
    try {
      this.employees.set(await this.employeeService.getAll());
    } catch { /* non-fatal */ }
  }

  async loadReviews(): Promise<void> {
    this.loading.set(true);
    try {
      this.allReviews.set(await this.reviewCycleService.getAll());
    } catch {
      this.allReviews.set([]);
    } finally {
      this.loading.set(false);
    }
  }

  async loadTemplates(): Promise<void> {
    this.templatesLoading.set(true);
    try {
      this.templates.set(await this.reviewCycleService.getTemplates());
    } catch {
      this.templates.set([]);
    } finally {
      this.templatesLoading.set(false);
    }
  }

  toggleTemplateForm(): void {
    this.showTemplateForm.update(v => !v);
    if (!this.showTemplateForm()) {
      this.templateForm = { name: '', questionsText: '' };
    }
  }

  async createTemplate(): Promise<void> {
    const name = this.templateForm.name.trim();
    const questions = this.templateForm.questionsText
      .split('\n')
      .map(q => q.trim())
      .filter(q => q.length > 0);
    if (!name || questions.length === 0) return;

    this.creatingTemplate.set(true);
    try {
      await this.reviewCycleService.createTemplate({ name, questions });
      this.templateForm = { name: '', questionsText: '' };
      this.showTemplateForm.set(false);
      await this.loadTemplates();
    } catch (err) {
      console.error('Could not create template', err);
    } finally {
      this.creatingTemplate.set(false);
    }
  }

  cycleKey(group: ReviewCycleGroup): string {
    return `${group.periodStart}__${group.periodEnd}`;
  }

  toggleExpand(key: string): void {
    this.expandedCycle.set(this.expandedCycle() === key ? null : key);
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  async toggleReviewExpand(review: Review): Promise<void> {
    if (this.expandedReviewId() === review.id) {
      this.expandedReviewId.set(null);
      return;
    }
    this.expandedReviewId.set(review.id);
    if (!this.peerReviewsMap()[review.id]) {
      await this.loadPeerReviews(review.id);
    }
  }

  async loadPeerReviews(reviewId: string): Promise<void> {
    this.peerReviewsLoading.update(m => ({ ...m, [reviewId]: true }));
    try {
      const peers = await this.reviewCycleService.getPeerReviews(reviewId);
      this.peerReviewsMap.update(m => ({ ...m, [reviewId]: peers }));
    } finally {
      this.peerReviewsLoading.update(m => ({ ...m, [reviewId]: false }));
    }
  }

  openNominateModal(review: Review): void {
    this.nominateModal.set({ reviewId: review.id, revieweeName: review.employeeName });
    this.nominateEmployeeId.set('');
  }

  closeNominateModal(): void {
    this.nominateModal.set(null);
  }

  async confirmNominate(): Promise<void> {
    const modal = this.nominateModal();
    if (!modal || !this.nominateEmployeeId()) return;
    this.nominating.set(true);
    try {
      await this.reviewCycleService.nominatePeer(modal.reviewId, this.nominateEmployeeId());
      this.toast.success('Peer reviewer nominated.');
      this.nominateModal.set(null);
      await this.loadPeerReviews(modal.reviewId);
    } catch {
      this.toast.error('Could not nominate this reviewer.');
    } finally {
      this.nominating.set(false);
    }
  }

  openSubmitPeerModal(peerReview: PeerReview): void {
    this.submitPeerModal.set({ peerReview });
    this.peerSubmitForm = { rating: 0, comments: '' };
  }

  closeSubmitPeerModal(): void {
    this.submitPeerModal.set(null);
  }

  async confirmSubmitPeer(): Promise<void> {
    const modal = this.submitPeerModal();
    if (!modal || this.peerSubmitForm.rating < 1 || !this.peerSubmitForm.comments.trim()) return;
    this.submittingPeer.set(true);
    try {
      await this.reviewCycleService.submitPeerReview(modal.peerReview.id, this.peerSubmitForm.rating, this.peerSubmitForm.comments.trim());
      this.toast.success('Peer review submitted.');
      this.submitPeerModal.set(null);
      await this.loadPeerReviews(modal.peerReview.parentReviewId);
    } catch {
      this.toast.error('Could not submit peer review.');
    } finally {
      this.submittingPeer.set(false);
    }
  }

  peerReviews(reviewId: string): PeerReview[] {
    return this.peerReviewsMap()[reviewId] ?? [];
  }

  isPeerReviewsLoading(reviewId: string): boolean {
    return this.peerReviewsLoading()[reviewId] ?? false;
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') return err.error.error;
    return null;
  }

  async launch(): Promise<void> {
    if (!this.form.periodStart || !this.form.periodEnd) return;

    this.launching.set(true);
    this.lastResult.set(null);
    try {
      const result = await this.reviewCycleService.launch(this.form);
      this.lastResult.set(result);
      await this.loadReviews();
    } catch (err) {
      this.lastResult.set(null);
      const msg = this.extractErrorMessage(err) ?? 'Could not launch this review cycle.';
      console.error(msg);
    } finally {
      this.launching.set(false);
    }
  }
}
