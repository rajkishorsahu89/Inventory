import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AiFeatureService } from '../../core/ai-report/ai-feature.service';
import { AiReportPanelComponent } from '../../shared/components/ai-report-panel.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { MaintenanceSchedule, MaintenanceService, MaintenanceWorkOrder } from './maintenance.service';

@Component({
  selector: 'app-maintenance-dashboard',
  standalone: true,
  imports: [DatePipe, RouterLink, AiReportPanelComponent, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './maintenance-dashboard.component.html',
})
export class MaintenanceDashboardComponent implements OnInit {
  private svc = inject(MaintenanceService);
  workOrders = signal<MaintenanceWorkOrder[]>([]);
  schedules = signal<MaintenanceSchedule[]>([]);
  loading = signal(true);
  private readonly aiFeature = inject(AiFeatureService);
  readonly aiEnabled = computed(() => this.aiFeature.isModuleEnabled('maintenance'));
  showAiPanel = signal(false);

  readonly open = computed(() => this.workOrders().filter(w => w.status === 'Open').length);
  readonly inProgress = computed(() => this.workOrders().filter(w => w.status === 'InProgress').length);
  readonly completed = computed(() => this.workOrders().filter(w => w.status === 'Completed').length);
  readonly critical = computed(() => this.workOrders().filter(w => w.priority === 'Critical' && w.status !== 'Completed').length);

  readonly openWorkOrders = computed(() =>
    [...this.workOrders()]
      .filter(w => w.status !== 'Completed')
      .sort((a, b) => {
        const p: Record<string, number> = { Critical: 0, High: 1, Medium: 2, Low: 3 };
        const pd = (p[a.priority] ?? 9) - (p[b.priority] ?? 9);
        if (pd !== 0) return pd;
        return a.dueDate.localeCompare(b.dueDate);
      })
      .slice(0, 8)
  );

  readonly upcomingSchedules = computed(() =>
    [...this.schedules()]
      .filter(s => s.isActive)
      .sort((a, b) => a.nextDueDate.localeCompare(b.nextDueDate))
      .slice(0, 6)
  );

  private static readonly PRIORITY_COLORS: Record<string, string> = {
    Critical: '#ef4444', High: '#f59e0b', Medium: '#6366f1', Low: '#22c55e',
  };

  readonly priorityDistribution = computed(() => {
    const active = this.workOrders().filter(w => w.status !== 'Completed');
    const total = active.length || 1;
    return ['Critical', 'High', 'Medium', 'Low'].map(p => {
      const count = active.filter(w => w.priority === p).length;
      return { priority: p, count, pct: Math.round((count / total) * 100), color: MaintenanceDashboardComponent.PRIORITY_COLORS[p] };
    }).filter(p => p.count > 0);
  });

  readonly priorityDonutGradient = computed(() => {
    const dist = this.priorityDistribution();
    let cur = 0;
    const stops = dist.map(d => { const s = `${d.color} ${cur}% ${cur + d.pct}%`; cur += d.pct; return s; });
    if (cur < 100) stops.push(`#e5e7eb ${cur}% 100%`);
    return `conic-gradient(${stops.join(', ')})`;
  });

  readonly statusBreakdown = computed(() => {
    const all = this.workOrders();
    const total = all.length || 1;
    return [
      { label: 'Open',        count: all.filter(w => w.status === 'Open').length,       color: '#6366f1' },
      { label: 'In Progress', count: all.filter(w => w.status === 'InProgress').length, color: '#f59e0b' },
      { label: 'Completed',   count: all.filter(w => w.status === 'Completed').length,  color: '#22c55e' },
    ].map(s => ({ ...s, pct: Math.round((s.count / total) * 100) })).filter(s => s.count > 0);
  });

  readonly overdueCount = computed(() =>
    this.workOrders().filter(w => w.status !== 'Completed' && w.status !== 'Cancelled' && this.isOverdue(w.dueDate)).length
  );

  readonly overdueWorkOrders = computed(() =>
    this.workOrders()
      .filter(w => w.status !== 'Completed' && w.status !== 'Cancelled' && this.isOverdue(w.dueDate))
      .slice(0, 5)
  );

  async ngOnInit(): Promise<void> {
    try {
      const [wo, sc] = await Promise.all([this.svc.getWorkOrders(), this.svc.getSchedules()]);
      this.workOrders.set(wo);
      this.schedules.set(sc);
    } finally { this.loading.set(false); }
  }

  priorityTone(p: string): 'danger' | 'warning' | 'primary' | 'neutral' {
    if (p === 'Critical') return 'danger';
    if (p === 'High') return 'warning';
    if (p === 'Medium') return 'primary';
    return 'neutral';
  }

  statusTone(s: string): 'primary' | 'warning' | 'success' | 'neutral' {
    if (s === 'Open') return 'primary';
    if (s === 'InProgress') return 'warning';
    if (s === 'Completed') return 'success';
    return 'neutral';
  }

  statusLabel(s: string): string {
    if (s === 'InProgress') return 'In Progress';
    return s;
  }

  todayIso(): string {
    return new Date().toISOString().slice(0, 10);
  }

  isOverdue(date: string): boolean {
    return date.slice(0, 10) < this.todayIso();
  }

  isDueToday(date: string): boolean {
    return date.slice(0, 10) === this.todayIso();
  }
}
