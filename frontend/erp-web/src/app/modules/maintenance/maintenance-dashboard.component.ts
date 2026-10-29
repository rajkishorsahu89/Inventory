import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../shared/components/badge.component';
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
  imports: [DatePipe, RouterLink, BadgeComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './maintenance-dashboard.component.html',
})
export class MaintenanceDashboardComponent implements OnInit {
  private svc = inject(MaintenanceService);
  workOrders = signal<MaintenanceWorkOrder[]>([]);
  schedules = signal<MaintenanceSchedule[]>([]);
  loading = signal(true);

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
