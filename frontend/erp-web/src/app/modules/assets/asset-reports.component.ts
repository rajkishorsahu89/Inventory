import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Asset, AssetsService } from './assets.service';

const CHART_PALETTE = ['#4f46e5', '#16a34a', '#7c3aed', '#d97706', '#0ea5e9', '#db2777'];

interface CategorySummary {
  category: string;
  count: number;
  totalPurchaseCost: number;
  totalCurrentValue: number;
  totalDepreciated: number;
  avgDepreciationPct: number;
}

@Component({
  selector: 'app-asset-reports',
  standalone: true,
  imports: [
    BadgeComponent, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './asset-reports.component.html',
})
export class AssetReportsComponent implements OnInit {
  private readonly assetsService = inject(AssetsService);

  loading = signal(true);
  assets = signal<Asset[]>([]);
  activeTab = signal<'value' | 'depreciation'>('value');

  // ── Shared computed ───────────────────────────────────────────────────────
  readonly activeAssets = computed(() => this.assets().filter(a => a.status === 'Active'));
  readonly totalPurchaseCost = computed(() => this.activeAssets().reduce((s, a) => s + a.purchaseCost, 0));
  readonly totalNetBookValue = computed(() => this.activeAssets().reduce((s, a) => s + a.currentValue, 0));
  readonly totalDepreciated = computed(() => this.totalPurchaseCost() - this.totalNetBookValue());
  readonly depreciationRatePct = computed(() => {
    const cost = this.totalPurchaseCost();
    return cost === 0 ? 0 : Math.round((this.totalDepreciated() / cost) * 100);
  });

  // ── Category summaries ────────────────────────────────────────────────────
  readonly categorySummaries = computed<CategorySummary[]>(() => {
    const map = new Map<string, Asset[]>();
    for (const a of this.activeAssets()) {
      const cat = a.category ?? 'Uncategorized';
      map.set(cat, [...(map.get(cat) ?? []), a]);
    }
    return [...map.entries()].map(([category, list]) => {
      const totalPurchaseCost = list.reduce((s, a) => s + a.purchaseCost, 0);
      const totalCurrentValue = list.reduce((s, a) => s + a.currentValue, 0);
      const totalDepreciated = totalPurchaseCost - totalCurrentValue;
      const avgDepreciationPct = totalPurchaseCost === 0 ? 0 :
        Math.round((totalDepreciated / totalPurchaseCost) * 100);
      return { category, count: list.length, totalPurchaseCost, totalCurrentValue, totalDepreciated, avgDepreciationPct };
    }).sort((a, b) => b.totalPurchaseCost - a.totalPurchaseCost);
  });

  // ── Asset Value tab ───────────────────────────────────────────────────────
  readonly topCategories = computed(() => this.categorySummaries().slice(0, 8));

  readonly valueCategoryChartData = computed<ChartData<'bar'>>(() => {
    const cats = this.topCategories();
    return {
      labels: cats.map(c => c.category),
      datasets: [
        {
          label: 'Purchase Cost',
          data: cats.map(c => c.totalPurchaseCost),
          backgroundColor: '#4f46e5',
          borderRadius: 4,
          maxBarThickness: 32,
        },
        {
          label: 'Current Value',
          data: cats.map(c => c.totalCurrentValue),
          backgroundColor: '#16a34a',
          borderRadius: 4,
          maxBarThickness: 32,
        },
      ],
    };
  });

  // ── Depreciation tab ──────────────────────────────────────────────────────
  readonly assetsOver50PctDepreciated = computed(() =>
    this.activeAssets().filter(a => a.purchaseCost > 0 && (a.purchaseCost - a.currentValue) / a.purchaseCost > 0.5).length
  );
  readonly assetsFullyDepreciated = computed(() =>
    this.activeAssets().filter(a => a.currentValue <= 0).length
  );
  readonly assetsUnder1YearOld = computed(() => {
    const cutoff = new Date();
    cutoff.setFullYear(cutoff.getFullYear() - 1);
    return this.activeAssets().filter(a => new Date(a.purchaseDate) >= cutoff).length;
  });
  readonly avgUsefulLife = computed(() => {
    const list = this.activeAssets();
    return list.length === 0 ? 0 : Math.round(list.reduce((s, a) => s + a.usefulLifeYears, 0) / list.length);
  });

  readonly topDepreciatedAssets = computed(() =>
    [...this.activeAssets()]
      .map(a => ({ ...a, accumulated: a.purchaseCost - a.currentValue }))
      .sort((a, b) => b.accumulated - a.accumulated)
      .slice(0, 10)
  );

  readonly depreciationBarData = computed<ChartData<'bar'>>(() => {
    const top = this.topDepreciatedAssets();
    return {
      labels: top.map(a => a.assetCode),
      datasets: [{
        label: 'Accumulated Depreciation (INR)',
        data: top.map(a => a.accumulated),
        backgroundColor: CHART_PALETTE,
        borderRadius: 5,
        maxBarThickness: 40,
      }],
    };
  });

  readonly depreciationTableRows = computed(() =>
    [...this.activeAssets()].map(a => {
      const accumulated = a.purchaseCost - a.currentValue;
      const pctDepreciated = a.purchaseCost === 0 ? 0 : Math.round((accumulated / a.purchaseCost) * 100);
      const yearsSincePurchase = (Date.now() - new Date(a.purchaseDate).getTime()) / (1000 * 60 * 60 * 24 * 365.25);
      const yearsRemaining = Math.max(0, Math.round((a.usefulLifeYears - yearsSincePurchase) * 10) / 10);
      return { ...a, accumulated, pctDepreciated, yearsRemaining };
    }).sort((a, b) => b.pctDepreciated - a.pctDepreciated)
  );

  // ── Chart options ─────────────────────────────────────────────────────────
  readonly groupedBarOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'top', labels: { boxWidth: 12, padding: 14, font: { size: 11 } } },
    },
    scales: {
      x: { grid: { display: false } },
      y: { ticks: { precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' } },
    },
  };

  readonly singleBarOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false } },
      y: { ticks: { precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' } },
    },
  };

  formatAmount(v: number): string {
    return new Intl.NumberFormat('en-IN', {
      style: 'currency',
      currency: 'INR',
      maximumFractionDigits: 0,
    }).format(v);
  }

  depreciationTone(pct: number): BadgeTone {
    if (pct >= 100) return 'danger';
    if (pct >= 50) return 'warning';
    return 'neutral';
  }

  async ngOnInit(): Promise<void> {
    try {
      const assets = await this.assetsService.getAssets();
      this.assets.set(assets);
    } finally {
      this.loading.set(false);
    }
  }
}
