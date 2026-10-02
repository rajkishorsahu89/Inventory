import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { Training, TrainingEnrollment, TrainingService } from './training.service';

type StatusFilter = 'All' | 'Draft' | 'Published' | 'Archived';

const STATUS_FILTER_OPTIONS: { value: StatusFilter; label: string }[] = [
  { value: 'All', label: 'All' },
  { value: 'Draft', label: 'Draft' },
  { value: 'Published', label: 'Published' },
  { value: 'Archived', label: 'Archived' },
];

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'neutral',
  Published: 'success',
  Archived: 'warning',
};

@Component({
  selector: 'app-training',
  standalone: true,
  imports: [
    DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SelectComponent,
    SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './training.component.html',
})
export class TrainingComponent implements OnInit {
  private readonly trainingService = inject(TrainingService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly statusFilterOptions = STATUS_FILTER_OPTIONS;

  trainings = signal<Training[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  expandedId = signal<string | null>(null);
  enrollmentsByTraining = signal<Record<string, TrainingEnrollment[]>>({});

  showAddModal = signal(false);
  savingTraining = signal(false);
  trainingForm = { title: '', description: '', category: '', durationHours: '', scheduledDate: '' };

  showEnrollModal = signal(false);
  enrollingTrainingId = signal<string | null>(null);
  enrollEmployeeId = signal('');
  savingEnrollment = signal(false);

  showCompleteModal = signal(false);
  completingEnrollmentId = signal<string | null>(null);
  completeScore = signal('');
  completeNotes = signal('');
  savingComplete = signal(false);

  totalCount = computed(() => this.trainings().length);
  publishedCount = computed(() => this.trainings().filter(t => t.status === 'Published').length);
  enrolledCount = computed(() => this.trainings().reduce((s, t) => s + t.enrollmentCount, 0));
  completedCount = computed(() => this.trainings().reduce((s, t) => s + t.completedCount, 0));

  filteredTrainings = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.trainings().filter(t => {
      if (status !== 'All' && t.status !== status) return false;
      if (!term) return true;
      return `${t.title} ${t.category ?? ''} ${t.description ?? ''}`.toLowerCase().includes(term);
    });
  });

  employeeOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Select employee…' },
    ...this.employees().map(e => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  ]);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [trainings, employees] = await Promise.all([
        this.trainingService.getAll(),
        this.employeeService.getAll(),
      ]);
      this.trainings.set(trainings);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
    }
  }

  setStatusFilter(status: StatusFilter): void { this.statusFilter.set(status); }

  statusTone(status: string): BadgeTone { return STATUS_TONES[status] ?? 'neutral'; }

  openAddModal(): void {
    this.trainingForm = { title: '', description: '', category: '', durationHours: '', scheduledDate: '' };
    this.showAddModal.set(true);
  }
  closeAddModal(): void { this.showAddModal.set(false); }

  async saveTraining(): Promise<void> {
    if (!this.trainingForm.title.trim()) return;
    this.savingTraining.set(true);
    try {
      await this.trainingService.create({
        title: this.trainingForm.title.trim(),
        description: this.trainingForm.description.trim() || null,
        category: this.trainingForm.category.trim() || null,
        durationHours: this.trainingForm.durationHours ? parseInt(this.trainingForm.durationHours) : null,
        scheduledDate: this.trainingForm.scheduledDate || null,
      });
      this.showAddModal.set(false);
      await this.refresh();
      this.toast.success('Training created as a draft.');
    } catch {
      this.toast.error('Could not create training.');
    } finally {
      this.savingTraining.set(false);
    }
  }

  async publish(training: Training): Promise<void> {
    this.actingId.set(training.id);
    try {
      await this.trainingService.publish(training.id);
      await this.refresh();
      this.toast.success(`${training.title} published — employees can now be enrolled.`);
    } catch {
      this.toast.error('Could not publish training.');
    } finally {
      this.actingId.set(null);
    }
  }

  async archive(training: Training): Promise<void> {
    this.actingId.set(training.id);
    try {
      await this.trainingService.archive(training.id);
      await this.refresh();
      this.toast.info(`${training.title} archived.`);
    } catch {
      this.toast.error('Could not archive training.');
    } finally {
      this.actingId.set(null);
    }
  }

  async toggleEnrollments(training: Training): Promise<void> {
    if (this.expandedId() === training.id) { this.expandedId.set(null); return; }
    this.expandedId.set(training.id);
    if (!this.enrollmentsByTraining()[training.id]) {
      try {
        const enrollments = await this.trainingService.getEnrollments(training.id);
        this.enrollmentsByTraining.update(m => ({ ...m, [training.id]: enrollments }));
      } catch {
        this.toast.error('Could not load enrollments.');
      }
    }
  }

  openEnrollModal(training: Training): void {
    this.enrollingTrainingId.set(training.id);
    this.enrollEmployeeId.set('');
    this.showEnrollModal.set(true);
  }
  closeEnrollModal(): void { this.showEnrollModal.set(false); }

  async enroll(): Promise<void> {
    if (!this.enrollEmployeeId() || !this.enrollingTrainingId()) return;
    this.savingEnrollment.set(true);
    try {
      await this.trainingService.enroll(this.enrollingTrainingId()!, this.enrollEmployeeId());
      this.showEnrollModal.set(false);
      const id = this.enrollingTrainingId()!;
      const enrollments = await this.trainingService.getEnrollments(id);
      this.enrollmentsByTraining.update(m => ({ ...m, [id]: enrollments }));
      await this.refresh();
      this.toast.success('Employee enrolled.');
    } catch {
      this.toast.error('Could not enroll employee.');
    } finally {
      this.savingEnrollment.set(false);
    }
  }

  openCompleteModal(enrollment: TrainingEnrollment): void {
    this.completingEnrollmentId.set(enrollment.id);
    this.completeScore.set('');
    this.completeNotes.set('');
    this.showCompleteModal.set(true);
  }
  closeCompleteModal(): void { this.showCompleteModal.set(false); }

  async markComplete(): Promise<void> {
    if (!this.completingEnrollmentId()) return;
    this.savingComplete.set(true);
    try {
      const score = this.completeScore() ? parseInt(this.completeScore()) : null;
      await this.trainingService.completeEnrollment(this.completingEnrollmentId()!, score, this.completeNotes() || null);
      this.showCompleteModal.set(false);
      // Refresh the enrollments for whichever training this enrollment belongs to
      const trainingId = Object.entries(this.enrollmentsByTraining()).find(([, enrs]) =>
        enrs.some(e => e.id === this.completingEnrollmentId()))?.[0];
      if (trainingId) {
        const enrollments = await this.trainingService.getEnrollments(trainingId);
        this.enrollmentsByTraining.update(m => ({ ...m, [trainingId]: enrollments }));
      }
      await this.refresh();
      this.toast.success('Enrollment marked complete.');
    } catch {
      this.toast.error('Could not mark enrollment complete.');
    } finally {
      this.savingComplete.set(false);
    }
  }
}
