import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ActivatedRoute } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { OrgUser, UsersService } from '../team/users.service';
import { Project, ProjectService, ProjectTask, TaskStatus } from './project.service';

const COLUMNS: { status: TaskStatus; label: string; tone: BadgeTone }[] = [
  { status: 'ToDo', label: 'To Do', tone: 'neutral' },
  { status: 'InProgress', label: 'In Progress', tone: 'primary' },
  { status: 'Review', label: 'Review', tone: 'warning' },
  { status: 'Done', label: 'Done', tone: 'success' },
];

const PRIORITY_TONES: Record<string, BadgeTone> = { Low: 'neutral', Medium: 'warning', High: 'danger' };

interface BoardTask extends ProjectTask {
  moving: boolean;
}

@Component({
  selector: 'app-project-board',
  standalone: true,
  imports: [
    DatePipe, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './project-board.component.html',
})
export class ProjectBoardComponent implements OnInit {
  private readonly projectService = inject(ProjectService);
  private readonly usersService = inject(UsersService);
  private readonly route = inject(ActivatedRoute);

  readonly id = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  project = signal<Project | null>(null);
  tasks = signal<BoardTask[]>([]);
  users = signal<OrgUser[]>([]);

  readonly columns = COLUMNS;
  readonly priorityTones = PRIORITY_TONES;

  private readonly userMap = computed(() => new Map(this.users().map((u) => [u.id, u])));

  tasksForColumn(status: TaskStatus): BoardTask[] {
    return this.tasks().filter((t) => t.status === status);
  }

  assigneeName(assigneeId: string | null): string {
    if (!assigneeId) return '';
    const u = this.userMap().get(assigneeId);
    return u ? `${u.firstName} ${u.lastName}` : '';
  }

  isOverdue(dueDate: string | null, status: TaskStatus): boolean {
    if (!dueDate || status === 'Done') return false;
    const [y, m, d] = dueDate.split('-').map(Number);
    const today = new Date();
    return new Date(y, m - 1, d) < new Date(today.getFullYear(), today.getMonth(), today.getDate());
  }

  async moveTask(task: BoardTask, newStatus: TaskStatus): Promise<void> {
    if (task.moving || task.status === newStatus) return;
    this.tasks.update((list) => list.map((t) => t.id === task.id ? { ...t, moving: true } : t));
    try {
      await this.projectService.updateTaskStatus(this.id, task.id, newStatus);
      this.tasks.update((list) => list.map((t) => t.id === task.id ? { ...t, status: newStatus, moving: false } : t));
    } catch {
      this.tasks.update((list) => list.map((t) => t.id === task.id ? { ...t, moving: false } : t));
    }
  }

  prevStatus(s: TaskStatus): TaskStatus | null {
    const idx = COLUMNS.findIndex((c) => c.status === s);
    return idx > 0 ? COLUMNS[idx - 1].status : null;
  }

  nextStatus(s: TaskStatus): TaskStatus | null {
    const idx = COLUMNS.findIndex((c) => c.status === s);
    return idx < COLUMNS.length - 1 ? COLUMNS[idx + 1].status : null;
  }

  async ngOnInit(): Promise<void> {
    const [projectResult, tasksResult, usersResult] = await Promise.allSettled([
      this.projectService.getById(this.id),
      this.projectService.getTasks(this.id),
      this.usersService.getAll(),
    ]);
    if (projectResult.status === 'fulfilled') this.project.set(projectResult.value);
    if (tasksResult.status === 'fulfilled') this.tasks.set(tasksResult.value.map((t) => ({ ...t, moving: false })));
    if (usersResult.status === 'fulfilled') this.users.set(usersResult.value);
    this.loading.set(false);
  }
}
