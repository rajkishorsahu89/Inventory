import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { EssService, OnboardingTask } from './ess.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  InProgress: 'primary',
  Completed: 'success',
};

@Component({
  selector: 'app-my-onboarding',
  standalone: true,
  imports: [DatePipe, BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './my-onboarding.component.html',
})
export class MyOnboardingComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  tasks = signal<OnboardingTask[]>([]);
  completingId = signal<string | null>(null);

  pending = computed(() => this.tasks().filter((t) => t.status !== 'Completed'));
  completed = computed(() => this.tasks().filter((t) => t.status === 'Completed'));
  progressPct = computed(() => {
    const total = this.tasks().length;
    if (total === 0) return 0;
    return Math.round((this.completed().length / total) * 100);
  });

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  async ngOnInit(): Promise<void> {
    this.tasks.set(await this.ess.getMyOnboardingTasks());
    this.loading.set(false);
  }

  async complete(task: OnboardingTask): Promise<void> {
    this.completingId.set(task.id);
    try {
      await this.ess.completeOnboardingTask(task.id);
      this.tasks.update((ts) => ts.map((t) => t.id === task.id ? { ...t, status: 'Completed', completedAt: new Date().toISOString() } : t));
      this.toast.success('Task marked as complete.');
    } catch {
      this.toast.error('Could not complete task.');
    } finally {
      this.completingId.set(null);
    }
  }
}
