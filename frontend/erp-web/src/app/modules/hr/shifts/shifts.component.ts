import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Shift, ShiftService } from './shift.service';

const PAGE_SIZE = 20;

function toInputTime(value: string): string {
  return value.slice(0, 5);
}

function toApiTime(value: string): string {
  return value.length === 5 ? `${value}:00` : value;
}

@Component({
  selector: 'app-shifts',
  standalone: true,
  imports: [
    FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './shifts.component.html',
})
export class ShiftsComponent implements OnInit {
  private readonly shiftService = inject(ShiftService);
  private readonly toast = inject(ToastService);

  shifts = signal<Shift[]>([]);
  loading = signal(true);

  search = signal('');

  filteredShifts = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.shifts();
    return this.shifts().filter((s) => s.name.toLowerCase().includes(term));
  });

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedShifts = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredShifts().slice(start, start + this.pageSize);
  });

  addingShift = signal(false);
  addForm = { name: '', startTime: '09:00', endTime: '18:00', graceMinutes: 15 };
  addSaving = signal(false);

  editingShift = signal<Shift | null>(null);
  editingForm = { name: '', startTime: '', endTime: '', graceMinutes: 0 };
  saving = signal(false);
  deletingId = signal<string | null>(null);

  constructor() {
    effect(() => { this.search(); this.page.set(1); });
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.shifts.set(await this.shiftService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startAdd(): void {
    this.addForm = { name: '', startTime: '09:00', endTime: '18:00', graceMinutes: 15 };
    this.addingShift.set(true);
  }

  cancelAdd(): void {
    this.addingShift.set(false);
  }

  async confirmAdd(): Promise<void> {
    if (!this.addForm.name.trim() || !this.addForm.startTime || !this.addForm.endTime) return;
    this.addSaving.set(true);
    try {
      const request = {
        name: this.addForm.name.trim(),
        startTime: toApiTime(this.addForm.startTime),
        endTime: toApiTime(this.addForm.endTime),
        graceMinutes: Number(this.addForm.graceMinutes),
      };
      const id = await this.shiftService.create(request);
      this.shifts.update((list) => [...list, { id, ...request }]);
      this.addingShift.set(false);
      this.toast.success('Shift added.');
    } catch {
      this.toast.error('Could not add this shift — the name may already be in use.');
    } finally {
      this.addSaving.set(false);
    }
  }

  openEditModal(shift: Shift): void {
    this.editingShift.set(shift);
    this.editingForm = {
      name: shift.name,
      startTime: toInputTime(shift.startTime),
      endTime: toInputTime(shift.endTime),
      graceMinutes: shift.graceMinutes,
    };
  }

  closeEditModal(): void {
    this.editingShift.set(null);
  }

  async confirmEdit(): Promise<void> {
    const shift = this.editingShift();
    if (!shift || !this.editingForm.name.trim() || !this.editingForm.startTime || !this.editingForm.endTime) return;

    this.saving.set(true);
    try {
      const request = {
        name: this.editingForm.name.trim(),
        startTime: toApiTime(this.editingForm.startTime),
        endTime: toApiTime(this.editingForm.endTime),
        graceMinutes: Number(this.editingForm.graceMinutes),
      };
      await this.shiftService.update(shift.id, request);
      this.shifts.update((list) => list.map((s) => s.id === shift.id ? { ...s, ...request } : s));
      this.closeEditModal();
      this.toast.success('Shift updated.');
    } catch {
      this.toast.error('Could not update this shift — the name may already be in use.');
    } finally {
      this.saving.set(false);
    }
  }

  async remove(shift: Shift): Promise<void> {
    this.deletingId.set(shift.id);
    try {
      await this.shiftService.delete(shift.id);
      this.shifts.update((list) => list.filter((s) => s.id !== shift.id));
      this.toast.success('Shift deleted.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not delete this shift.');
    } finally {
      this.deletingId.set(null);
    }
  }

  shiftHours(shift: Shift): string {
    return `${toInputTime(shift.startTime)} – ${toInputTime(shift.endTime)}`;
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
