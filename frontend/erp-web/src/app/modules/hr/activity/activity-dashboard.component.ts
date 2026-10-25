import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ActivityService, EmployeeActivityDto } from './activity.service';

@Component({
  selector: 'app-activity-dashboard',
  standalone: true,
  imports: [DatePipe, RouterLink, BadgeComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './activity-dashboard.component.html',
})
export class ActivityDashboardComponent implements OnInit {
  private readonly activityService = inject(ActivityService);

  loading = signal(true);
  enabled = signal(false);
  employees = signal<EmployeeActivityDto[]>([]);

  readonly onlineCount = computed(() => this.employees().filter(e => e.isOnline).length);
  readonly activeCount = computed(() => this.employees().filter(e => e.isActive).length);
  readonly offlineCount = computed(() => this.employees().filter(e => !e.isOnline).length);

  async ngOnInit(): Promise<void> {
    try {
      const res = await this.activityService.getDashboard();
      this.enabled.set(res.enabled);
      this.employees.set(res.employees);
    } finally {
      this.loading.set(false);
    }
  }

  formatHours(seconds: number): string {
    const h = Math.floor(seconds / 3600);
    const m = Math.floor((seconds % 3600) / 60);
    return h > 0 ? `${h}h ${m}m` : `${m}m`;
  }

  statusLabel(emp: EmployeeActivityDto): string {
    if (emp.isActive) return 'Active';
    if (emp.isOnline) return 'Idle';
    return 'Offline';
  }

  statusTone(emp: EmployeeActivityDto): 'success' | 'warning' | 'neutral' {
    if (emp.isActive) return 'success';
    if (emp.isOnline) return 'warning';
    return 'neutral';
  }
}
