import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ActivatedRoute } from '@angular/router';
import { ToastService } from '../../core/toast/toast.service';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { OrgUser, UsersService } from '../team/users.service';
import {
  Project, ProjectService, ProjectTask, TaskComment,
  TaskPriority, TaskStatus, UpdateTaskRequest,
} from './project.service';

const COLUMNS: { status: TaskStatus; label: string; tone: BadgeTone; bg: string }[] = [
  { status: 'ToDo',       label: 'To Do',       tone: 'neutral', bg: 'bg-fg/[0.04]'   },
  { status: 'InProgress', label: 'In Progress', tone: 'primary', bg: 'bg-primary-bg'  },
  { status: 'Review',     label: 'Review',      tone: 'warning', bg: 'bg-warning-bg'  },
  { status: 'Done',       label: 'Done',        tone: 'success', bg: 'bg-success-bg'  },
];

const PRIORITY_TONES: Record<string, BadgeTone> = { Low: 'neutral', Medium: 'warning', High: 'danger' };

interface BoardTask extends ProjectTask {
  moving: boolean;
}

const TASK_STATUS_OPTIONS = [
  { value: 'ToDo' as TaskStatus, label: 'To Do' },
  { value: 'InProgress' as TaskStatus, label: 'In Progress' },
  { value: 'Review' as TaskStatus, label: 'Review' },
  { value: 'Done' as TaskStatus, label: 'Done' },
];
const PRIORITY_OPTIONS = [
  { value: 'Low' as TaskPriority, label: 'Low' },
  { value: 'Medium' as TaskPriority, label: 'Medium' },
  { value: 'High' as TaskPriority, label: 'High' },
];

@Component({
  selector: 'app-project-board',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './project-board.component.html',
})
export class ProjectBoardComponent implements OnInit {
  private readonly projectService = inject(ProjectService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);

  readonly id = this.route.snapshot.paramMap.get('id')!;

  loading = signal(true);
  project = signal<Project | null>(null);
  tasks = signal<BoardTask[]>([]);
  users = signal<OrgUser[]>([]);
  dragOverColumn = signal<TaskStatus | null>(null);

  // Edit task modal state
  editingTask = signal<ProjectTask | null>(null);
  editTaskForm: UpdateTaskRequest = { title: '', description: '', priority: 'Medium', assigneeId: null, dueDate: null, dependsOnTaskId: null };
  editTaskSaving = signal(false);
  editTaskError = signal('');
  editTaskStatus = signal<TaskStatus>('ToDo');
  taskDetailTab = signal<'details' | 'comments'>('details');
  taskComments = signal<TaskComment[]>([]);
  commentsLoading = signal(false);
  commentText = '';
  editingCommentId = signal<string | null>(null);
  editCommentText = '';
  editCommentSaving = signal(false);
  commentSaving = signal(false);
  deletingTask = signal<ProjectTask | null>(null);
  taskDeleteSaving = signal(false);

  readonly columns = COLUMNS;
  readonly priorityTones = PRIORITY_TONES;
  readonly taskStatusOptions = TASK_STATUS_OPTIONS;
  readonly priorityOptions = PRIORITY_OPTIONS;
  readonly assigneeOptions = computed(() => [
    { value: '', label: 'Unassigned' },
    ...this.users().map((u) => ({ value: u.id, label: `${u.firstName} ${u.lastName}` })),
  ]);

  private readonly userMap = computed(() => new Map(this.users().map((u) => [u.id, u])));
  private draggedTaskId: string | null = null;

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

  onDragStart(task: BoardTask): void {
    this.draggedTaskId = task.id;
  }

  onDragEnd(): void {
    this.draggedTaskId = null;
    this.dragOverColumn.set(null);
  }

  onDragOver(event: DragEvent, status: TaskStatus): void {
    event.preventDefault();
    this.dragOverColumn.set(status);
  }

  onDragLeave(status: TaskStatus): void {
    if (this.dragOverColumn() === status) this.dragOverColumn.set(null);
  }

  async onDrop(status: TaskStatus): Promise<void> {
    this.dragOverColumn.set(null);
    if (!this.draggedTaskId) return;
    const task = this.tasks().find((t) => t.id === this.draggedTaskId);
    if (!task || task.status === status) return;
    this.draggedTaskId = null;
    await this.moveTask(task, status);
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

  ownerName(userId: string | null): string {
    if (!userId) return 'Unknown';
    const u = this.userMap().get(userId);
    return u ? `${u.firstName} ${u.lastName}` : 'Unknown';
  }

  openEditTask(task: BoardTask): void {
    this.editingTask.set(task);
    this.editTaskStatus.set(task.status);
    this.editTaskForm = {
      title: task.title,
      description: task.description,
      priority: task.priority,
      assigneeId: task.assigneeId,
      dueDate: task.dueDate,
      dependsOnTaskId: task.dependsOnTaskId,
    };
    this.editTaskError.set('');
    this.taskDetailTab.set('details');
    this.taskComments.set([]);
    this.loadTaskComments(task.id);
  }

  async loadTaskComments(taskId: string): Promise<void> {
    this.commentsLoading.set(true);
    try {
      const comments = await this.projectService.getTaskComments(this.id, taskId);
      this.taskComments.set(comments);
    } finally {
      this.commentsLoading.set(false);
    }
  }

  async saveEditTask(): Promise<void> {
    const task = this.editingTask();
    if (!task || !this.editTaskForm.title.trim()) {
      this.editTaskError.set('Title is required.');
      return;
    }
    this.editTaskSaving.set(true);
    this.editTaskError.set('');
    try {
      const newStatus = this.editTaskStatus();
      const ops: Promise<unknown>[] = [
        this.projectService.updateTask(this.id, task.id, {
          ...this.editTaskForm,
          assigneeId: this.editTaskForm.assigneeId || null,
          dueDate: this.editTaskForm.dueDate || null,
        }),
      ];
      if (newStatus !== task.status) {
        ops.push(this.projectService.updateTaskStatus(this.id, task.id, newStatus));
      }
      await Promise.all(ops);
      this.toast.success('Task updated.');
      this.editingTask.set(null);
      const updated = await this.projectService.getTasks(this.id);
      this.tasks.set(updated.map((t) => ({ ...t, moving: false })));
    } catch {
      this.editTaskError.set('Could not update this task.');
    } finally {
      this.editTaskSaving.set(false);
    }
  }

  async saveComment(): Promise<void> {
    const task = this.editingTask();
    const text = this.commentText.trim();
    if (!task || !text) return;
    this.commentSaving.set(true);
    try {
      await this.projectService.addTaskComment(this.id, task.id, text);
      this.commentText = '';
      await this.loadTaskComments(task.id);
    } catch {
      this.toast.error('Could not post comment.');
    } finally {
      this.commentSaving.set(false);
    }
  }

  startEditComment(comment: TaskComment): void {
    this.editingCommentId.set(comment.id);
    this.editCommentText = comment.text;
  }

  cancelEditComment(): void {
    this.editingCommentId.set(null);
    this.editCommentText = '';
  }

  async saveEditComment(): Promise<void> {
    const task = this.editingTask();
    const commentId = this.editingCommentId();
    const text = this.editCommentText.trim();
    if (!task || !commentId || !text) return;
    this.editCommentSaving.set(true);
    try {
      await this.projectService.updateTaskComment(this.id, task.id, commentId, text);
      this.editingCommentId.set(null);
      await this.loadTaskComments(task.id);
    } catch {
      this.toast.error('Could not update comment.');
    } finally {
      this.editCommentSaving.set(false);
    }
  }

  async deleteComment(comment: TaskComment): Promise<void> {
    const task = this.editingTask();
    if (!task) return;
    try {
      await this.projectService.deleteTaskComment(this.id, task.id, comment.id);
      this.taskComments.update((list) => list.filter((c) => c.id !== comment.id));
    } catch {
      this.toast.error('Could not delete comment.');
    }
  }

  requestDeleteTask(task: ProjectTask): void {
    this.editingTask.set(null);
    this.deletingTask.set(task);
  }

  async confirmDeleteTask(): Promise<void> {
    const task = this.deletingTask();
    if (!task) return;
    this.taskDeleteSaving.set(true);
    try {
      await this.projectService.deleteTask(this.id, task.id);
      this.tasks.update((list) => list.filter((t) => t.id !== task.id));
      this.toast.success('Task deleted.');
      this.deletingTask.set(null);
    } catch {
      this.toast.error('Could not delete this task.');
    } finally {
      this.taskDeleteSaving.set(false);
    }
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
