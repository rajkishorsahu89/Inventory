import { DecimalPipe } from '@angular/common';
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

  readonly completedWOs = computed(() => this.workOrders().filter(wo => wo.status === 'Completed'));

  readonly onTimeRate = computed(() => {
    const done = this.completedWOs().filter(wo => wo.actualCompletionDate != null);
    if (done.length === 0) return 0;
    const onTime = done.filter(wo => wo.actualCompletionDate! <= wo.plannedEndDate).length;
    return Math.round(onTime / done.length * 100);
  });

  readonly avgEfficiency = computed(() => {
    const rows = this.completedWOs().filter(wo => wo.actualQty != null && wo.plannedQty > 0);
    if (rows.length === 0) return 0;
    return Math.round(rows.reduce((s, wo) => s + (wo.actualQty! / wo.plannedQty) * 100, 0) / rows.length);
  });

  readonly completionRate = computed(() => {
    const nonDraft = this.workOrders().filter(wo => wo.status !== 'Draft').length;
    return nonDraft === 0 ? 0 : Math.round(this.completedWOs().length / nonDraft * 100);
  });

  readonly overdueWOs = computed(() => {
    const today = new Date().toISOString().slice(0, 10);
    return this.workOrders().filter(wo =>
      (wo.status === 'InProgress' || wo.status === 'OnHold') && !!wo.plannedEndDate && wo.plannedEndDate < today
    );
  });

  readonly priorityBreakdown = computed(() => {
    const open = this.workOrders().filter(wo => wo.status === 'Draft' || wo.status === 'InProgress' || wo.status === 'OnHold');
    const order = ['Urgent', 'High', 'Normal', 'Low'];
    const colors: Record<string, string> = { Urgent: '#ef4444', High: '#f59e0b', Normal: '#4f46e5', Low: '#9498b0' };
    return order.map(p => ({ priority: p, count: open.filter(wo => wo.priority === p).length, color: colors[p] }))
      .filter(p => p.count > 0);
  });

  readonly maxPriority = computed(() => Math.max(...this.priorityBreakdown().map(p => p.count), 1));

  readonly topProductOutput = computed(() => {
    const map = new Map<string, number>();
    for (const wo of this.completedWOs()) {
      map.set(wo.productName, (map.get(wo.productName) ?? 0) + (wo.actualQty ?? 0));
    }
    const sorted = [...map.entries()].sort((a, b) => b[1] - a[1]).slice(0, 6);
    const max = sorted[0]?.[1] ?? 1;
    return sorted.map(([name, total]) => ({ name, total, pct: Math.round(total / max * 100) }));
  });

  readonly materialReadiness = computed(() => {
    return this.workOrders()
      .filter(wo => wo.status === 'InProgress' && wo.lines.length > 0)
      .map(wo => {
        const required = wo.lines.reduce((s, l) => s + l.requiredQty, 0);
        const issued = wo.lines.reduce((s, l) => s + l.issuedQty, 0);
        const pct = required > 0 ? Math.round(Math.min(issued, required) / required * 100) : 0;
        return { wo, issued, required, pct };
      })
      .slice(0, 5);
  });

  statusTone(status: string): BadgeTone {
    return WO_STATUS_TONES[status] ?? 'neutral';
  }

  priorityTone(priority: string): BadgeTone {
    if (priority === 'Urgent') return 'danger';
    if (priority === 'High') return 'warning';
    if (priority === 'Normal') return 'primary';
    return 'neutral';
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
