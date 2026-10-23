import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { CardComponent } from '../../shared/components/card.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { QualityService, QualityInspection, CorrectiveAction } from './quality.service';

@Component({
  selector: 'app-quality-dashboard',
  standalone: true,
  imports: [DatePipe, RouterLink, PageHeaderComponent, StatCardComponent, CardComponent,
    BadgeComponent, SkeletonComponent, ButtonComponent],
  templateUrl: './quality-dashboard.component.html',
})
export class QualityDashboardComponent implements OnInit {
  private readonly service = inject(QualityService);

  inspections = signal<QualityInspection[]>([]);
  correctiveActions = signal<CorrectiveAction[]>([]);
  loading = signal(true);

  totalCount = computed(() => this.inspections().length);
  pendingCount = computed(() => this.inspections().filter(i => i.status === 'Pending').length);
  passedCount = computed(() => this.inspections().filter(i => i.status === 'Passed').length);
  failedCount = computed(() => this.inspections().filter(i => i.status === 'Failed').length);

  passRate = computed(() => {
    const closed = this.passedCount() + this.failedCount();
    return closed === 0 ? 0 : Math.round(this.passedCount() / closed * 100);
  });

  recentInspections = computed(() =>
    [...this.inspections()]
      .sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime())
      .slice(0, 8)
  );

  inspectorStats = computed(() => {
    const map = new Map<string, { passed: number; failed: number; pending: number }>();
    for (const i of this.inspections()) {
      const s = map.get(i.inspectorName) ?? { passed: 0, failed: 0, pending: 0 };
      if (i.status === 'Passed') s.passed++;
      else if (i.status === 'Failed') s.failed++;
      else s.pending++;
      map.set(i.inspectorName, s);
    }
    return [...map.entries()]
      .map(([name, s]) => ({ name, ...s, total: s.passed + s.failed + s.pending }))
      .sort((a, b) => b.total - a.total)
      .slice(0, 5);
  });

  openActionsCount = computed(() => this.correctiveActions().filter(a => a.status !== 'Closed').length);
  overdueActionsCount = computed(() => {
    const today = new Date(); today.setHours(0,0,0,0);
    return this.correctiveActions().filter(a =>
      a.status !== 'Closed' && !!a.dueDate && new Date(a.dueDate) < today
    ).length;
  });

  caStatusBreakdown = computed(() => {
    const total = this.correctiveActions().length;
    const closed = this.correctiveActions().filter(a => a.status === 'Closed').length;
    const open = this.correctiveActions().filter(a => a.status === 'Open').length;
    const inProg = this.correctiveActions().filter(a => a.status === 'InProgress').length;
    return { total, closed, open, inProg, closedPct: total > 0 ? Math.round(closed / total * 100) : 0 };
  });

  defectRateByType = computed(() => {
    const map = new Map<string, { total: number; failed: number }>();
    for (const i of this.inspections()) {
      const e = map.get(i.referenceType) ?? { total: 0, failed: 0 };
      e.total++;
      if (i.status === 'Failed') e.failed++;
      map.set(i.referenceType, e);
    }
    return [...map.entries()]
      .map(([type, d]) => ({ type, ...d, rate: d.total > 0 ? Math.round(d.failed / d.total * 100) : 0 }))
      .sort((a, b) => b.rate - a.rate);
  });

  topFailingProducts = computed(() => {
    const map = new Map<string, { name: string; total: number; failed: number }>();
    for (const i of this.inspections()) {
      for (const l of i.lines) {
        const e = map.get(l.productId) ?? { name: l.productName, total: 0, failed: 0 };
        e.total++;
        if (l.result === 'Fail') e.failed++;
        map.set(l.productId, e);
      }
    }
    const sorted = [...map.values()]
      .filter(p => p.failed > 0)
      .map(p => ({ ...p, rate: Math.round(p.failed / p.total * 100) }))
      .sort((a, b) => b.failed - a.failed)
      .slice(0, 6);
    const max = sorted[0]?.failed ?? 1;
    return sorted.map(p => ({ ...p, pct: Math.round(p.failed / max * 100) }));
  });

  inspectorWorkload = computed(() => {
    const map = new Map<string, { pending: number; total: number }>();
    for (const i of this.inspections()) {
      const e = map.get(i.inspectorName) ?? { pending: 0, total: 0 };
      e.total++;
      if (i.status === 'Pending') e.pending++;
      map.set(i.inspectorName, e);
    }
    const sorted = [...map.entries()]
      .map(([name, d]) => ({ name, ...d }))
      .filter(e => e.pending > 0)
      .sort((a, b) => b.pending - a.pending)
      .slice(0, 5);
    const max = sorted[0]?.pending ?? 1;
    return sorted.map(e => ({ ...e, pct: Math.round(e.pending / max * 100) }));
  });

  statusTone(status: string): BadgeTone {
    return ({ Pending: 'warning', Passed: 'success', Failed: 'danger' } as Record<string, BadgeTone>)[status] ?? 'neutral';
  }

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [inspections, actions] = await Promise.all([
        this.service.getInspections(),
        this.service.getCorrectiveActions(),
      ]);
      this.inspections.set(inspections);
      this.correctiveActions.set(actions);
    } finally { this.loading.set(false); }
  }
}
