import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { OrgUser, UsersService } from '../team/users.service';
import { CreateProjectRequest, Project, ProjectService, ProjectStatus } from './project.service';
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

const PAGE_SIZE = 20;

@Component({
  selector: 'app-projects',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, PaginationComponent,
    SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './projects.component.html',
})
export class ProjectsComponent implements OnInit {
  private readonly projectService = inject(ProjectService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);

  projects = signal<Project[]>([]);
  users = signal<OrgUser[]>([]);
  loading = signal(true);
  showAddModal = signal(false);
  saving = signal(false);

  search = signal('');
  statusFilter = signal<'All' | ProjectStatus>('All');
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  addForm: CreateProjectRequest = {
    name: '',
    description: '',
    status: 'NotStarted',
    startDate: new Date().toISOString().slice(0, 10),
    endDate: null,
    budget: null,
    ownerId: null,
    contractId: null,
    salesOrderId: null,
  };
  addError = signal('');

  editingProject = signal<Project | null>(null);
  showEditModal = signal(false);

  deletingProject = signal<Project | null>(null);
  deleteSaving = signal(false);
  editForm: CreateProjectRequest = {
    name: '',
    description: '',
    status: 'NotStarted',
    startDate: new Date().toISOString().slice(0, 10),
    endDate: null,
    budget: null,
    ownerId: null,
    contractId: null,
    salesOrderId: null,
  };
  editError = signal('');
  editSaving = signal(false);

  readonly activeCount = computed(() => this.projects().filter((p) => p.status === 'InProgress').length);
  readonly notStartedCount = computed(() => this.projects().filter((p) => p.status === 'NotStarted').length);
  readonly completedCount = computed(() => this.projects().filter((p) => p.status === 'Completed').length);
  readonly overdueCount = computed(() => {
    const today = new Date().toISOString().slice(0, 10);
    return this.projects().filter((p) => p.endDate && p.endDate < today && p.status !== 'Completed').length;
  });

  readonly statusBreakdown = computed(() => {
    const p = this.projects();
    const total = p.length;
    const notStarted = p.filter((x) => x.status === 'NotStarted').length;
    const inProgress = p.filter((x) => x.status === 'InProgress').length;
    const onHold = p.filter((x) => x.status === 'OnHold').length;
    const completed = p.filter((x) => x.status === 'Completed').length;
    return { total, notStarted, inProgress, onHold, completed };
  });

  readonly portfolioHealth = computed(() => {
    const today = new Date().toISOString().slice(0, 10);
    const all = this.projects();
    const completed = all.filter((p) => p.status === 'Completed').length;
    const overdue = all.filter((p) => !!p.endDate && p.endDate < today && p.status !== 'Completed').length;
    const healthy = all.length - completed - overdue;
    const completionRate = all.length > 0 ? Math.round((completed / all.length) * 100) : 0;
    return { total: all.length, completed, overdue, healthy, completionRate };
  });

  readonly ownerWorkload = computed(() => {
    const map = new Map<string, { name: string; total: number; completed: number }>();
    for (const p of this.projects()) {
      const key = p.ownerId ?? '__unassigned__';
      if (!map.has(key)) {
        const name = p.ownerId ? (this.ownerName(p.ownerId) === '—' ? 'Unassigned' : this.ownerName(p.ownerId)) : 'Unassigned';
        map.set(key, { name, total: 0, completed: 0 });
      }
      const e = map.get(key)!;
      e.total++;
      if (p.status === 'Completed') e.completed++;
    }
    return [...map.values()].sort((a, b) => b.total - a.total).slice(0, 6);
  });

  readonly donutSegmentsProjects = computed(() => {
    const s = this.statusBreakdown();
    if (s.total === 0) return [];
    const r = 40;
    const circ = 2 * Math.PI * r;
    const segments = [
      { label: 'Not Started', count: s.notStarted, color: '#94a3b8' },
      { label: 'In Progress', count: s.inProgress, color: '#3b82f6' },
      { label: 'On Hold',     count: s.onHold,     color: '#f59e0b' },
      { label: 'Completed',   count: s.completed,  color: '#10b981' },
    ].filter((x) => x.count > 0);
    let cumPct = 0;
    return segments.map((x) => {
      const pct = x.count / s.total;
      const arcLen = pct * circ;
      const rotation = cumPct * 360 - 90;
      cumPct += pct;
      return { ...x, dasharray: `${arcLen} ${circ}`, rotation };
    });
  });

  readonly upcomingDeadlines = computed(() => {
    const today = new Date().toISOString().slice(0, 10);
    const future = new Date();
    future.setDate(future.getDate() + 14);
    const futureStr = future.toISOString().slice(0, 10);
    return this.projects()
      .filter((p) => !!p.endDate && p.endDate >= today && p.endDate <= futureStr && p.status !== 'Completed')
      .sort((a, b) => a.endDate!.localeCompare(b.endDate!))
      .slice(0, 5)
      .map((p) => {
        const msLeft = new Date(p.endDate!).getTime() - new Date(today).getTime();
        const daysLeft = Math.round(msLeft / (1000 * 60 * 60 * 24));
        return { ...p, daysLeft };
      });
  });

  readonly budgetOverview = computed(() => {
    const all = this.projects();
    const withBudget = all.filter((p) => p.budget !== null && p.budget !== undefined);
    const total = withBudget.reduce((sum, p) => sum + (p.budget ?? 0), 0);
    const top3 = [...withBudget].sort((a, b) => (b.budget ?? 0) - (a.budget ?? 0)).slice(0, 3);
    const maxBudget = top3.length > 0 ? (top3[0].budget ?? 1) : 1;
    return { total, withBudget: withBudget.length, noBudget: all.length - withBudget.length, top3, maxBudget };
  });

  readonly timelineTrend = computed(() => {
    const months: { label: string; key: string; count: number }[] = [];
    const now = new Date();
    for (let i = 5; i >= 0; i--) {
      const d = new Date(now.getFullYear(), now.getMonth() - i, 1);
      const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
      const label = d.toLocaleString('en-US', { month: 'short' }) + " '" + String(d.getFullYear()).slice(2);
      months.push({ label, key, count: 0 });
    }
    for (const p of this.projects()) {
      const key = p.startDate.slice(0, 7);
      const m = months.find((x) => x.key === key);
      if (m) m.count++;
    }
    const max = Math.max(...months.map((m) => m.count), 1);
    return { months, max };
  });

  readonly ownerOptions = computed(() => [
    { value: '', label: 'Unassigned' },
    ...this.users().map((u) => ({ value: u.id, label: `${u.firstName} ${u.lastName}` })),
  ]);

  readonly statusFilterOptions = [
    { value: 'All', label: 'All statuses' },
    { value: 'NotStarted', label: 'Not Started' },
    { value: 'InProgress', label: 'In Progress' },
    { value: 'OnHold', label: 'On Hold' },
    { value: 'Completed', label: 'Completed' },
  ];

  readonly addStatusOptions = [
    { value: 'NotStarted', label: 'Not Started' },
    { value: 'InProgress', label: 'In Progress' },
    { value: 'OnHold', label: 'On Hold' },
    { value: 'Completed', label: 'Completed' },
  ];

  readonly filteredProjects = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.projects().filter((p) => {
      if (status !== 'All' && p.status !== status) return false;
      if (!term) return true;
      return p.name.toLowerCase().includes(term) || p.description.toLowerCase().includes(term);
    });
  });

  readonly pagedProjects = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredProjects().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredProjects();
      this.page.set(1);
    });
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [projects, users] = await Promise.all([
        this.projectService.getAll(),
        this.usersService.getAll().catch(() => [] as OrgUser[]),
      ]);
      this.projects.set(projects);
      this.users.set(users);
    } finally {
      this.loading.set(false);
    }
  }

  openAddModal(): void {
    this.addForm = {
      name: '',
      description: '',
      status: 'NotStarted',
      startDate: new Date().toISOString().slice(0, 10),
      endDate: null,
      budget: null,
      ownerId: null,
      contractId: null,
      salesOrderId: null,
    };
    this.addError.set('');
    this.showAddModal.set(true);
  }

  openEditModal(project: Project): void {
    this.editingProject.set(project);
    this.editForm = {
      name: project.name,
      description: project.description,
      status: project.status,
      startDate: project.startDate,
      endDate: project.endDate,
      budget: project.budget,
      ownerId: project.ownerId,
      contractId: project.contractId,
      salesOrderId: project.salesOrderId,
    };
    this.editError.set('');
    this.showEditModal.set(true);
  }

  async saveEditProject(): Promise<void> {
    const project = this.editingProject();
    if (!project) return;
    if (!this.editForm.name.trim()) {
      this.editError.set('Project name is required.');
      return;
    }
    this.editSaving.set(true);
    this.editError.set('');
    try {
      await this.projectService.update(project.id, {
        ...this.editForm,
        endDate: this.editForm.endDate || null,
        budget: this.editForm.budget !== null && this.editForm.budget !== undefined
          ? Number(this.editForm.budget)
          : null,
        ownerId: this.editForm.ownerId || null,
      });

      this.toast.success('Project updated.');
      this.showEditModal.set(false);
      await this.refresh();
    } catch {
      this.editError.set('Could not update this project. Try again.');
    } finally {
      this.editSaving.set(false);
    }
  }

  deleteProject(project: Project): void {
    this.deletingProject.set(project);
  }

  async confirmDeleteProject(): Promise<void> {
    const project = this.deletingProject();
    if (!project) return;
    this.deleteSaving.set(true);
    try {
      await this.projectService.delete(project.id);
      this.toast.success(`${project.name} deleted.`);
      this.deletingProject.set(null);
      await this.refresh();
    } catch {
      this.toast.error('Could not delete this project.');
    } finally {
      this.deleteSaving.set(false);
    }
  }

  statusLabel(status: string): string {
    return STATUS_LABELS[status] ?? status;
  }

  async saveProject(): Promise<void> {
    if (!this.addForm.name.trim()) {
      this.addError.set('Project name is required.');
      return;
    }
    this.saving.set(true);
    this.addError.set('');
    try {
      await this.projectService.create({
        ...this.addForm,
        endDate: this.addForm.endDate || null,
        budget: this.addForm.budget !== null && this.addForm.budget !== undefined
          ? Number(this.addForm.budget)
          : null,
        ownerId: this.addForm.ownerId || null,
      });
      this.toast.success(`${this.addForm.name} created.`);
      this.showAddModal.set(false);
      await this.refresh();
    } catch {
      this.addError.set('Could not create this project. Try again.');
    } finally {
      this.saving.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  ownerName(ownerId: string | null): string {
    if (!ownerId) return '—';
    const user = this.users().find((u) => u.id === ownerId);
    return user ? `${user.firstName} ${user.lastName}` : '—';
  }

  isOverdue(project: Project): boolean {
    if (!project.endDate || project.status === 'Completed') return false;
    return project.endDate < new Date().toISOString().slice(0, 10);
  }

  formatInr(value: number): string {
    if (value >= 10_000_000) {
      const v = +(value / 10_000_000).toFixed(2);
      return `${this.orgCurrency.symbol()}${v % 1 === 0 ? v.toFixed(0) : v % 0.1 === 0 ? v.toFixed(1) : v.toFixed(2)}Cr`;
    }
    if (value >= 100_000) {
      const v = +(value / 100_000).toFixed(2);
      return `${this.orgCurrency.symbol()}${v % 1 === 0 ? v.toFixed(0) : v % 0.1 === 0 ? v.toFixed(1) : v.toFixed(2)}L`;
    }
    if (value >= 1_000) {
      const v = +(value / 1_000).toFixed(1);
      return `${this.orgCurrency.symbol()}${v % 1 === 0 ? v.toFixed(0) : v.toFixed(1)}K`;
    }
    return `${this.orgCurrency.symbol()}${value}`;
  }

  timelineProgress(project: Project): number {
    if (project.status === 'Completed') return 100;
    if (!project.endDate) return 0;
    const start = new Date(project.startDate).getTime();
    const end = new Date(project.endDate).getTime();
    const now = Date.now();
    if (now <= start) return 0;
    if (now >= end) return 100;
    return Math.round(((now - start) / (end - start)) * 100);
  }
}
