import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { CalibrationEntry, CalibrationService, CalibrationSessionDetail, CalibrationSessionSummary } from './calibration.service';

interface EditableEntry {
  employeeId: string;
  employeeName: string;
  originalRating: number;
  calibratedRating: number;
  notes: string;
}

@Component({
  selector: 'app-calibration',
  standalone: true,
  imports: [
    DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, IconComponent, InputComponent, PageHeaderComponent,
    SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './calibration.component.html',
})
export class CalibrationComponent implements OnInit {
  private readonly calibrationService = inject(CalibrationService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'HR' }, { label: 'Performance Calibration' }];

  loading = signal(true);
  saving = signal(false);
  closing = signal(false);
  creating = signal(false);
  sessions = signal<CalibrationSessionSummary[]>([]);
  selected = signal<CalibrationSessionDetail | null>(null);
  employees = signal<Employee[]>([]);
  showForm = signal(false);
  editableEntries = signal<EditableEntry[]>([]);

  form = { title: '', periodStart: '', periodEnd: '' };

  openCount = computed(() => this.sessions().filter((s) => s.status === 'Open').length);
  closedCount = computed(() => this.sessions().filter((s) => s.status === 'Closed').length);

  async ngOnInit(): Promise<void> {
    const [sessions, emps] = await Promise.all([
      this.calibrationService.getAll(),
      this.employeeService.getAll(),
    ]);
    this.sessions.set(sessions);
    this.employees.set(emps);
    this.loading.set(false);
  }

  async selectSession(id: string): Promise<void> {
    const detail = await this.calibrationService.getById(id);
    this.selected.set(detail);
    this.editableEntries.set(
      detail.entries.map((e) => ({
        employeeId: e.employeeId,
        employeeName: e.employeeName,
        originalRating: e.originalRating,
        calibratedRating: e.calibratedRating,
        notes: e.notes ?? '',
      }))
    );
  }

  addEntry(): void {
    this.editableEntries.update((es) => [
      ...es,
      { employeeId: '', employeeName: '', originalRating: 3, calibratedRating: 3, notes: '' },
    ]);
  }

  removeEntry(idx: number): void {
    this.editableEntries.update((es) => es.filter((_, i) => i !== idx));
  }

  get employeeOptions() {
    return this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }));
  }

  onEmployeeChange(idx: number, employeeId: string): void {
    const emp = this.employees().find((e) => e.id === employeeId);
    this.editableEntries.update((es) => {
      const copy = [...es];
      copy[idx] = { ...copy[idx], employeeId, employeeName: emp ? `${emp.firstName} ${emp.lastName}` : '' };
      return copy;
    });
  }

  async saveEntries(): Promise<void> {
    const sess = this.selected();
    if (!sess) return;
    const entries = this.editableEntries();
    if (entries.some((e) => !e.employeeId)) {
      this.toast.error('All entries must have an employee selected.');
      return;
    }
    this.saving.set(true);
    try {
      await this.calibrationService.saveEntries(
        sess.id,
        entries.map((e) => ({
          employeeId: e.employeeId,
          originalRating: e.originalRating,
          calibratedRating: e.calibratedRating,
          notes: e.notes.trim() || null,
        }))
      );
      this.toast.success('Entries saved.');
      await this.selectSession(sess.id);
    } catch {
      this.toast.error('Could not save entries.');
    } finally {
      this.saving.set(false);
    }
  }

  async closeSession(): Promise<void> {
    const sess = this.selected();
    if (!sess) return;
    this.closing.set(true);
    try {
      await this.calibrationService.close(sess.id);
      this.toast.success('Session closed.');
      this.sessions.set(await this.calibrationService.getAll());
      await this.selectSession(sess.id);
    } catch {
      this.toast.error('Could not close session.');
    } finally {
      this.closing.set(false);
    }
  }

  async createSession(): Promise<void> {
    if (!this.form.title.trim() || !this.form.periodStart || !this.form.periodEnd) {
      this.toast.error('All fields are required.');
      return;
    }
    this.creating.set(true);
    try {
      const id = await this.calibrationService.create(
        this.form.title.trim(), this.form.periodStart, this.form.periodEnd
      );
      this.toast.success('Session created.');
      this.form = { title: '', periodStart: '', periodEnd: '' };
      this.showForm.set(false);
      this.sessions.set(await this.calibrationService.getAll());
      await this.selectSession(id);
    } catch {
      this.toast.error('Could not create session.');
    } finally {
      this.creating.set(false);
    }
  }
}
