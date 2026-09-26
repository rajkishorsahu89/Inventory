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
import { Department, DepartmentService } from './department.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-departments',
  standalone: true,
  imports: [
    FormsModule, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent,
  ],
  templateUrl: './departments.component.html',
})
export class DepartmentsComponent implements OnInit {
  private readonly departmentService = inject(DepartmentService);
  private readonly toast = inject(ToastService);

  departments = signal<Department[]>([]);
  loading = signal(true);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedDepartments = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.departments().slice(start, start + this.pageSize);
  });

  editingId = signal<string | null>(null);
  editingName = '';
  saving = signal(false);
  deletingId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.departments.set(await this.departmentService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startEdit(department: Department): void {
    this.editingId.set(department.id);
    this.editingName = department.name;
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  async saveEdit(department: Department): Promise<void> {
    if (!this.editingName.trim()) return;

    this.saving.set(true);
    try {
      await this.departmentService.update(department.id, this.editingName.trim());
      this.departments.update((list) => list.map((d) => (d.id === department.id ? { ...d, name: this.editingName.trim() } : d)));
      this.editingId.set(null);
      this.toast.success('Department updated.');
    } catch {
      this.toast.error('Could not update this department — the name may already be in use.');
    } finally {
      this.saving.set(false);
    }
  }

  async remove(department: Department): Promise<void> {
    this.deletingId.set(department.id);
    try {
      await this.departmentService.delete(department.id);
      this.departments.update((list) => list.filter((d) => d.id !== department.id));
      this.toast.success('Department deleted.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not delete this department.');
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
