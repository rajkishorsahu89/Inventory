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
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Review } from '../../ess/ess.service';
import { LaunchReviewCycleResult, ReviewCycleService } from './review-cycle.service';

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
    IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './review-cycles.component.html',
})
export class ReviewCyclesComponent implements OnInit {
  private readonly reviewCycleService = inject(ReviewCycleService);

  form = { periodStart: todayIso(), periodEnd: todayIso() };
  launching = signal(false);
  lastResult = signal<LaunchReviewCycleResult | null>(null);

  loading = signal(true);
  allReviews = signal<Review[]>([]);
  cycleGroups = computed(() => groupByCycle(this.allReviews()));

  expandedCycle = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    await this.loadReviews();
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

  cycleKey(group: ReviewCycleGroup): string {
    return `${group.periodStart}__${group.periodEnd}`;
  }

  toggleExpand(key: string): void {
    this.expandedCycle.set(this.expandedCycle() === key ? null : key);
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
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
