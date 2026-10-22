import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { CardComponent } from '../../shared/components/card.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InventoryService, Product } from './inventory.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-inventory-dashboard',
  standalone: true,
  imports: [DecimalPipe, RouterLink, BaseChartDirective, PageHeaderComponent, StatCardComponent, CardComponent,
    BadgeComponent, SkeletonComponent, ButtonComponent, IconComponent, OrgCurrencyPipe],
  templateUrl: './inventory-dashboard.component.html',
})
export class InventoryDashboardComponent implements OnInit {
  private readonly service = inject(InventoryService);
  readonly orgCurrency = inject(OrgCurrencyService);

  products = signal<Product[]>([]);
  loading = signal(true);

  totalProducts = computed(() => this.products().length);
  inStockCount = computed(() => this.products().filter(p => p.currentStock > p.reorderLevel).length);
  lowStockCount = computed(() => this.products().filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel).length);
  outOfStockCount = computed(() => this.products().filter(p => p.currentStock === 0).length);
  totalValue = computed(() => this.products().reduce((s, p) => s + p.currentStock * p.unitPrice, 0));

  categoryBreakdown = computed(() => {
    const map = new Map<string, { count: number; value: number; inStock: number }>();
    for (const p of this.products()) {
      const cat = p.category ?? 'Uncategorized';
      const e = map.get(cat) ?? { count: 0, value: 0, inStock: 0 };
      e.count++;
      e.value += p.currentStock * p.unitPrice;
      if (p.currentStock > p.reorderLevel) e.inStock++;
      map.set(cat, e);
    }
    return [...map.entries()]
      .map(([name, d]) => ({ name, ...d }))
      .sort((a, b) => b.value - a.value);
  });

  needsAttention = computed(() =>
    this.products()
      .filter(p => p.currentStock <= p.reorderLevel)
      .sort((a, b) => a.currentStock - b.currentStock)
      .slice(0, 10)
  );

  topValueProducts = computed(() =>
    [...this.products()]
      .map(p => ({ ...p, bookValue: p.currentStock * p.unitPrice }))
      .filter(p => p.bookValue > 0)
      .sort((a, b) => b.bookValue - a.bookValue)
      .slice(0, 8)
  );

  inStockValue = computed(() =>
    this.products().filter(p => p.currentStock > p.reorderLevel).reduce((s, p) => s + p.currentStock * p.unitPrice, 0)
  );

  atRiskValue = computed(() =>
    this.products().filter(p => p.currentStock > 0 && p.currentStock <= p.reorderLevel).reduce((s, p) => s + p.currentStock * p.unitPrice, 0)
  );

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

  topValueChartData = computed<ChartData<'bar'>>(() => {
    const top = [...this.products()]
      .map(p => ({ name: p.name, value: p.currentStock * p.unitPrice }))
      .filter(p => p.value > 0)
      .sort((a, b) => b.value - a.value)
      .slice(0, 6);
    return {
      labels: top.map(p => p.name.length > 14 ? p.name.slice(0, 12) + '…' : p.name),
      datasets: [{
        label: `Book value (${this.orgCurrency.symbol()})`,
        data: top.map(p => p.value),
        backgroundColor: '#4f46e5',
        borderRadius: 4,
      }],
    };
  });

  readonly topValueChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false }, ticks: { font: { size: 10 } } },
      y: { ticks: { font: { size: 10 } } },
    },
  };

  stockHealthScore = computed(() => {
    const t = this.totalProducts();
    return t ? Math.round(this.inStockCount() / t * 100) : 0;
  });

  totalUnitsInStock = computed(() =>
    this.products().reduce((s, p) => s + p.currentStock, 0)
  );

  categoryBarChartData = computed<ChartData<'bar'>>(() => {
    const cats = this.categoryBreakdown().slice(0, 7);
    return {
      labels: cats.map(c => c.name.length > 15 ? c.name.slice(0, 13) + '…' : c.name),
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

  abcGroups = computed(() => {
    const groups = { A: 0, B: 0, C: 0 };
    for (const [, cls] of this.abcMap()) groups[cls]++;
    return groups;
  });

  abcChartData = computed<ChartData<'doughnut'>>(() => ({
    labels: ['A — High value', 'B — Medium value', 'C — Low value'],
    datasets: [{
      data: [this.abcGroups().A, this.abcGroups().B, this.abcGroups().C],
      backgroundColor: ['#16a34a', '#f59e0b', '#4f46e5'],
      borderWidth: 0,
      hoverOffset: 4,
    }],
  }));

  readonly abcChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '65%',
    plugins: { legend: { position: 'bottom', labels: { boxWidth: 10, padding: 10, font: { size: 11 } } } },
  };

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
    return `Low (${p.currentStock} left)`;
  }

  async ngOnInit() {
    this.loading.set(true);
    try { this.products.set(await this.service.getAll()); } finally { this.loading.set(false); }
  }
}
