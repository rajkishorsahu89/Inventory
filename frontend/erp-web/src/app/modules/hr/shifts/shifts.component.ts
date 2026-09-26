import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Shift, ShiftService } from './shift.service';

const PAGE_SIZE = 20;

// The API's TimeOnly fields come back as "HH:mm:ss" — <input type="time"> only
// understands "HH:mm", so every read trims to 5 chars and every write pads a
// ":00" back on before it's sent.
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
    FormsModule, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent,
  ],
  templateUrl: './shifts.component.html',
})
export class ShiftsComponent implements OnInit {
  private readonly shiftService = inject(ShiftService);
  private readonly toast = inject(ToastService);

  shifts = signal<Shift[]>([]);
  loading = signal(true);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedShifts = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.shifts().slice(start, start + this.pageSize);
  });

  editingId = signal<string | null>(null);
  editingForm = { name: '', startTime: '', endTime: '', graceMinutes: 0 };
  saving = signal(false);
  deletingId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.shifts.set(await this.shiftService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startEdit(shift: Shift): void {
    this.editingId.set(shift.id);
    this.editingForm = {
      name: shift.name,
      startTime: toInputTime(shift.startTime),
      endTime: toInputTime(shift.endTime),
      graceMinutes: shift.graceMinutes,
    };
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  async saveEdit(shift: Shift): Promise<void> {
    if (!this.editingForm.name.trim() || !this.editingForm.startTime || !this.editingForm.endTime) return;

    this.saving.set(true);
    try {
      const request = {
        name: this.editingForm.name.trim(),
        startTime: toApiTime(this.editingForm.startTime),
        endTime: toApiTime(this.editingForm.endTime),
        graceMinutes: Number(this.editingForm.graceMinutes),
      };
      await this.shiftService.update(shift.id, request);
      this.shifts.update((list) => list.map((s) => (s.id === shift.id ? { ...s, ...request } : s)));
      this.editingId.set(null);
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

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
