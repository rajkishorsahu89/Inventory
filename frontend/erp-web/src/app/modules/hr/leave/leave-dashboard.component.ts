import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { LeaveAdminService, LeaveRequestAdmin } from './leave-admin.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

const STATUS_COLORS: Record<string, string> = {
  Pending: '#d97706',
  Approved: '#16a34a',
  Rejected: '#ef4444',
  Cancelled: '#9498b0',
};

const TYPE_PALETTE = ['#4f46e5', '#16a34a', '#d97706', '#7c3aed', '#0ea5e9', '#db2777'];

function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-leave-dashboard',
  standalone: true,
  imports: [
    DatePipe, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './leave-dashboard.component.html',
})
export class LeaveDashboardComponent implements OnInit {
  private readonly leaveService = inject(LeaveAdminService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  actioning = signal<string | null>(null);
  requests = signal<LeaveRequestAdmin[]>([]);

  readonly today = todayIso();
  readonly statusTones = STATUS_TONES;

  readonly totalRequests = computed(() => this.requests().length);
  readonly pendingRequests = computed(() => this.requests().filter((r) => r.status === 'Pending'));
  readonly approvedThisMonth = computed(() => {
    const key = todayIso().slice(0, 7);
    return this.requests().filter((r) => r.status === 'Approved' && r.startDate.slice(0, 7) === key);
  });
  readonly onLeaveToday = computed(() =>
    this.requests().filter((r) => r.status === 'Approved' && r.startDate <= this.today && r.endDate >= this.today),
  );

  readonly leaveByTypeChartData = computed<ChartData<'doughnut'>>(() => {
    const counts = new Map<string, number>();
    for (const r of this.requests()) counts.set(r.leaveType, (counts.get(r.leaveType) ?? 0) + 1);
    const entries = [...counts.entries()].sort((a, b) => b[1] - a[1]);
    return {
      labels: entries.map(([t]) => t),
      datasets: [{
        data: entries.map(([, n]) => n),
        backgroundColor: entries.map((_, i) => TYPE_PALETTE[i % TYPE_PALETTE.length]),
        borderWidth: 0, hoverOffset: 6,
      }],
    };
  });

  readonly leaveByStatusChartData = computed<ChartData<'doughnut'>>(() => {
    const statuses = ['Pending', 'Approved', 'Rejected', 'Cancelled'];
    const counts = new Map<string, number>();
    for (const r of this.requests()) counts.set(r.status, (counts.get(r.status) ?? 0) + 1);
    const nonZero = statuses.filter((s) => (counts.get(s) ?? 0) > 0);
    return {
      labels: nonZero,
      datasets: [{
        data: nonZero.map((s) => counts.get(s) ?? 0),
        backgroundColor: nonZero.map((s) => STATUS_COLORS[s]),
        borderWidth: 0, hoverOffset: 6,
      }],
    };
  });

  readonly monthlyTrendChartData = computed<ChartData<'bar'>>(() => {
    const now = new Date();
    const months: { label: string; key: string }[] = [];
    for (let i = 5; i >= 0; i--) {
      const d = new Date(now.getFullYear(), now.getMonth() - i, 1);
      months.push({
        key: `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`,
        label: d.toLocaleString('default', { month: 'short' }),
      });
    }
    const counts = new Map(months.map((m) => [m.key, 0]));
    for (const r of this.requests()) {
      const key = r.startDate.slice(0, 7);
      if (counts.has(key)) counts.set(key, (counts.get(key) ?? 0) + 1);
    }
    return {
      labels: months.map((m) => m.label),
      datasets: [{
        label: 'Requests',
        data: months.map((m) => counts.get(m.key) ?? 0),
        backgroundColor: '#4f46e5',
        borderRadius: 6,
        maxBarThickness: 40,
      }],
    };
  });

  readonly doughnutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true, maintainAspectRatio: false, cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  };

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true, maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      y: { ticks: { stepSize: 1, precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' } },
      x: { grid: { display: false } },
    },
  };

  readonly hasChartData = computed(() => this.requests().length > 0);

  async ngOnInit(): Promise<void> {
    try {
      this.requests.set(await this.leaveService.getAll());
    } catch { /* silent */ }
    this.loading.set(false);
  }

  async approve(id: string): Promise<void> {
    this.actioning.set(id);
    try {
      await this.leaveService.approve(id);
      this.requests.update((list) => list.map((r) => r.id === id ? { ...r, status: 'Approved' } : r));
      this.toast.show('Leave approved', 'success');
    } catch { this.toast.show('Failed to approve', 'error'); }
    finally { this.actioning.set(null); }
  }

  async reject(id: string): Promise<void> {
    this.actioning.set(id);
    try {
      await this.leaveService.reject(id);
      this.requests.update((list) => list.map((r) => r.id === id ? { ...r, status: 'Rejected' } : r));
      this.toast.show('Leave rejected', 'success');
    } catch { this.toast.show('Failed to reject', 'error'); }
    finally { this.actioning.set(null); }
  }
}
