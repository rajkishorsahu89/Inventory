import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Project, ProjectService, TimeEntryDto } from '../../projects/project.service';

function getMonday(d: Date): Date {
  const day = d.getDay();
  const diff = d.getDate() - day + (day === 0 ? -6 : 1);
  const m = new Date(d);
  m.setDate(diff);
  m.setHours(0, 0, 0, 0);
  return m;
}

function toIso(d: Date): string {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-hr-timesheet',
  standalone: true,
  imports: [
    FormsModule, DatePipe,
    ButtonComponent, EmptyStateComponent, IconComponent, ModalComponent,
    PageHeaderComponent, SelectComponent, SkeletonComponent,
  ],
  templateUrl: './hr-timesheet.component.html',
})
export class HrTimesheetComponent implements OnInit {
  private readonly svc = inject(ProjectService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  saving = signal(false);
  entries = signal<TimeEntryDto[]>([]);
  projects = signal<Project[]>([]);

  weekStart = signal<Date>(getMonday(new Date()));

  readonly breadcrumbs = [
    { label: 'HR', routerLink: '/hr/dashboard' },
    { label: 'Timesheet' },
  ];

  weekDays = computed(() =>
    Array.from({ length: 7 }, (_, i) => {
      const d = new Date(this.weekStart());
      d.setDate(d.getDate() + i);
      return d;
    }),
  );

  weekEntries = computed(() => {
    const days = new Set(this.weekDays().map(toIso));
    return this.entries().filter((e) => days.has(e.entryDate.slice(0, 10)));
  });

  weekProjects = computed(() => {
    const seen = new Set<string>();
    const result: { id: string; name: string }[] = [];
    for (const e of this.weekEntries()) {
      if (!seen.has(e.projectId)) {
        seen.add(e.projectId);
        result.push({ id: e.projectId, name: e.projectName });
      }
    }
    return result;
  });

  weekTotal = computed(() => this.weekEntries().reduce((s, e) => s + e.hours, 0));

  hoursFor(projectId: string, date: Date): number {
    const iso = toIso(date);
    return this.weekEntries()
      .filter((e) => e.projectId === projectId && e.entryDate.slice(0, 10) === iso)
      .reduce((s, e) => s + e.hours, 0);
  }

  dayTotal(date: Date): number {
    const iso = toIso(date);
    return this.weekEntries().filter((e) => e.entryDate.slice(0, 10) === iso).reduce((s, e) => s + e.hours, 0);
  }

  isToday(d: Date): boolean {
    return toIso(d) === toIso(new Date());
  }

  projectWeekHours(projectId: string): number {
    return this.weekEntries().filter((e) => e.projectId === projectId).reduce((s, e) => s + e.hours, 0);
  }

  toIso = toIso;

  prevWeek(): void {
    const d = new Date(this.weekStart());
    d.setDate(d.getDate() - 7);
    this.weekStart.set(d);
  }

  nextWeek(): void {
    const d = new Date(this.weekStart());
    d.setDate(d.getDate() + 7);
    this.weekStart.set(d);
  }

  goToday(): void {
    this.weekStart.set(getMonday(new Date()));
  }

  weekLabel = computed(() => {
    const days = this.weekDays();
    const s = days[0];
    const e = days[6];
    const fmt = (d: Date) =>
      d.toLocaleDateString('en-GB', { day: 'numeric', month: 'short' });
    return `${fmt(s)} – ${fmt(e)} ${e.getFullYear()}`;
  });

  // Modal
  showModal = signal(false);
  modalError = signal('');
  form: { projectId: string; entryDate: string; hours: number; description: string; isBillable: boolean } = {
    projectId: '', entryDate: '', hours: 8, description: '', isBillable: false,
  };

  projectOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select project —' },
    ...this.projects().map((p) => ({ value: p.id, label: p.name })),
  ]);

  openLogTime(date?: Date, projectId?: string): void {
    this.form = {
      projectId: projectId ?? '',
      entryDate: date ? toIso(date) : toIso(new Date()),
      hours: 8,
      description: '',
      isBillable: false,
    };
    this.modalError.set('');
    this.showModal.set(true);
  }

  async saveLogTime(): Promise<void> {
    if (!this.form.projectId) { this.modalError.set('Select a project.'); return; }
    if (!this.form.entryDate) { this.modalError.set('Select a date.'); return; }
    if (this.form.hours <= 0 || this.form.hours > 24) { this.modalError.set('Hours must be between 0.5 and 24.'); return; }
    const project = this.projects().find((p) => p.id === this.form.projectId);
    this.saving.set(true);
    try {
      await this.svc.logTime(this.form.projectId, {
        projectId: this.form.projectId,
        projectName: project?.name ?? '',
        employeeName: '',
        entryDate: this.form.entryDate,
        hours: this.form.hours,
        description: this.form.description,
        isBillable: this.form.isBillable,
        billingRate: null,
      });
      this.entries.set(await this.svc.getAllTimeEntries());
      this.showModal.set(false);
      this.toast.success('Time logged.');
    } catch {
      this.modalError.set('Failed to log time. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  async ngOnInit(): Promise<void> {
    const [entries, projects] = await Promise.all([
      this.svc.getAllTimeEntries().catch(() => [] as TimeEntryDto[]),
      this.svc.getAll().catch(() => [] as Project[]),
    ]);
    this.entries.set(entries);
    this.projects.set(projects);
    this.loading.set(false);
  }
}
