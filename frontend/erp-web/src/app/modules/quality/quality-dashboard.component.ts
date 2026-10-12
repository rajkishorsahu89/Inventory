import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { CardComponent } from '../../shared/components/card.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { QualityService, QualityInspection } from './quality.service';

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

  statusTone(status: string): BadgeTone {
    return ({ Pending: 'warning', Passed: 'success', Failed: 'danger' } as Record<string, BadgeTone>)[status] ?? 'neutral';
  }

  async ngOnInit() {
    this.loading.set(true);
    try { this.inspections.set(await this.service.getInspections()); } finally { this.loading.set(false); }
  }
}
