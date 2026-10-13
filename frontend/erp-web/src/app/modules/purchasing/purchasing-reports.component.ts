import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DecimalPipe, SlicePipe } from '@angular/common';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { PurchasingService, PurchaseOrder, SupplierInvoice, ApAging } from './purchasing.service';

@Component({
  selector: 'app-purchasing-reports',
  standalone: true,
  imports: [DecimalPipe, SlicePipe, AiReportPanelComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './purchasing-reports.component.html',
})
export class PurchasingReportsComponent implements OnInit {
  private readonly service = inject(PurchasingService);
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
