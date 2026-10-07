import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { Employee } from '../hr/employees/employee.service';
import { Project, ProjectService, ProjectTask, TaskStatus } from '../projects/project.service';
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

@Component({
  selector: 'app-my-tasks',
  standalone: true,
  imports: [
    DatePipe,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './my-tasks.component.html',
})
export class MyTasksComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly projectService = inject(ProjectService);

  loading = signal(true);
  profile = signal<Employee | null>(null);
  tasks = signal<MyTask[]>([]);
  statusFilter = signal<TaskStatus | 'All'>('All');

  readonly statusOrder = STATUS_ORDER;
  readonly statusLabels = STATUS_LABELS;

  readonly filteredTasks = computed(() => {
    const filter = this.statusFilter();
    return filter === 'All' ? this.tasks() : this.tasks().filter((t) => t.status === filter);
  });

  readonly tasksByStatus = computed(() => {
    const grouped = new Map<TaskStatus, MyTask[]>(STATUS_ORDER.map((s) => [s, []]));
    for (const t of this.filteredTasks()) {
      grouped.get(t.status)?.push(t);
    }
    return grouped;
  });

  readonly totalByStatus = computed(() => {
    const counts = new Map<TaskStatus, number>();
    for (const s of STATUS_ORDER) {
      counts.set(s, this.tasks().filter((t) => t.status === s).length);
    }
    return counts;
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

  setFilter(status: TaskStatus | 'All'): void {
    this.statusFilter.set(status);
  }

  async moveTask(task: MyTask, newStatus: TaskStatus): Promise<void> {
    if (task.updating || task.status === newStatus) return;
    this.tasks.update((list) => list.map((t) => t.id === task.id ? { ...t, updating: true } : t));
    try {
      await this.projectService.updateTaskStatus(task.projectId, task.id, newStatus);
      this.tasks.update((list) => list.map((t) => t.id === task.id ? { ...t, status: newStatus, updating: false } : t));
    } catch {
      this.tasks.update((list) => list.map((t) => t.id === task.id ? { ...t, updating: false } : t));
    }
  }

  nextStatus(current: TaskStatus): TaskStatus | null {
    const idx = STATUS_ORDER.indexOf(current);
    return idx < STATUS_ORDER.length - 1 ? STATUS_ORDER[idx + 1] : null;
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
