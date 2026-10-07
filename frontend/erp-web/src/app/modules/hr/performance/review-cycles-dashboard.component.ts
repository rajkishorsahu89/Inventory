import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Review } from '../../ess/ess.service';
import { ReviewCycleService } from './review-cycle.service';

const OVERDUE_DAYS = 14;

interface CycleGroup {
  periodStart: string;
  periodEnd: string;
  total: number;
  draft: number;
  submitted: number;
  acknowledged: number;
  avgRating: number | null;
  selfAssessmentRate: number;
}

@Component({
  selector: 'app-review-cycles-dashboard',
  standalone: true,
  imports: [
    DatePipe, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './review-cycles-dashboard.component.html',
})
export class ReviewCyclesDashboardComponent implements OnInit {
  private readonly reviewCycleService = inject(ReviewCycleService);

  loading = signal(true);
  reviews = signal<Review[]>([]);

  // KPIs
  readonly pendingSelfAssessment = computed(() =>
    this.reviews().filter((r) => r.status === 'Draft' && !r.selfAssessedAt),
  );
  readonly pendingManagerReview = computed(() =>
    this.reviews().filter((r) => r.status === 'Draft' && r.selfAssessedAt),
  );
  readonly submitted = computed(() => this.reviews().filter((r) => r.status === 'Submitted'));
  readonly acknowledged = computed(() => this.reviews().filter((r) => r.status === 'Acknowledged'));

  readonly overallAvgRating = computed(() => {
    const rated = this.reviews().filter((r) => r.overallRating !== null);
    if (rated.length === 0) return null;
    return (rated.reduce((s, r) => s + r.overallRating!, 0) / rated.length).toFixed(1);
  });

  // Overdue: submitted > OVERDUE_DAYS ago, not yet acknowledged
  readonly overdueReviews = computed(() => {
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() - OVERDUE_DAYS);
    return this.reviews()
      .filter((r) => r.status === 'Submitted' && r.submittedAt && new Date(r.submittedAt) < cutoff)
      .sort((a, b) => (a.submittedAt! < b.submittedAt! ? -1 : 1));
  });

  // Group reviews by period
  readonly cycleGroups = computed<CycleGroup[]>(() => {
    const map = new Map<string, Review[]>();
    for (const r of this.reviews()) {
      const key = `${r.periodStart}__${r.periodEnd}`;
      if (!map.has(key)) map.set(key, []);
      map.get(key)!.push(r);
    }
    return [...map.entries()]
      .map(([key, revs]) => {
        const [periodStart, periodEnd] = key.split('__');
        const rated = revs.filter((r) => r.overallRating !== null);
        const selfDone = revs.filter((r) => r.selfAssessedAt !== null).length;
        return {
          periodStart,
          periodEnd,
          total: revs.length,
          draft: revs.filter((r) => r.status === 'Draft').length,
          submitted: revs.filter((r) => r.status === 'Submitted').length,
          acknowledged: revs.filter((r) => r.status === 'Acknowledged').length,
          avgRating: rated.length > 0
            ? Math.round((rated.reduce((s, r) => s + r.overallRating!, 0) / rated.length) * 10) / 10
            : null,
          selfAssessmentRate: revs.length > 0 ? Math.round((selfDone / revs.length) * 100) : 0,
        };
      })
      .sort((a, b) => b.periodStart.localeCompare(a.periodStart));
  });

  // Status distribution doughnut
  readonly statusChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: ['Draft (pending self-assess)', 'Draft (pending manager)', 'Submitted', 'Acknowledged'],
    datasets: [{
      data: [
        this.pendingSelfAssessment().length,
        this.pendingManagerReview().length,
        this.submitted().length,
        this.acknowledged().length,
      ],
      backgroundColor: ['#d97706', '#f59e0b', '#4f46e5', '#16a34a'],
      borderWidth: 0, hoverOffset: 6,
    }],
  }));

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true, maintainAspectRatio: false, cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 10, font: { size: 11 } } } },
  };

  // Rating distribution bar (1–5)
  readonly ratingChartData = computed<ChartData<'bar'>>(() => {
    const counts = [0, 0, 0, 0, 0];
    for (const r of this.reviews()) {
      if (r.overallRating && r.overallRating >= 1 && r.overallRating <= 5) {
        counts[r.overallRating - 1]++;
      }
    }
    return {
      labels: ['1 — Poor', '2 — Below avg', '3 — Meets', '4 — Exceeds', '5 — Outstanding'],
      datasets: [{
        label: 'Employees',
        data: counts,
        backgroundColor: ['#ef4444', '#f97316', '#d97706', '#4f46e5', '#16a34a'],
        borderRadius: 6,
        maxBarThickness: 48,
      }],
    };
  });

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true, maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      y: { ticks: { stepSize: 1, precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' } },
      x: { grid: { display: false } },
    },
  };

  readonly hasRatingData = computed(() => this.reviews().some((r) => r.overallRating !== null));
  readonly hasData = computed(() => this.reviews().length > 0);

  statusTone(status: string): BadgeTone {
    return status === 'Acknowledged' ? 'success' : status === 'Submitted' ? 'primary' : 'warning';
  }

  async ngOnInit(): Promise<void> {
    try {
      this.reviews.set(await this.reviewCycleService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
