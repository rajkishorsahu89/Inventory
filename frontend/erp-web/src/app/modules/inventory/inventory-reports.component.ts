import { Component, OnInit, inject, signal, computed, effect } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { InventoryService, Product, StockMovement } from './inventory.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-inventory-reports',
  standalone: true,
  imports: [DecimalPipe, BaseChartDirective, AiReportPanelComponent, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, OrgCurrencyPipe],
  templateUrl: './inventory-reports.component.html',
})
export class InventoryReportsComponent implements OnInit {
  private readonly service = inject(InventoryService);
  readonly orgCurrency = inject(OrgCurrencyService);

  constructor() {
    effect(() => { if (this.activeTab() === 'deadstock') this.loadMovementsForDeadStock(); });
  }
  protected readonly aiFeature = inject(AiFeatureService);

  products = signal<Product[]>([]);
  loading = signal(true);
  activeTab = signal<'overview' | 'value' | 'movement' | 'abc' | 'deadstock'>('overview');
  showAiPanel = signal(false);
  deadStockDays = signal(30);
  allMovements = signal<Map<string, StockMovement[]>>(new Map());
  movementsLoading = signal(false);

  // --- overview stats ---
  totalProducts = computed(() => this.products().length);
  inStockCount = computed(() => this.products().filter(p => p.currentStock > p.reorderLevel).length);
  lowStockCount = computed(() => this.products().filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel).length);
  outOfStockCount = computed(() => this.products().filter(p => p.currentStock === 0).length);
  totalValue = computed(() => this.products().reduce((s, p) => s + p.currentStock * p.unitPrice, 0));

  // --- category breakdown ---
  categoryBreakdown = computed(() => {
    const map = new Map<string, { count: number; value: number }>();
    for (const p of this.products()) {
      const cat = p.category ?? 'Uncategorized';
      const e = map.get(cat) ?? { count: 0, value: 0 };
      map.set(cat, { count: e.count + 1, value: e.value + p.currentStock * p.unitPrice });
    }
    return [...map.entries()]
      .map(([name, d]) => ({ name, ...d }))
      .sort((a, b) => b.value - a.value);
  });

  maxCatValue = computed(() => Math.max(...this.categoryBreakdown().map(c => c.value), 1));
  stockHealthScore = computed(() => {
    const t = this.totalProducts();
    return t ? Math.round(this.inStockCount() / t * 100) : 0;
  });
  inStockValue = computed(() =>
    this.products().filter(p => p.currentStock > p.reorderLevel).reduce((s, p) => s + p.currentStock * p.unitPrice, 0)
  );
  abcChartData = computed<ChartData<'doughnut'>>(() => {
    const groups = { A: 0, B: 0, C: 0 };
    for (const [, cls] of this.abcMap()) groups[cls]++;
    return {
      labels: ['A — High value', 'B — Medium value', 'C — Low value'],
      datasets: [{
        data: [groups.A, groups.B, groups.C],
        backgroundColor: ['#16a34a', '#f59e0b', '#4f46e5'],
        borderWidth: 0,
        hoverOffset: 4,
      }],
    };
  });
  readonly abcChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '65%',
    plugins: { legend: { position: 'bottom', labels: { boxWidth: 10, padding: 10, font: { size: 11 } } } },
  };

  // --- top by value ---
  topByValue = computed(() =>
    [...this.products()]
      .filter(p => p.currentStock > 0)
      .map(p => ({ ...p, bookValue: p.currentStock * p.unitPrice }))
      .sort((a, b) => b.bookValue - a.bookValue)
      .slice(0, 10)
  );

  maxBookValue = computed(() => Math.max(...this.topByValue().map(p => p.bookValue), 1));

  atRiskValue = computed(() =>
    this.products()
      .filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel)
      .reduce((s, p) => s + p.currentStock * p.unitPrice, 0)
  );

  // --- attention list ---
  needsAttention = computed(() =>
    [...this.products()]
      .filter(p => p.currentStock <= p.reorderLevel)
      .sort((a, b) => a.currentStock - b.currentStock)
      .slice(0, 15)
  );

  // --- charts ---
  stockStatusChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: ['In stock', 'Low stock', 'Out of stock'],
    datasets: [{
      data: [this.inStockCount(), this.lowStockCount(), this.outOfStockCount()],
      backgroundColor: ['#16a34a', '#d97706', '#dc2626'],
      borderWidth: 0,
      hoverOffset: 4,
    }],
  }));

  readonly stockStatusChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '65%',
    plugins: { legend: { position: 'bottom', labels: { boxWidth: 10, padding: 10, font: { size: 11 } } } },
  };

  categoryBarChartData = computed<ChartData<'bar'>>(() => {
    const cats = this.categoryBreakdown().slice(0, 8);
    return {
      labels: cats.map(c => c.name.length > 16 ? c.name.slice(0, 14) + '…' : c.name),
      datasets: [{
        label: `Value (${this.orgCurrency.symbol()})`,
        data: cats.map(c => c.value),
        backgroundColor: 'rgba(79,70,229,0.75)',
        borderRadius: 4,
      }],
    };
  });

  readonly categoryBarChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    indexAxis: 'y',
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false }, ticks: { font: { size: 10 } } },
      y: { grid: { display: false }, ticks: { font: { size: 11 } } },
    },
  };

  topValueBarChartData = computed<ChartData<'bar'>>(() => {
    const top = this.topByValue().slice(0, 8);
    return {
      labels: top.map(p => p.name.length > 16 ? p.name.slice(0, 14) + '…' : p.name),
      datasets: [{
        label: `Book value (${this.orgCurrency.symbol()})`,
        data: top.map(p => p.bookValue),
        backgroundColor: 'rgba(16,185,129,0.75)',
        borderRadius: 4,
      }],
    };
  });

  readonly topValueBarChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    indexAxis: 'y',
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false }, ticks: { font: { size: 10 } } },
      y: { grid: { display: false }, ticks: { font: { size: 11 } } },
    },
  };

  async loadMovementsForDeadStock() {
    if (this.allMovements().size > 0) return;
    this.movementsLoading.set(true);
    try {
      const prods = this.products().filter(p => p.currentStock > 0);
      const results = await Promise.all(prods.map(p => this.service.getMovements(p.id).catch(() => [] as StockMovement[])));
      const map = new Map<string, StockMovement[]>();
      prods.forEach((p, i) => map.set(p.id, results[i]));
      this.allMovements.set(map);
    } finally { this.movementsLoading.set(false); }
  }

  deadStockProducts = computed(() => {
    const cutoff = new Date(Date.now() - this.deadStockDays() * 86400_000);
    return this.products().filter(p => {
      if (p.currentStock <= 0) return false;
      const movements = this.allMovements().get(p.id) ?? [];
      const hasRecentOut = movements.some(m => m.movementType === 'Out' && new Date(m.occurredAt) >= cutoff);
      return !hasRecentOut;
    });
  });

  deadStockValue = computed(() => this.deadStockProducts().reduce((s, p) => s + p.currentStock * p.unitPrice, 0));

  abcMap = computed(() => {
    const sorted = [...this.products()]
      .map(p => ({ id: p.id, val: p.currentStock * p.unitPrice }))
      .sort((a, b) => b.val - a.val);
    const total = sorted.reduce((s, p) => s + p.val, 0) || 1;
    const result = new Map<string, 'A' | 'B' | 'C'>();
    let cum = 0;
    for (const p of sorted) {
      cum += p.val;
      result.set(p.id, cum / total <= 0.70 ? 'A' : cum / total <= 0.90 ? 'B' : 'C');
    }
    return result;
  });

  abcClass(p: Product): 'A' | 'B' | 'C' {
    return this.abcMap().get(p.id) ?? 'C';
  }

  abcGroups = computed(() => {
    const groups: Record<string, { products: Product[]; value: number; count: number }> = {
      A: { products: [], value: 0, count: 0 },
      B: { products: [], value: 0, count: 0 },
      C: { products: [], value: 0, count: 0 },
    };
    for (const p of this.products()) {
      const cls = this.abcClass(p);
      const val = p.currentStock * p.unitPrice;
      groups[cls].products.push(p);
      groups[cls].value += val;
      groups[cls].count++;
    }
    return groups;
  });

  stockFillPct(p: Product): number {
    if (p.reorderLevel <= 0) return p.currentStock > 0 ? 100 : 0;
    return Math.min(Math.round(p.currentStock / p.reorderLevel * 100), 100);
  }

  stockShortfall(p: Product): number {
    return Math.max(0, p.reorderLevel - p.currentStock + 1);
  }

  stockTone(p: Product): BadgeTone {
    if (p.currentStock === 0) return 'danger';
    if (p.currentStock <= p.reorderLevel) return 'warning';
    return 'success';
  }

  stockLabel(p: Product): string {
    if (p.currentStock === 0) return 'Out of stock';
    return 'Low stock';
  }

  async ngOnInit() {
    this.loading.set(true);
    try { this.products.set(await this.service.getAll()); } finally { this.loading.set(false); }
  }
}
