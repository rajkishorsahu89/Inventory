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
import { Designation, DesignationService } from './designation.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-designations',
  standalone: true,
  imports: [
    FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './designations.component.html',
})
export class DesignationsComponent implements OnInit {
  private readonly designationService = inject(DesignationService);
  private readonly toast = inject(ToastService);

  designations = signal<Designation[]>([]);
  loading = signal(true);

  search = signal('');

  filteredDesignations = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.designations();
    return this.designations().filter((d) => d.name.toLowerCase().includes(term));
  });

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedDesignations = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredDesignations().slice(start, start + this.pageSize);
  });

  addingDesignation = signal(false);
  addName = '';
  addSaving = signal(false);

  editingDesignation = signal<Designation | null>(null);
  editingName = signal('');
  saving = signal(false);
  deletingId = signal<string | null>(null);

  constructor() {
    effect(() => { this.search(); this.page.set(1); });
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.designations.set(await this.designationService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startAdd(): void {
    this.addName = '';
    this.addingDesignation.set(true);
  }

  cancelAdd(): void {
    this.addingDesignation.set(false);
  }

  async confirmAdd(): Promise<void> {
    if (!this.addName.trim()) return;
    this.addSaving.set(true);
    try {
      const id = await this.designationService.create({ name: this.addName.trim() });
      this.designations.update((list) => [...list, { id, name: this.addName.trim() }]);
      this.addingDesignation.set(false);
      this.toast.success('Designation added.');
    } catch {
      this.toast.error('Could not add this designation — the name may already be in use.');
    } finally {
      this.addSaving.set(false);
    }
  }

  openEditModal(designation: Designation): void {
    this.editingDesignation.set(designation);
    this.editingName.set(designation.name);
  }

  closeEditModal(): void {
    this.editingDesignation.set(null);
    this.editingName.set('');
  }

  async confirmEdit(): Promise<void> {
    const designation = this.editingDesignation();
    if (!designation || !this.editingName().trim()) return;

    this.saving.set(true);
    try {
      await this.designationService.update(designation.id, this.editingName().trim());
      this.designations.update((list) => list.map((d) => d.id === designation.id ? { ...d, name: this.editingName().trim() } : d));
      this.closeEditModal();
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
