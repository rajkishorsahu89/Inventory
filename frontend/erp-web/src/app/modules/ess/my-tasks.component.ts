import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { Employee } from '../hr/employees/employee.service';
import { Project, ProjectService, ProjectTask, TaskComment, TaskStatus } from '../projects/project.service';
import { EssService } from './ess.service';

interface MyTask extends ProjectTask {
  projectName: string;
  updating: boolean;
}

const STATUS_ORDER: TaskStatus[] = ['ToDo', 'InProgress', 'Review', 'Done'];
const STATUS_LABELS: Record<TaskStatus, string> = {
  ToDo: 'To Do',
  InProgress: 'In Progress',
  Review: 'Review',
  Done: 'Done',
};
const STATUS_COLORS: Record<TaskStatus, string> = {
  ToDo: 'bg-fg-subtle/20 text-fg-muted',
  InProgress: 'bg-primary-bg text-primary',
  Review: 'bg-warning-bg text-warning',
  Done: 'bg-success-bg text-success',
};

@Component({
  selector: 'app-my-tasks',
  standalone: true,
  imports: [
    DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './my-tasks.component.html',
})
export class MyTasksComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly projectService = inject(ProjectService);

  loading = signal(true);
  profile = signal<Employee | null>(null);
  tasks = signal<MyTask[]>([]);

  // Drag state
  draggingTaskId = signal<string | null>(null);
  dragOverStatus = signal<TaskStatus | null>(null);

  onDragStart(task: MyTask): void {
    this.draggingTaskId.set(task.id);
  }

  onDragEnd(): void {
    this.draggingTaskId.set(null);
    this.dragOverStatus.set(null);
  }

  onDragOver(event: DragEvent, status: TaskStatus): void {
    event.preventDefault();
    this.dragOverStatus.set(status);
  }

  onDragLeave(status: TaskStatus): void {
    if (this.dragOverStatus() === status) this.dragOverStatus.set(null);
  }

  async onDrop(event: DragEvent, newStatus: TaskStatus): Promise<void> {
    event.preventDefault();
    this.dragOverStatus.set(null);
    const taskId = this.draggingTaskId();
    if (!taskId) return;
    const task = this.tasks().find((t) => t.id === taskId);
    if (!task || task.status === newStatus) { this.draggingTaskId.set(null); return; }
    this.draggingTaskId.set(null);
    await this.moveTask(task, newStatus);
  }

  // Detail panel
  selectedTask = signal<MyTask | null>(null);
  comments = signal<TaskComment[]>([]);
  loadingComments = signal(false);
  newComment = signal('');
  savingComment = signal(false);

  readonly statusOrder = STATUS_ORDER;
  readonly statusLabels = STATUS_LABELS;
  readonly statusColors = STATUS_COLORS;

  readonly totalByStatus = computed(() => {
    const counts = new Map<TaskStatus, number>();
    for (const s of STATUS_ORDER) {
      counts.set(s, this.tasks().filter((t) => t.status === s).length);
    }
    return counts;
  });

  readonly tasksByStatus = computed(() => {
    const grouped = new Map<TaskStatus, MyTask[]>(STATUS_ORDER.map((s) => [s, []]));
    for (const t of this.tasks()) grouped.get(t.status)?.push(t);
    return grouped;
  });

  priorityTone(priority: string): BadgeTone {
    if (priority === 'High') return 'danger';
    if (priority === 'Medium') return 'warning';
    return 'neutral';
  }

  statusTone(status: TaskStatus): BadgeTone {
    if (status === 'Done') return 'success';
    if (status === 'InProgress') return 'primary';
    if (status === 'Review') return 'warning';
    return 'neutral';
  }

  isOverdue(dueDate: string | null): boolean {
    if (!dueDate) return false;
    const [y, m, d] = dueDate.split('-').map(Number);
    return new Date(y, m - 1, d) < new Date(new Date().getFullYear(), new Date().getMonth(), new Date().getDate());
  }

  nextStatus(current: TaskStatus): TaskStatus | null {
    const idx = STATUS_ORDER.indexOf(current);
    return idx < STATUS_ORDER.length - 1 ? STATUS_ORDER[idx + 1] : null;
  }

  async moveTask(task: MyTask, newStatus: TaskStatus): Promise<void> {
    if (task.updating || task.status === newStatus) return;
    this.tasks.update((list) => list.map((t) => t.id === task.id ? { ...t, updating: true } : t));
    // keep selected task in sync
    if (this.selectedTask()?.id === task.id) {
      this.selectedTask.update((t) => t ? { ...t, updating: true } : t);
    }
    try {
      await this.projectService.updateTaskStatus(task.projectId, task.id, newStatus);
      this.tasks.update((list) => list.map((t) => t.id === task.id ? { ...t, status: newStatus, updating: false } : t));
      if (this.selectedTask()?.id === task.id) {
        this.selectedTask.update((t) => t ? { ...t, status: newStatus, updating: false } : t);
      }
    } catch {
      this.tasks.update((list) => list.map((t) => t.id === task.id ? { ...t, updating: false } : t));
      if (this.selectedTask()?.id === task.id) {
        this.selectedTask.update((t) => t ? { ...t, updating: false } : t);
      }
    }
  }

  async openTask(task: MyTask): Promise<void> {
    this.selectedTask.set(task);
    this.comments.set([]);
    this.newComment.set('');
    this.loadingComments.set(true);
    try {
      this.comments.set(await this.projectService.getTaskComments(task.projectId, task.id));
    } finally {
      this.loadingComments.set(false);
    }
  }

  closePanel(): void {
    this.selectedTask.set(null);
    this.comments.set([]);
  }

  async submitComment(): Promise<void> {
    const task = this.selectedTask();
    const text = this.newComment().trim();
    if (!task || !text) return;
    this.savingComment.set(true);
    try {
      await this.projectService.addTaskComment(task.projectId, task.id, text);
      this.comments.set(await this.projectService.getTaskComments(task.projectId, task.id));
      this.newComment.set('');
    } finally {
      this.savingComment.set(false);
    }
  }

  async ngOnInit(): Promise<void> {
    const [profileResult, projectsResult] = await Promise.allSettled([
      this.ess.getMyProfile(),
      this.projectService.getAll(),
    ]);
    if (profileResult.status !== 'fulfilled' || projectsResult.status !== 'fulfilled') {
      this.loading.set(false);
      return;
    }
    const myProfile = profileResult.value;
    this.profile.set(myProfile);
    const projects: Project[] = projectsResult.value;

    const taskResults = await Promise.allSettled(
      projects.map((p) => this.projectService.getTasks(p.id).then((tasks) => ({ project: p, tasks }))),
    );

    const myTasks: MyTask[] = [];
    for (const result of taskResults) {
      if (result.status !== 'fulfilled') continue;
      const { project, tasks } = result.value;
      for (const t of tasks) {
        if (myProfile.userId && t.assigneeId === myProfile.userId) {
          myTasks.push({ ...t, projectName: project.name, updating: false });
        }
      }
    }
    myTasks.sort((a, b) => {
      const si = STATUS_ORDER.indexOf(a.status) - STATUS_ORDER.indexOf(b.status);
      if (si !== 0) return si;
      if (a.dueDate && b.dueDate) return a.dueDate.localeCompare(b.dueDate);
      if (a.dueDate) return -1;
      if (b.dueDate) return 1;
      return 0;
    });
    this.tasks.set(myTasks);
    this.loading.set(false);
  }
}
