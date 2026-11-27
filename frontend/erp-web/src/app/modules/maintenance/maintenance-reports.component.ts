import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { MaintenanceCostReport, MaintenanceService, MaintenanceWorkOrder, MaintenanceSchedule } from './maintenance.service';
import { AiSummarizeButtonComponent } from '../../shared/components/ai-summarize-button.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { IconComponent } from '../../shared/components/icon.component';

@Component({
  selector: 'app-maintenance-reports',
  standalone: true,
  imports: [CommonModule, CurrencyPipe, DatePipe, FormsModule, RouterLink,
    AiSummarizeButtonComponent, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent,
    BadgeComponent, StatCardComponent, IconComponent],
  templateUrl: './maintenance-reports.component.html',
})
export class MaintenanceReportsComponent implements OnInit {
  private svc = inject(MaintenanceService);
  readonly orgCurrency = inject(OrgCurrencyService);

  workOrders = signal<MaintenanceWorkOrder[]>([]);
  schedules = signal<MaintenanceSchedule[]>([]);
  loading = signal(true);

  // Cost report
  selectedYear = signal(new Date().getFullYear());
  readonly yearOptions = [
    new Date().getFullYear() - 2, new Date().getFullYear() - 1,
    new Date().getFullYear(), new Date().getFullYear() + 1,
  ];
  costReport = signal<MaintenanceCostReport | null>(null);
  costReportLoading = signal(false);

  // ── KPI computeds ──────────────────────────────────────────────────────────
  readonly total = computed(() => this.workOrders().length);
  readonly completed = computed(() => this.workOrders().filter(w => w.status === 'Completed').length);
  readonly inProgress = computed(() => this.workOrders().filter(w => w.status === 'InProgress').length);
  readonly overdue = computed(() => this.workOrders().filter(w => this.isOverdue(w)).length);
  readonly completionRate = computed(() => this.total() ? Math.round((this.completed() / this.total()) * 100) : 0);

  // ── Cost analysis ──────────────────────────────────────────────────────────
  readonly woWithActual = computed(() => this.workOrders().filter(w => w.actualCost !== null));
  readonly totalEstimated = computed(() => this.workOrders().reduce((s, w) => s + w.estimatedCost, 0));
  readonly totalActual = computed(() => this.woWithActual().reduce((s, w) => s + (w.actualCost ?? 0), 0));
  readonly costVariance = computed(() => this.totalActual() - this.woWithActual().reduce((s, w) => s + w.estimatedCost, 0));
  readonly isOverBudget = computed(() => this.costVariance() > 0);

  readonly estimatedBarWidth = computed(() => {
    const max = Math.max(this.totalEstimated(), this.totalActual(), 1);
    return Math.round((this.totalEstimated() / max) * 100);
  });
  readonly actualBarWidth = computed(() => {
    const max = Math.max(this.totalEstimated(), this.totalActual(), 1);
    return Math.round((this.totalActual() / max) * 100);
  });

  // ── Priority breakdown ─────────────────────────────────────────────────────
  readonly PRIORITY_ORDER = ['Critical', 'High', 'Normal', 'Low'];
  readonly PRIORITY_COLORS: Record<string, string> = {
    Critical: 'bg-danger', High: 'bg-warning', Normal: 'bg-primary', Low: 'bg-fg-subtle',
  };
  readonly PRIORITY_TEXT: Record<string, string> = {
    Critical: 'text-danger', High: 'text-warning', Normal: 'text-primary', Low: 'text-fg-muted',
  };

  readonly priorityBreakdown = computed(() => {
    const total = this.total() || 1;
    return this.PRIORITY_ORDER.map(p => ({
      label: p,
      count: this.workOrders().filter(w => w.priority === p).length,
      pct: Math.round((this.workOrders().filter(w => w.priority === p).length / total) * 100),
      color: this.PRIORITY_COLORS[p],
    })).filter(p => p.count > 0);
  });

  // ── Status breakdown ───────────────────────────────────────────────────────
  readonly STATUS_COLORS: Record<string, string> = {
    Open: 'bg-fg-subtle', InProgress: 'bg-primary', Completed: 'bg-success', Cancelled: 'bg-danger',
  };
  readonly statusBreakdown = computed(() => {
    const statuses = ['Open', 'InProgress', 'Completed', 'Cancelled'];
    const total = this.total() || 1;
    return statuses.map(s => ({
      label: s === 'InProgress' ? 'In Progress' : s,
      count: this.workOrders().filter(w => w.status === s).length,
      pct: Math.round((this.workOrders().filter(w => w.status === s).length / total) * 100),
      color: this.STATUS_COLORS[s],
    })).filter(s => s.count > 0);
  });

  // ── Completion trend (last 6 months) ──────────────────────────────────────
  readonly completionTrend = computed(() => {
    const now = new Date();
    return Array.from({ length: 6 }, (_, i) => {
      const d = new Date(now.getFullYear(), now.getMonth() - (5 - i), 1);
      const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
      const count = this.workOrders().filter(w =>
        w.status === 'Completed' && w.completedAt && w.completedAt.startsWith(key)
      ).length;
      return { label: d.toLocaleDateString('en-US', { month: 'short' }), count };
    });
  });
  readonly trendMax = computed(() => Math.max(...this.completionTrend().map(m => m.count), 1));

  // ── Schedule compliance ────────────────────────────────────────────────────
  readonly activeSchedules = computed(() => this.schedules().filter(s => s.isActive));
  readonly overdueSchedules = computed(() => {
    const today = new Date().toISOString().slice(0, 10);
    return this.activeSchedules().filter(s => s.nextDueDate.slice(0, 10) < today);
  });
  readonly scheduleComplianceRate = computed(() => {
    const active = this.activeSchedules().length;
    if (!active) return 100;
    return Math.round(((active - this.overdueSchedules().length) / active) * 100);
  });

  // ── Avg completion days ────────────────────────────────────────────────────
  readonly avgCompletionDays = computed(() => {
    const done = this.workOrders().filter(w => w.status === 'Completed' && w.completedAt);
    if (!done.length) return 0;
    const total = done.reduce((sum, w) => {
      const created = new Date(w.createdAt).getTime();
      const completed = new Date(w.completedAt!).getTime();
      return sum + (completed - created) / (1000 * 60 * 60 * 24);
    }, 0);
    return Math.round(total / done.length);
  });

  readonly aiContext = computed(() => ({
    totalWorkOrders: this.total(),
    completed: this.completed(),
    inProgress: this.inProgress(),
    overdue: this.overdue(),
    completionRate: this.completionRate(),
    avgCompletionDays: this.avgCompletionDays(),
    totalEstimatedCost: this.totalEstimated(),
    totalActualCost: this.totalActual(),
    costVariance: this.costVariance(),
    isOverBudget: this.isOverBudget(),
    activeSchedules: this.activeSchedules().length,
    overdueSchedules: this.overdueSchedules().length,
    scheduleComplianceRate: this.scheduleComplianceRate(),
    priorityBreakdown: this.priorityBreakdown().map(p => ({ priority: p.label, count: p.count, pct: p.pct })),
  }));

  isOverdue(w: MaintenanceWorkOrder): boolean {
    return w.status !== 'Completed' && w.status !== 'Cancelled' && new Date(w.dueDate) < new Date();
  }

  async ngOnInit(): Promise<void> {
    try {
      const [wos, scheds] = await Promise.all([
        this.svc.getWorkOrders(), this.svc.getSchedules(),
      ]);
      this.workOrders.set(wos);
      this.schedules.set(scheds);
    } finally { this.loading.set(false); }
    await this.loadCostReport();
  }

  async loadCostReport() {
    this.costReportLoading.set(true);
    try { this.costReport.set(await this.svc.getCostReport(this.selectedYear())); }
    catch { }
    finally { this.costReportLoading.set(false); }
  }

  async changeYear(year: number) {
    this.selectedYear.set(year);
    await this.loadCostReport();
  }
}
