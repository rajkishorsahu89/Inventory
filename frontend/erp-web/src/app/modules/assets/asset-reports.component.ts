import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, NgClass } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Asset, AssetsService } from './assets.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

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
    DatePipe, NgClass, RouterLink,
    BadgeComponent, CardComponent, EmptyStateComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './asset-reports.component.html',
})
export class AssetReportsComponent implements OnInit {
  private readonly assetsService = inject(AssetsService);
  readonly orgCurrency = inject(OrgCurrencyService);

  loading = signal(true);
  assets = signal<Asset[]>([]);
  activeTab = signal<'value' | 'depreciation' | 'fleet'>('value');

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

  // ── Fleet Health tab ──────────────────────────────────────────────────────
  readonly allAssets = computed(() => this.assets());
  readonly disposedAssets = computed(() => this.assets().filter(a => a.status === 'Disposed'));
  readonly inMaintenanceAssets = computed(() => this.assets().filter(a => a.status === 'InMaintenance'));
  readonly unassignedActive = computed(() => this.activeAssets().filter(a => !a.assignedTo));

  readonly statusBreakdown = computed(() => {
    const total = this.assets().length || 1;
    const statuses = [
      { label: 'Active', color: 'bg-success', count: this.activeAssets().length },
      { label: 'In Maintenance', color: 'bg-warning', count: this.inMaintenanceAssets().length },
      { label: 'Disposed', color: 'bg-fg-subtle', count: this.disposedAssets().length },
    ];
    return statuses.map(s => ({ ...s, pct: Math.round((s.count / total) * 100) })).filter(s => s.count > 0);
  });

  readonly warrantiesExpiringSoon = computed(() => {
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() + 90);
    return this.activeAssets()
      .filter(a => a.warrantyExpiry && new Date(a.warrantyExpiry) <= cutoff && new Date(a.warrantyExpiry) >= new Date())
      .sort((a, b) => a.warrantyExpiry!.localeCompare(b.warrantyExpiry!));
  });

  readonly warrantiesExpired = computed(() =>
    this.activeAssets().filter(a => a.warrantyExpiry && new Date(a.warrantyExpiry) < new Date()).length
  );

  readonly insuranceExpiringSoon = computed(() => {
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() + 90);
    return this.activeAssets()
      .filter(a => a.insuranceExpiry && new Date(a.insuranceExpiry) <= cutoff && new Date(a.insuranceExpiry) >= new Date())
      .sort((a, b) => a.insuranceExpiry!.localeCompare(b.insuranceExpiry!));
  });

  readonly locationBreakdown = computed(() => {
    const map = new Map<string, number>();
    for (const a of this.activeAssets()) {
      const loc = a.location ?? 'Unspecified';
      map.set(loc, (map.get(loc) ?? 0) + 1);
    }
    const total = this.activeAssets().length || 1;
    return [...map.entries()]
      .map(([location, count]) => ({ location, count, pct: Math.round((count / total) * 100) }))
      .sort((a, b) => b.count - a.count)
      .slice(0, 8);
  });

  readonly ageDistribution = computed(() => {
    const now = Date.now();
    const buckets = [
      { label: '< 1 yr', min: 0, max: 1 },
      { label: '1–3 yrs', min: 1, max: 3 },
      { label: '3–5 yrs', min: 3, max: 5 },
      { label: '5–10 yrs', min: 5, max: 10 },
      { label: '> 10 yrs', min: 10, max: Infinity },
    ];
    const total = this.activeAssets().length || 1;
    return buckets.map(b => {
      const count = this.activeAssets().filter(a => {
        const age = (now - new Date(a.purchaseDate).getTime()) / (1000 * 60 * 60 * 24 * 365.25);
        return age >= b.min && age < b.max;
      }).length;
      return { label: b.label, count, pct: Math.round((count / total) * 100) };
    }).filter(b => b.count > 0);
  });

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
    return this.orgCurrency.symbol() + Math.round(v).toLocaleString();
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
