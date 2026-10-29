import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { AiSummarizeButtonComponent } from '../../shared/components/ai-summarize-button.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ProductionService, WorkOrder } from './production.service';

const CHART_PALETTE = ['#4f46e5', '#16a34a', '#7c3aed', '#d97706', '#0ea5e9', '#db2777'];

interface CompletedWORow extends WorkOrder {
  efficiency: number;
  onTime: boolean;
}

interface ProductOutputRow {
  productName: string;
  planned: number;
  actual: number;
  count: number;
}

@Component({
  selector: 'app-production-reports',
  standalone: true,
  imports: [
    DecimalPipe,
    FormsModule,
    RouterLink,
    AiReportPanelComponent, AiSummarizeButtonComponent, ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    PageHeaderComponent,
    SkeletonComponent,
    StatCardComponent,
    BaseChartDirective,
  ],
  templateUrl: './production-reports.component.html',
})
export class ProductionReportsComponent implements OnInit {
  private readonly productionService = inject(ProductionService);
  private readonly aiFeature = inject(AiFeatureService);
  readonly aiEnabled = computed(() => this.aiFeature.isModuleEnabled('production'));
  showAiPanel = signal(false);

  loading = signal(true);
  workOrders = signal<WorkOrder[]>([]);
  activeTab = signal<'efficiency' | 'output'>('efficiency');

  filterFrom = signal('');
  filterTo = signal('');

  // ── Shared computed ──────────────────────────────────────────────────────────

  readonly nonDraftWOs = computed(() =>
    this.workOrders().filter((wo) => wo.status !== 'Draft'),
  );

  readonly completedWOs = computed(() =>
    this.workOrders().filter((wo) => wo.status === 'Completed'),
  );

  readonly filteredCompletedWOs = computed(() => {
    const from = this.filterFrom();
    const to = this.filterTo();
    return this.completedWOs().filter((wo) => {
      const date = wo.actualCompletionDate ?? wo.plannedEndDate;
      if (from && date < from) return false;
      if (to && date > to) return false;
      return true;
    });
  });

  // ── Efficiency tab ───────────────────────────────────────────────────────────

  readonly totalWOs = computed(() => this.workOrders().length);

  readonly completionRate = computed(() => {
    const nonDraft = this.nonDraftWOs().length;
    if (nonDraft === 0) return 0;
    return Math.round((this.completedWOs().length / nonDraft) * 100);
  });

  readonly completedRows = computed<CompletedWORow[]>(() =>
    this.filteredCompletedWOs().map((wo) => ({
      ...wo,
      efficiency:
        wo.actualQty != null && wo.plannedQty > 0
          ? Math.round((wo.actualQty / wo.plannedQty) * 100)
          : 0,
      onTime:
        wo.actualCompletionDate != null &&
        wo.actualCompletionDate <= wo.plannedEndDate,
    })),
  );

  readonly avgEfficiency = computed(() => {
    const rows = this.completedRows();
    if (rows.length === 0) return 0;
    return Math.round(rows.reduce((sum, r) => sum + r.efficiency, 0) / rows.length);
  });

  readonly onTimeRate = computed(() => {
    const rows = this.completedRows();
    if (rows.length === 0) return 0;
    return Math.round((rows.filter((r) => r.onTime).length / rows.length) * 100);
  });

  readonly efficiencyChartData = computed<ChartData<'bar'>>(() => {
    const last10 = [...this.completedRows()]
      .sort((a, b) =>
        (b.actualCompletionDate ?? '').localeCompare(a.actualCompletionDate ?? ''),
      )
      .slice(0, 10)
      .reverse();
    return {
      labels: last10.map((r) => r.woNumber),
      datasets: [
        {
          label: 'Efficiency %',
          data: last10.map((r) => r.efficiency),
          backgroundColor: last10.map((r) =>
            r.efficiency >= 100 ? '#16a34a' : r.efficiency >= 80 ? '#4f46e5' : '#d97706',
          ),
          borderRadius: 4,
          maxBarThickness: 36,
        },
      ],
    };
  });

  readonly efficiencyChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      tooltip: {
        callbacks: { label: (ctx) => ` ${Number(ctx.parsed.y)}%` },
      },
    },
    scales: {
      y: {
        min: 0,
        ticks: { callback: (v) => `${v}%` },
        grid: { color: 'rgba(148, 152, 176, 0.15)' },
      },
      x: { grid: { display: false } },
    },
  };

  // ── Output tab ───────────────────────────────────────────────────────────────

  readonly productOutput = computed<ProductOutputRow[]>(() => {
    const map = new Map<string, { planned: number; actual: number; count: number }>();
    for (const wo of this.filteredCompletedWOs()) {
      const existing = map.get(wo.productName) ?? { planned: 0, actual: 0, count: 0 };
      map.set(wo.productName, {
        planned: existing.planned + wo.plannedQty,
        actual: existing.actual + (wo.actualQty ?? 0),
        count: existing.count + 1,
      });
    }
    return [...map.entries()]
      .map(([productName, stats]) => ({ productName, ...stats }))
      .sort((a, b) => b.actual - a.actual);
  });

  readonly uniqueProducts = computed(() => this.productOutput().length);

  readonly totalPlanned = computed(() =>
    this.productOutput().reduce((sum, p) => sum + p.planned, 0),
  );

  readonly totalActual = computed(() =>
    this.productOutput().reduce((sum, p) => sum + p.actual, 0),
  );

  readonly outputChartData = computed<ChartData<'bar'>>(() => {
    const top8 = this.productOutput().slice(0, 8);
    return {
      labels: top8.map((p) => p.productName),
      datasets: [
        {
          label: 'Actual Output',
          data: top8.map((p) => p.actual),
          backgroundColor: top8.map((_, i) => CHART_PALETTE[i % CHART_PALETTE.length]),
          borderRadius: 4,
          maxBarThickness: 36,
        },
      ],
    };
  });

  readonly outputChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
    },
    scales: {
      y: { ticks: { precision: 0 }, grid: { color: 'rgba(148, 152, 176, 0.15)' } },
      x: { grid: { display: false } },
    },
  };

  minOf(a: number, b: number): number { return Math.min(a, b); }

  readonly aiContext = computed(() => ({
    totalWorkOrders: this.totalWOs(),
    completionRate: this.completionRate(),
    avgEfficiency: this.avgEfficiency(),
    onTimeRate: this.onTimeRate(),
    uniqueProducts: this.uniqueProducts(),
    totalPlanned: this.totalPlanned(),
    totalActual: this.totalActual(),
    topProducts: this.productOutput().slice(0, 5).map((p) => ({
      product: p.productName,
      planned: p.planned,
      actual: p.actual,
      count: p.count,
    })),
  }));

  // ── Lifecycle ────────────────────────────────────────────────────────────────

  async ngOnInit(): Promise<void> {
    const [result] = await Promise.allSettled([this.productionService.getWorkOrders()]);
    if (result.status === 'fulfilled') this.workOrders.set(result.value);
    this.loading.set(false);
  }
}
