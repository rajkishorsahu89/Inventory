import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { OrgUser, UsersService } from '../team/users.service';
import { Project, ProjectMilestone, ProjectService, ProjectStatus } from './project.service';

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

// Same hex values as the stat cards above so the chart reads as one system.
const STATUS_COLORS: Record<ProjectStatus, string> = {
  InProgress: '#4f46e5',
  Completed: '#16a34a',
  OnHold: '#d97706',
  NotStarted: '#9498b0',
};

const MAX_MILESTONE_PROJECTS = 6;

interface MilestoneRow {
  projectId: string;
  projectName: string;
  milestone: ProjectMilestone;
  overdue: boolean;
}

function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-projects-dashboard',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, RouterLink,
    BadgeComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './projects-dashboard.component.html',
})
export class ProjectsDashboardComponent implements OnInit {
  private readonly projectService = inject(ProjectService);
  private readonly usersService = inject(UsersService);

  loading = signal(true);
  loadingMilestones = signal(false);
  projects = signal<Project[]>([]);
  users = signal<OrgUser[]>([]);
  milestoneRows = signal<MilestoneRow[]>([]);

  readonly statusTones = STATUS_TONES;
  readonly statusLabels = STATUS_LABELS;

  readonly today = todayIso();

  readonly totalCount = computed(() => this.projects().length);
  readonly inProgressCount = computed(() => this.projects().filter((p) => p.status === 'InProgress').length);
  readonly completedCount = computed(() => this.projects().filter((p) => p.status === 'Completed').length);
  readonly overdueCount = computed(
    () => this.projects().filter((p) => p.status !== 'Completed' && !!p.endDate && p.endDate < this.today).length,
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

  readonly hasBudgetData = computed(() => this.projects().some((p) => p.budget !== null));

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

  async ngOnInit(): Promise<void> {
    const [projects, users] = await Promise.all([
      this.projectService.getAll(),
      this.usersService.getAll(),
    ]);
    this.projects.set(projects);
    this.users.set(users);
    this.loading.set(false);

    // Load milestones for the first N active projects in the background so
    // the KPI tiles and project list render immediately.
    const activeIds = projects
      .filter((p) => p.status === 'InProgress')
      .slice(0, MAX_MILESTONE_PROJECTS)
      .map((p) => p.id);

    if (activeIds.length > 0) {
      this.loadingMilestones.set(true);
      try {
        const results = await Promise.all(
          activeIds.map((id) =>
            this.projectService.getMilestones(id).then((milestones) => ({ id, milestones })),
          ),
        );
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
        this.loadingMilestones.set(false);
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
}
