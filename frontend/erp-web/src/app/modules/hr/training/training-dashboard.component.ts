import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { Training, TrainingService } from './training.service';

const CATEGORY_PALETTE = ['#4f46e5', '#16a34a', '#d97706', '#7c3aed', '#0ea5e9', '#db2777', '#9498b0'];

function parseDateOnly(value: string): Date {
  const [y, m, d] = value.split('-').map(Number);
  return new Date(y, m - 1, d);
}

@Component({
  selector: 'app-training-dashboard',
  standalone: true,
  imports: [
    DatePipe, DecimalPipe, RouterLink,
    ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './training-dashboard.component.html',
})
export class TrainingDashboardComponent implements OnInit {
  private readonly trainingService = inject(TrainingService);

  loading = signal(true);
  trainings = signal<Training[]>([]);

  readonly published = computed(() => this.trainings().filter((t) => t.status === 'Published'));
  readonly totalEnrollments = computed(() => this.trainings().reduce((s, t) => s + t.enrollmentCount, 0));
  readonly totalCompletions = computed(() => this.trainings().reduce((s, t) => s + t.completedCount, 0));
  readonly completionRate = computed(() => {
    const e = this.totalEnrollments();
    return e > 0 ? Math.round((this.totalCompletions() / e) * 100) : 0;
  });

  // Upcoming sessions — published trainings with a future scheduledDate
  readonly upcomingSessions = computed(() => {
    const now = new Date();
    return this.published()
      .filter((t) => t.scheduledDate && parseDateOnly(t.scheduledDate) >= now)
      .sort((a, b) => a.scheduledDate! < b.scheduledDate! ? -1 : 1)
      .slice(0, 8);
  });

  // Category distribution doughnut (all published)
  readonly categoryChartData = computed<ChartData<'doughnut'>>(() => {
    const counts = new Map<string, number>();
    for (const t of this.published()) {
      const cat = t.category ?? 'Uncategorised';
      counts.set(cat, (counts.get(cat) ?? 0) + 1);
    }
    const entries = [...counts.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: entries.map(([cat]) => cat),
      datasets: [{
        data: entries.map(([, n]) => n),
        backgroundColor: entries.map((_, i) => CATEGORY_PALETTE[i % CATEGORY_PALETTE.length]),
        borderWidth: 0, hoverOffset: 6,
      }],
    };
  });

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true, maintainAspectRatio: false, cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  };

  // Top 8 published trainings by enrollments — horizontal enrollment vs completion bars
  readonly topTrainings = computed(() =>
    [...this.published()].sort((a, b) => b.enrollmentCount - a.enrollmentCount).slice(0, 8),
  );

  readonly enrollmentChartData = computed<ChartData<'bar'>>(() => {
    const top = this.topTrainings();
    return {
      labels: top.map((t) => t.title.length > 20 ? t.title.slice(0, 18) + '…' : t.title),
      datasets: [
        {
          label: 'Enrolled',
          data: top.map((t) => t.enrollmentCount),
          backgroundColor: '#4f46e5',
          borderRadius: 4,
          maxBarThickness: 14,
        },
        {
          label: 'Completed',
          data: top.map((t) => t.completedCount),
          backgroundColor: '#16a34a',
          borderRadius: 4,
          maxBarThickness: 14,
        },
      ],
    };
  });

  readonly enrollmentChartOptions: ChartConfiguration<'bar'>['options'] = {
    indexAxis: 'y',
    responsive: true, maintainAspectRatio: false,
    plugins: { legend: { position: 'top', labels: { boxWidth: 10, padding: 10, font: { size: 11 } } } },
    scales: {
      x: { ticks: { stepSize: 1, precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' } },
      y: { grid: { display: false } },
    },
  };

  readonly hasCategoryData = computed(() => this.published().length > 0);

  async ngOnInit(): Promise<void> {
    try {
      this.trainings.set(await this.trainingService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
