import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Asset, AssetsService } from './assets.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

const CHART_PALETTE = ['#4f46e5', '#16a34a', '#7c3aed', '#d97706', '#0ea5e9', '#db2777'];

@Component({
  selector: 'app-assets-dashboard',
  standalone: true,
  imports: [
    RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './assets-dashboard.component.html',
})
export class AssetsDashboardComponent implements OnInit {
  private readonly assetsService = inject(AssetsService);
  readonly orgCurrency = inject(OrgCurrencyService);

  loading = signal(true);
  assets = signal<Asset[]>([]);

  readonly totalAssets = computed(() => this.assets().length);
  readonly activeAssets = computed(() => this.assets().filter(a => a.status === 'Active'));
  readonly disposedAssets = computed(() => this.assets().filter(a => a.status === 'Disposed'));
  readonly totalPurchaseCost = computed(() => this.activeAssets().reduce((s, a) => s + a.purchaseCost, 0));
  readonly totalNetBookValue = computed(() => this.activeAssets().reduce((s, a) => s + a.currentValue, 0));
  readonly totalDepreciated = computed(() => this.totalPurchaseCost() - this.totalNetBookValue());

  readonly byCategory = computed<Map<string, Asset[]>>(() => {
    const map = new Map<string, Asset[]>();
    for (const a of this.activeAssets()) {
      const cat = a.category ?? 'Uncategorized';
      const existing = map.get(cat) ?? [];
      map.set(cat, [...existing, a]);
    }
    return map;
  });

  readonly recentAssets = computed(() =>
    [...this.assets()]
      .sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime())
      .slice(0, 5)
  );

  readonly categoryDoughnutData = computed<ChartData<'doughnut'>>(() => {
    const entries = [...this.byCategory().entries()];
    return {
      labels: entries.map(([cat]) => cat),
      datasets: [{
        data: entries.map(([, assets]) => assets.length),
        backgroundColor: CHART_PALETTE,
        borderWidth: 2,
        borderColor: 'transparent',
      }],
    };
  });

  readonly categoryValueBarData = computed<ChartData<'bar'>>(() => {
    const entries = [...this.byCategory().entries()];
    return {
      labels: entries.map(([cat]) => cat),
      datasets: [{
        label: 'Net Book Value (INR)',
        data: entries.map(([, assets]) => assets.reduce((s, a) => s + a.currentValue, 0)),
        backgroundColor: CHART_PALETTE,
        borderRadius: 5,
        maxBarThickness: 44,
      }],
    };
  });

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: {
      legend: { position: 'right', labels: { boxWidth: 12, padding: 14, font: { size: 11 } } },
    },
  };

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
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

  statusTone(status: string): BadgeTone {
    if (status === 'Active') return 'success';
    if (status === 'Disposed') return 'danger';
    if (status === 'UnderMaintenance') return 'warning';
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
