import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { AiSummarizeButtonComponent } from '../../shared/components/ai-summarize-button.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { OrgUser, UsersService } from '../team/users.service';
import { Project, ProjectMilestone, ProjectService, ProjectStatus, ProjectTask } from './project.service';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  NotStarted: 'neutral',
  InProgress: 'primary',
  OnHold: 'warning',
  Completed: 'success',
};

const STATUS_LABELS: Record<string, string> = {
  NotStarted: 'Not Started',
  InProgress: 'In Progress',
  OnHold: 'On Hold',
  Completed: 'Completed',
};

const STATUS_COLORS: Record<ProjectStatus, string> = {
  InProgress: '#4f46e5',
  Completed: '#16a34a',
  OnHold: '#d97706',
  NotStarted: '#9498b0',
};

const MAX_DETAIL_PROJECTS = 6;

interface MilestoneRow {
  projectId: string;
  projectName: string;
  milestone: ProjectMilestone;
  overdue: boolean;
}

interface ProjectDetail {
  id: string;
  tasks: ProjectTask[];
  milestones: ProjectMilestone[];
}

function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-projects-dashboard',
  standalone: true,
  imports: [
    DatePipe, RouterLink,
    AiSummarizeButtonComponent, BadgeComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './projects-dashboard.component.html',
})
export class ProjectsDashboardComponent implements OnInit {
  private readonly projectService = inject(ProjectService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly usersService = inject(UsersService);

  loading = signal(true);
  loadingDetails = signal(false);
  projects = signal<Project[]>([]);
  users = signal<OrgUser[]>([]);
  projectDetails = signal<ProjectDetail[]>([]);
  milestoneRows = signal<MilestoneRow[]>([]);

  readonly statusTones = STATUS_TONES;
  readonly statusLabels = STATUS_LABELS;
  readonly formatInr = (n: number) => this.orgCurrency.abbr(n);
  readonly Math = Math;
  readonly today = todayIso();

  readonly totalCount = computed(() => this.projects().length);
  readonly inProgressCount = computed(() => this.projects().filter((p) => p.status === 'InProgress').length);
  readonly completedCount = computed(() => this.projects().filter((p) => p.status === 'Completed').length);
  readonly overdueCount = computed(
    () => this.projects().filter((p) => p.status !== 'Completed' && !!p.endDate && p.endDate < this.today).length,
  );
  readonly onHoldCount = computed(() => this.projects().filter((p) => p.status === 'OnHold').length);
  readonly notStartedCount = computed(() => this.projects().filter((p) => p.status === 'NotStarted').length);
  readonly upcomingMilestoneCount = computed(
    () => this.milestoneRows().filter((r) => !r.milestone.completedAt).length,
  );

  readonly activeProjects = computed(() =>
    this.projects()
      .filter((p) => p.status === 'InProgress' || p.status === 'OnHold')
      .sort((a, b) => {
        if (!a.endDate && !b.endDate) return 0;
        if (!a.endDate) return 1;
        if (!b.endDate) return -1;
        return a.endDate < b.endDate ? -1 : 1;
      }),
  );

  readonly upcomingMilestones = computed(() =>
    this.milestoneRows()
      .filter((r) => !r.milestone.completedAt)
      .sort((a, b) => (a.milestone.dueDate < b.milestone.dueDate ? -1 : 1))
      .slice(0, 8),
  );

  readonly totalBudget = computed(() =>
    this.projects()
      .filter((p) => p.status === 'InProgress')
      .reduce((sum, p) => sum + (p.budget ?? 0), 0),
  );

  readonly hasBudgetData = computed(() => this.projects().some((p) => p.budget !== null && p.budget > 0));

  readonly statusChartData = computed<ChartData<'doughnut'>>(() => {
    const statuses: ProjectStatus[] = ['InProgress', 'NotStarted', 'OnHold', 'Completed'];
    const counts = statuses.map((s) => this.projects().filter((p) => p.status === s).length);
    return {
      labels: statuses.map((s) => STATUS_LABELS[s]),
      datasets: [{
        data: counts,
        backgroundColor: statuses.map((s) => STATUS_COLORS[s]),
        borderWidth: 0,
        hoverOffset: 6,
      }],
    };
  });

  readonly statusChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: {
      legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } },
    },
  };

  // Horizontal bar chart: budget per active project (only those with a budget set)
  readonly budgetChartData = computed<ChartData<'bar'>>(() => {
    const budgeted = this.activeProjects().filter((p) => p.budget !== null && p.budget > 0);
    return {
      labels: budgeted.map((p) => p.name.length > 18 ? p.name.slice(0, 16) + '…' : p.name),
      datasets: [{
        label: 'Budget',
        data: budgeted.map((p) => p.budget ?? 0),
        backgroundColor: '#4f46e5cc',
        borderRadius: 4,
        borderSkipped: false,
      }],
    };
  });

  readonly budgetChartOptions = computed<ChartConfiguration<'bar'>['options']>(() => {
    const max = Math.max(...this.activeProjects().filter((p) => p.budget).map((p) => p.budget ?? 0), 1);
    return {
      responsive: true,
      maintainAspectRatio: false,
      indexAxis: 'y' as const,
      plugins: {
        legend: { display: false },
        tooltip: {
          callbacks: {
            label: (ctx) => ` ${this.orgCurrency.abbr(ctx.parsed.x ?? 0)}`,
          },
        },
      },
      scales: {
        x: {
          grid: { color: 'rgba(128,128,128,0.15)' },
          ticks: {
            font: { size: 11 },
            callback: (v) => this.orgCurrency.abbr(Number(v)),
            maxTicksLimit: 5,
          },
          max: max * 1.1,
        },
        y: { grid: { display: false }, ticks: { font: { size: 12 } } },
      },
    };
  });

  readonly hasBudgetChart = computed(
    () => this.activeProjects().some((p) => p.budget !== null && p.budget > 0),
  );

  readonly aiContext = computed<Record<string, unknown>>(() => {
    const projects = this.projects();
    const byStatus = projects.reduce((acc, p) => ({ ...acc, [p.status]: (acc[p.status] ?? 0) + 1 }), {} as Record<string, number>);
    const overdue = projects.filter((p) => p.status !== 'Completed' && !!p.endDate && p.endDate < this.today);
    return {
      portfolio: { total: projects.length, byStatus, overdue: overdue.length, totalActiveBudget: this.totalBudget(), withBudget: projects.filter((p) => !!p.budget && p.budget > 0).length },
      activeProjects: this.activeProjects().slice(0, 10).map((p) => ({ name: p.name, endDate: p.endDate, budget: p.budget, memberCount: p.memberIds?.length ?? 0 })),
      overdueProjects: overdue.map((p) => ({ name: p.name, endDate: p.endDate })),
    };
  });

  async ngOnInit(): Promise<void> {
    const [projects, users] = await Promise.all([
      this.projectService.getAll(),
      this.usersService.getAll(),
    ]);
    this.projects.set(projects);
    this.users.set(users);
    this.loading.set(false);

    // Load tasks + milestones for the first N active projects in the background.
    const activeIds = projects
      .filter((p) => p.status === 'InProgress')
      .slice(0, MAX_DETAIL_PROJECTS)
      .map((p) => p.id);

    if (activeIds.length > 0) {
      this.loadingDetails.set(true);
      try {
        const results = await Promise.all(
          activeIds.map((id) =>
            Promise.all([
              this.projectService.getTasks(id),
              this.projectService.getMilestones(id),
            ]).then(([tasks, milestones]) => ({ id, tasks, milestones })),
          ),
        );
        this.projectDetails.set(results);

        const rows: MilestoneRow[] = [];
        for (const { id, milestones } of results) {
          const project = projects.find((p) => p.id === id);
          if (!project) continue;
          for (const m of milestones) {
            rows.push({
              projectId: id,
              projectName: project.name,
              milestone: m,
              overdue: !m.completedAt && m.dueDate < this.today,
            });
          }
        }
        this.milestoneRows.set(rows);
      } catch { /* silent */ } finally {
        this.loadingDetails.set(false);
      }
    }
  }

  ownerName(ownerId: string | null): string {
    if (!ownerId) return '—';
    const u = this.users().find((u) => u.id === ownerId);
    return u ? `${u.firstName} ${u.lastName}` : '—';
  }

  isOverdue(project: Project): boolean {
    return project.status !== 'Completed' && !!project.endDate && project.endDate < this.today;
  }

  taskProgress(projectId: string): { done: number; total: number; pct: number } {
    const detail = this.projectDetails().find((d) => d.id === projectId);
    if (!detail || detail.tasks.length === 0) return { done: 0, total: 0, pct: 0 };
    const done = detail.tasks.filter((t) => t.status === 'Done').length;
    return { done, total: detail.tasks.length, pct: Math.round((done / detail.tasks.length) * 100) };
  }

  milestoneProgress(projectId: string): { done: number; total: number } {
    const detail = this.projectDetails().find((d) => d.id === projectId);
    if (!detail) return { done: 0, total: 0 };
    const done = detail.milestones.filter((m) => !!m.completedAt).length;
    return { done, total: detail.milestones.length };
  }
}
