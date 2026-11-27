import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { QualityInspection, QualityMetrics, QualityService } from './quality.service';

@Component({
  selector: 'app-quality-reports',
  standalone: true,
  imports: [FormsModule, AiReportPanelComponent, ButtonComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './quality-reports.component.html',
})
export class QualityReportsComponent implements OnInit {
  private readonly service = inject(QualityService);
  protected readonly aiFeature = inject(AiFeatureService);

  inspections = signal<QualityInspection[]>([]);
  metrics = signal<QualityMetrics | null>(null);
  loading = signal(true);
  activeTab = signal<'overview' | 'inspector' | 'product' | 'trend'>('overview');
  showAiPanel = signal(false);

  // --- summary ---
  totalCount = computed(() => this.inspections().length);
  passedCount = computed(() => this.inspections().filter(i => i.status === 'Passed').length);
  failedCount = computed(() => this.inspections().filter(i => i.status === 'Failed').length);
  pendingCount = computed(() => this.inspections().filter(i => i.status === 'Pending').length);
  passRate = computed(() => {
    const closed = this.passedCount() + this.failedCount();
    return closed === 0 ? 0 : Math.round(this.passedCount() / closed * 100);
  });

  // --- by reference type ---
  byType = computed(() => {
    const map = new Map<string, { total: number; passed: number; failed: number; pending: number }>();
    for (const i of this.inspections()) {
      const e = map.get(i.referenceType) ?? { total: 0, passed: 0, failed: 0, pending: 0 };
      e.total++;
      if (i.status === 'Passed') e.passed++;
      else if (i.status === 'Failed') e.failed++;
      else e.pending++;
      map.set(i.referenceType, e);
    }
    return [...map.entries()].map(([type, d]) => ({ type, ...d })).sort((a, b) => b.total - a.total);
  });

  maxTypeTotal = computed(() => Math.max(...this.byType().map(t => t.total), 1));

  // --- inspector performance ---
  inspectorStats = computed(() => {
    const map = new Map<string, { total: number; passed: number; failed: number; pending: number }>();
    for (const i of this.inspections()) {
      const e = map.get(i.inspectorName) ?? { total: 0, passed: 0, failed: 0, pending: 0 };
      e.total++;
      if (i.status === 'Passed') e.passed++;
      else if (i.status === 'Failed') e.failed++;
      else e.pending++;
      map.set(i.inspectorName, e);
    }
    return [...map.entries()]
      .map(([name, d]) => ({ name, ...d, passRate: d.total > 0 ? Math.round(d.passed / (d.passed + d.failed || 1) * 100) : 0 }))
      .sort((a, b) => b.total - a.total);
  });

  // --- product fail rates ---
  productStats = computed(() => {
    const map = new Map<string, { name: string; total: number; failed: number }>();
    for (const i of this.inspections()) {
      for (const l of i.lines) {
        const e = map.get(l.productId) ?? { name: l.productName, total: 0, failed: 0 };
        e.total++;
        if (l.result === 'Fail') e.failed++;
        map.set(l.productId, e);
      }
    }
    return [...map.values()]
      .filter(p => p.total > 0)
      .map(p => ({ ...p, failRate: Math.round(p.failed / p.total * 100) }))
      .sort((a, b) => b.failRate - a.failRate)
      .slice(0, 10);
  });

  // --- monthly trend ---
  readonly trendYear = signal(new Date().getFullYear());
  readonly trendYearOptions = Array.from({ length: 5 }, (_, i) => new Date().getFullYear() - i)
    .map(y => ({ value: y, label: String(y) }));

  monthlyTrend = computed(() => {
    const year = this.trendYear();
    return Array.from({ length: 12 }, (_, m) => {
      const monthInspections = this.inspections().filter(i => {
        const d = new Date(i.createdAt);
        return d.getFullYear() === year && d.getMonth() === m;
      });
      const total = monthInspections.length;
      const passed = monthInspections.filter(i => i.status === 'Passed').length;
      const failed = monthInspections.filter(i => i.status === 'Failed').length;
      const pending = monthInspections.filter(i => i.status === 'Pending').length;
      const rate = (passed + failed) > 0 ? Math.round(passed / (passed + failed) * 100) : null;
      return {
        label: new Date(year, m, 1).toLocaleString('default', { month: 'short' }),
        total, passed, failed, pending, rate,
      };
    });
  });

  maxMonthTotal = computed(() => Math.max(...this.monthlyTrend().map(m => m.total), 1));

  statusTone(status: string): BadgeTone {
    return ({ Passed: 'success', Failed: 'danger', Pending: 'warning' } as Record<string, BadgeTone>)[status] ?? 'neutral';
  }

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [inspections, metrics] = await Promise.all([
        this.service.getInspections(),
        this.service.getMetrics(),
      ]);
      this.inspections.set(inspections);
      this.metrics.set(metrics);
    } finally { this.loading.set(false); }
  }
}
