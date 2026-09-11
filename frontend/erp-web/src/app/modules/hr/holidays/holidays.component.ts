import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Holiday, HolidayService } from './holiday.service';

@Component({
  selector: 'app-holidays',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './holidays.component.html',
})
export class HolidaysComponent implements OnInit {
  private readonly holidayService = inject(HolidayService);
  private readonly toast = inject(ToastService);

  holidays = signal<Holiday[]>([]);
  loading = signal(true);

  editingId = signal<string | null>(null);
  editingDate = '';
  editingName = '';
  saving = signal(false);
  deletingId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.holidays.set(await this.holidayService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startEdit(holiday: Holiday): void {
    this.editingId.set(holiday.id);
    this.editingDate = holiday.date;
    this.editingName = holiday.name;
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  async saveEdit(holiday: Holiday): Promise<void> {
    if (!this.editingName.trim() || !this.editingDate) return;

    this.saving.set(true);
    try {
      await this.holidayService.update(holiday.id, { date: this.editingDate, name: this.editingName.trim() });
      this.holidays.update((list) =>
        list.map((h) => (h.id === holiday.id ? { ...h, date: this.editingDate, name: this.editingName.trim() } : h)),
      );
      this.editingId.set(null);
      this.toast.success('Holiday updated.');
    } catch {
      this.toast.error('Could not update this holiday.');
    } finally {
      this.saving.set(false);
    }
  }

  async remove(holiday: Holiday): Promise<void> {
    this.deletingId.set(holiday.id);
    try {
      await this.holidayService.delete(holiday.id);
      this.holidays.update((list) => list.filter((h) => h.id !== holiday.id));
      this.toast.success('Holiday deleted.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not delete this holiday.');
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
