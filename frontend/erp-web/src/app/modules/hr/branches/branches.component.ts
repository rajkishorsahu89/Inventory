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
import { Branch, BranchService } from './branch.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-branches',
  standalone: true,
  imports: [
    FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './branches.component.html',
})
export class BranchesComponent implements OnInit {
  private readonly branchService = inject(BranchService);
  private readonly toast = inject(ToastService);

  branches = signal<Branch[]>([]);
  loading = signal(true);

  search = signal('');

  filteredBranches = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.branches();
    return this.branches().filter((b) => b.name.toLowerCase().includes(term));
  });

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedBranches = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredBranches().slice(start, start + this.pageSize);
  });

  addingBranch = signal(false);
  addName = '';
  addSaving = signal(false);

  editingBranch = signal<Branch | null>(null);
  editingName = signal('');
  saving = signal(false);
  deletingId = signal<string | null>(null);

  constructor() {
    effect(() => { this.search(); this.page.set(1); });
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.branches.set(await this.branchService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startAdd(): void {
    this.addName = '';
    this.addingBranch.set(true);
  }

  cancelAdd(): void {
    this.addingBranch.set(false);
  }

  async confirmAdd(): Promise<void> {
    if (!this.addName.trim()) return;
    this.addSaving.set(true);
    try {
      const id = await this.branchService.create({ name: this.addName.trim() });
      this.branches.update((list) => [...list, { id, name: this.addName.trim(), latitude: null, longitude: null }]);
      this.addingBranch.set(false);
      this.toast.success('Branch added.');
    } catch {
      this.toast.error('Could not add this branch — the name may already be in use.');
    } finally {
      this.addSaving.set(false);
    }
  }

  openEditModal(branch: Branch): void {
    this.editingBranch.set(branch);
    this.editingName.set(branch.name);
  }

  closeEditModal(): void {
    this.editingBranch.set(null);
    this.editingName.set('');
  }

  async confirmEdit(): Promise<void> {
    const branch = this.editingBranch();
    if (!branch || !this.editingName().trim()) return;

    this.saving.set(true);
    try {
      await this.branchService.update(branch.id, this.editingName().trim());
      this.branches.update((list) => list.map((b) => b.id === branch.id ? { ...b, name: this.editingName().trim() } : b));
      this.closeEditModal();
      this.toast.success('Branch updated.');
    } catch {
      this.toast.error('Could not update this branch — the name may already be in use.');
    } finally {
      this.saving.set(false);
    }
  }

  async remove(branch: Branch): Promise<void> {
    this.deletingId.set(branch.id);
    try {
      await this.branchService.delete(branch.id);
      this.branches.update((list) => list.filter((b) => b.id !== branch.id));
      this.toast.success('Branch deleted.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not delete this branch.');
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
