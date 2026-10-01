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
import { Department, DepartmentService } from './department.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-departments',
  standalone: true,
  imports: [
    FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './departments.component.html',
})
export class DepartmentsComponent implements OnInit {
  private readonly departmentService = inject(DepartmentService);
  private readonly toast = inject(ToastService);

  departments = signal<Department[]>([]);
  loading = signal(true);

  search = signal('');

  filteredDepartments = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.departments();
    return this.departments().filter((d) => d.name.toLowerCase().includes(term));
  });

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedDepartments = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredDepartments().slice(start, start + this.pageSize);
  });

  addingDept = signal(false);
  addName = '';
  addSaving = signal(false);

  editingDept = signal<Department | null>(null);
  editingName = signal('');
  saving = signal(false);
  deletingId = signal<string | null>(null);

  constructor() {
    effect(() => { this.search(); this.page.set(1); });
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.departments.set(await this.departmentService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startAdd(): void {
    this.addName = '';
    this.addingDept.set(true);
  }

  cancelAdd(): void {
    this.addingDept.set(false);
  }

  async confirmAdd(): Promise<void> {
    if (!this.addName.trim()) return;
    this.addSaving.set(true);
    try {
      const id = await this.departmentService.create({ name: this.addName.trim() });
      this.departments.update((list) => [...list, { id, name: this.addName.trim() }]);
      this.addingDept.set(false);
      this.toast.success('Department added.');
    } catch {
      this.toast.error('Could not add this department — the name may already be in use.');
    } finally {
      this.addSaving.set(false);
    }
  }

  openEditModal(dept: Department): void {
    this.editingDept.set(dept);
    this.editingName.set(dept.name);
  }

  closeEditModal(): void {
    this.editingDept.set(null);
    this.editingName.set('');
  }

  async confirmEdit(): Promise<void> {
    const dept = this.editingDept();
    if (!dept || !this.editingName().trim()) return;

    this.saving.set(true);
    try {
      await this.departmentService.update(dept.id, this.editingName().trim());
      this.departments.update((list) => list.map((d) => d.id === dept.id ? { ...d, name: this.editingName().trim() } : d));
      this.closeEditModal();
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
