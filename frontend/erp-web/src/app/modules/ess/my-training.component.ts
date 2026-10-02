import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { EssService, TrainingEnrollment } from './ess.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Enrolled: 'primary',
  Completed: 'success',
  Dropped: 'neutral',
};

@Component({
  selector: 'app-my-training',
  standalone: true,
  imports: [
    DatePipe,
    BadgeComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './my-training.component.html',
})
export class MyTrainingComponent implements OnInit {
  private readonly ess = inject(EssService);

  enrollments = signal<TrainingEnrollment[]>([]);
  loading = signal(true);

  enrolledCount = computed(() => this.enrollments().filter(e => e.status === 'Enrolled').length);
  completedCount = computed(() => this.enrollments().filter(e => e.status === 'Completed').length);
  totalHours = computed(() =>
    this.enrollments().filter(e => e.status === 'Completed').reduce((s, e) => s + (e.durationHours ?? 0), 0));

  async ngOnInit(): Promise<void> {
    try {
      this.enrollments.set(await this.ess.getMyTraining());
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: string): BadgeTone { return STATUS_TONES[status] ?? 'neutral'; }
}
