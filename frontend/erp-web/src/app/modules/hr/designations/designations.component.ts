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
import { Designation, DesignationService } from './designation.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-designations',
  standalone: true,
  imports: [
    FormsModule, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent,
  ],
  templateUrl: './designations.component.html',
})
export class DesignationsComponent implements OnInit {
  private readonly designationService = inject(DesignationService);
  private readonly toast = inject(ToastService);

  designations = signal<Designation[]>([]);
  loading = signal(true);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedDesignations = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.designations().slice(start, start + this.pageSize);
  });

  editingId = signal<string | null>(null);
  editingName = '';
  saving = signal(false);
  deletingId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.designations.set(await this.designationService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startEdit(designation: Designation): void {
    this.editingId.set(designation.id);
    this.editingName = designation.name;
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  async saveEdit(designation: Designation): Promise<void> {
    if (!this.editingName.trim()) return;

    this.saving.set(true);
    try {
      await this.designationService.update(designation.id, this.editingName.trim());
      this.designations.update((list) => list.map((d) => (d.id === designation.id ? { ...d, name: this.editingName.trim() } : d)));
      this.editingId.set(null);
      this.toast.success('Designation updated.');
    } catch {
      this.toast.error('Could not update this designation — the name may already be in use.');
    } finally {
      this.saving.set(false);
    }
  }

  async remove(designation: Designation): Promise<void> {
    this.deletingId.set(designation.id);
    try {
      await this.designationService.delete(designation.id);
      this.designations.update((list) => list.filter((d) => d.id !== designation.id));
      this.toast.success('Designation deleted.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not delete this designation.');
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
