import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Bom, ProductionService, WorkOrder } from './production.service';

const WO_STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral',
  InProgress: 'primary',
  Completed: 'success',
  Cancelled: 'danger',
};

const STATUS_COLORS = ['#9498b0', '#4f46e5', '#16a34a', '#d97706'];

@Component({
  selector: 'app-production-dashboard',
  standalone: true,
  imports: [
    DatePipe,
    DecimalPipe,
    RouterLink,
    BadgeComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    PageHeaderComponent,
    SkeletonComponent,
    StatCardComponent,
    BaseChartDirective,
  ],
  templateUrl: './production-dashboard.component.html',
})
export class ProductionDashboardComponent implements OnInit {
  private readonly productionService = inject(ProductionService);

  loading = signal(true);
  boms = signal<Bom[]>([]);
  workOrders = signal<WorkOrder[]>([]);

  activeBoms = computed(() => this.boms().filter((b) => b.isActive).length);

  openWOs = computed(() =>
    this.workOrders().filter((wo) => wo.status === 'Draft' || wo.status === 'InProgress'),
  );

  inProgressWOs = computed(() =>
    this.workOrders().filter((wo) => wo.status === 'InProgress'),
  );

  completedThisMonth = computed(() => {
    const now = new Date();
    return this.workOrders().filter((wo) => {
      if (wo.status !== 'Completed' || !wo.actualCompletionDate) return false;
      const d = new Date(wo.actualCompletionDate);
      return d.getFullYear() === now.getFullYear() && d.getMonth() === now.getMonth();
    });
  });

  cancelledCount = computed(() =>
    this.workOrders().filter((wo) => wo.status === 'Cancelled').length,
  );

  recentWOs = computed(() =>
    [...this.workOrders()]
      .filter((wo) => wo.status !== 'Draft')
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
      .slice(0, 5),
  );

  readonly woStatusChartData = computed<ChartData<'doughnut'>>(() => {
    const statuses = ['Draft', 'InProgress', 'Completed', 'Cancelled'];
    const counts = statuses.map((s) => this.workOrders().filter((wo) => wo.status === s).length);
    return {
      labels: statuses,
      datasets: [
        {
          data: counts,
          backgroundColor: STATUS_COLORS,
          borderWidth: 0,
          hoverOffset: 6,
        },
      ],
    };
  });

  readonly doughnutChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: {
      legend: {
        position: 'right',
        labels: { boxWidth: 10, padding: 12, font: { size: 12 } },
      },
    },
  };

  readonly plannedVsActualChartData = computed<ChartData<'bar'>>(() => {
    const completed = [...this.workOrders()]
      .filter((wo) => wo.status === 'Completed')
      .sort((a, b) =>
        (b.actualCompletionDate ?? '').localeCompare(a.actualCompletionDate ?? ''),
      )
      .slice(0, 10)
      .reverse();
    return {
      labels: completed.map((wo) => wo.woNumber),
      datasets: [
        {
          label: 'Planned Qty',
          data: completed.map((wo) => wo.plannedQty),
          backgroundColor: '#4f46e5',
          borderRadius: 4,
          maxBarThickness: 28,
        },
        {
          label: 'Actual Qty',
          data: completed.map((wo) => wo.actualQty ?? 0),
          backgroundColor: '#16a34a',
          borderRadius: 4,
          maxBarThickness: 28,
        },
      ],
    };
  });

  readonly barChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'top',
        labels: { boxWidth: 10, padding: 12, font: { size: 12 } },
      },
    },
    scales: {
      y: { ticks: { precision: 0 }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
      x: { grid: { display: false } },
    },
  };

  readonly hasWOData = computed(() => this.workOrders().length > 0);
  readonly hasCompletedData = computed(() =>
    this.workOrders().some((wo) => wo.status === 'Completed'),
  );

  statusTone(status: string): BadgeTone {
    return WO_STATUS_TONES[status] ?? 'neutral';
  }

  async ngOnInit(): Promise<void> {
    const [bomsResult, workOrdersResult] = await Promise.allSettled([
      this.productionService.getBoms(),
      this.productionService.getWorkOrders(),
    ]);
    if (bomsResult.status === 'fulfilled') this.boms.set(bomsResult.value);
    if (workOrdersResult.status === 'fulfilled') this.workOrders.set(workOrdersResult.value);
    this.loading.set(false);
  }
}
