import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe, SlicePipe } from '@angular/common';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { PurchasingService, PurchaseOrder, SupplierInvoice, ApAging } from './purchasing.service';

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-purchasing-reports',
  standalone: true,
  imports: [DecimalPipe, SlicePipe, BaseChartDirective, AiReportPanelComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, OrgCurrencyPipe],
  templateUrl: './purchasing-reports.component.html',
})
export class PurchasingReportsComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  readonly orgCurrency = inject(OrgCurrencyService);
  protected readonly aiFeature = inject(AiFeatureService);

  orders = signal<PurchaseOrder[]>([]);
  invoices = signal<SupplierInvoice[]>([]);
  apAging = signal<ApAging | null>(null);
  loading = signal(true);
  activeTab = signal<'spend' | 'suppliers' | 'pipeline' | 'aging'>('spend');
  showAiPanel = signal(false);

  // --- spend summary ---
  totalSpend = computed(() => this.invoices().filter(i => i.status === 'Paid').reduce((s, i) => s + i.totalAmount, 0));
  outstanding = computed(() => this.invoices().reduce((s, i) => s + (i.totalAmount - i.amountPaid), 0));
  totalOrders = computed(() => this.orders().length);
  receivedOrders = computed(() => this.orders().filter(o => o.status === 'Received').length);

  // --- top suppliers by spend ---
  topSuppliers = computed(() => {
    const map = new Map<string, { name: string; spend: number; count: number }>();
    for (const i of this.invoices()) {
      const e = map.get(i.supplierId) ?? { name: i.supplierName, spend: 0, count: 0 };
      e.spend += i.totalAmount;
      e.count++;
      map.set(i.supplierId, e);
    }
    return [...map.values()].sort((a, b) => b.spend - a.spend).slice(0, 10);
  });

  maxSupplierSpend = computed(() => Math.max(...this.topSuppliers().map(s => s.spend), 1));

  // --- monthly spend ---
  monthlySpend = computed(() => {
    const map = new Map<string, number>();
    for (const i of this.invoices()) {
      const key = i.invoiceDate.slice(0, 7);
      map.set(key, (map.get(key) ?? 0) + i.totalAmount);
    }
    return [...map.entries()].sort((a, b) => a[0].localeCompare(b[0])).slice(-6);
  });

  maxMonthlySpend = computed(() => Math.max(...this.monthlySpend().map(m => m[1]), 1));

  // --- AP aging ---
  agingTotalCount = computed(() => this.apAging()?.buckets.reduce((s, b) => s + b.count, 0) ?? 0);

  // --- pipeline ---
  statusCounts = computed(() => {
    const statuses = ['Draft', 'Submitted', 'Approved', 'Received', 'Cancelled'];
    const total = this.orders().length || 1;
    return statuses.map(s => ({
      status: s,
      count: this.orders().filter(o => o.status === s).length,
      pct: Math.round(this.orders().filter(o => o.status === s).length / total * 100),
    })).filter(s => s.count > 0);
  });

  avgOrderValue = computed(() => {
    const t = this.totalOrders();
    return t > 0 ? this.orders().reduce((s, o) => s + o.lines.reduce((ls, l) => ls + l.orderedQty * l.unitPrice, 0), 0) / t : 0;
  });

  // --- spend chart ---
  monthlySpendChartData = computed<ChartData<'bar'>>(() => {
    const months = this.monthlySpend();
    return {
      labels: months.map(m => {
        const [y, mo] = m[0].split('-');
        return new Date(+y, +mo - 1).toLocaleString('en-IN', { month: 'short', year: '2-digit' });
      }),
      datasets: [{ label: `Spend (${this.orgCurrency.symbol()})`, data: months.map(m => m[1]), backgroundColor: 'rgba(79,70,229,0.75)', borderRadius: 4 }],
    };
  });

  readonly monthlySpendChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true, maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false }, ticks: { font: { size: 10 } } },
      y: { grid: { color: 'rgba(128,128,128,0.1)' }, ticks: { font: { size: 10 } } },
    },
  };

  // --- supplier chart ---
  supplierChartData = computed<ChartData<'bar'>>(() => {
    const top = this.topSuppliers().slice(0, 7);
    return {
      labels: top.map(s => s.name.length > 16 ? s.name.slice(0, 14) + '…' : s.name),
      datasets: [{ label: `Spend (${this.orgCurrency.symbol()})`, data: top.map(s => s.spend), backgroundColor: 'rgba(16,185,129,0.75)', borderRadius: 4 }],
    };
  });

  readonly supplierChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true, maintainAspectRatio: false, indexAxis: 'y',
    plugins: { legend: { display: false } },
    scales: {
      x: { grid: { display: false }, ticks: { font: { size: 10 } } },
      y: { grid: { display: false }, ticks: { font: { size: 11 } } },
    },
  };

  // --- pipeline chart ---
  pipelineChartData = computed<ChartData<'doughnut'>>(() => {
    const colors: Record<string, string> = {
      Draft: '#94a3b8', Submitted: '#f59e0b', Approved: '#4f46e5', Received: '#16a34a', Cancelled: '#dc2626',
    };
    const counts = this.statusCounts();
    return {
      labels: counts.map(s => s.status),
      datasets: [{ data: counts.map(s => s.count), backgroundColor: counts.map(s => colors[s.status] ?? '#94a3b8'), borderWidth: 0, hoverOffset: 4 }],
    };
  });

  readonly pipelineChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true, maintainAspectRatio: false, cutout: '65%',
    plugins: { legend: { position: 'bottom', labels: { boxWidth: 10, padding: 10, font: { size: 11 } } } },
  };

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [orders, invoices, aging] = await Promise.all([
        this.service.getOrders(), this.service.getInvoices(), this.service.getApAging(),
      ]);
      this.orders.set(orders);
      this.invoices.set(invoices);
      this.apAging.set(aging);
    } finally { this.loading.set(false); }
  }
}
