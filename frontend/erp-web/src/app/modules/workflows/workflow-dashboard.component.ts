import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { WorkflowsService, WorkflowDashboard, DefinitionStats } from './workflows.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { CardComponent } from '../../shared/components/card.component';

@Component({
  selector: 'app-workflow-dashboard',
  standalone: true,
  imports: [CommonModule, DatePipe, RouterLink,
    PageHeaderComponent, ButtonComponent, BadgeComponent, StatCardComponent,
    IconComponent, SkeletonComponent, CardComponent],
  templateUrl: './workflow-dashboard.component.html',
})
export class WorkflowDashboardComponent implements OnInit {
  private svc = inject(WorkflowsService);

  loading  = signal(true);
  error    = signal('');
  data     = signal<WorkflowDashboard | null>(null);

  approvalRate = computed(() => {
    const d = this.data();
    if (!d || d.totalInstances === 0) return 0;
    return Math.round(d.approvedInstances / d.totalInstances * 100);
  });

  async ngOnInit() {
    try {
      this.data.set(await this.svc.getDashboard());
    } catch (e: any) {
      this.error.set(e?.error?.error ?? e?.message ?? 'Failed to load dashboard');
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(s: string): 'success' | 'warning' | 'danger' | 'neutral' {
    if (s === 'Approved') return 'success';
    if (s === 'Rejected') return 'danger';
    if (s === 'Pending')  return 'warning';
    return 'neutral';
  }

  barWidth(value: number, total: number): string {
    if (!total) return '0%';
    return Math.round(value / total * 100) + '%';
  }

  sortedDefs(defs: DefinitionStats[]): DefinitionStats[] {
    return [...defs].sort((a, b) => b.totalRuns - a.totalRuns);
  }
}
