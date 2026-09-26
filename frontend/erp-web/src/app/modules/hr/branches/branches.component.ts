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
import { Branch, BranchService } from './branch.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-branches',
  standalone: true,
  imports: [
    FormsModule, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent,
  ],
  templateUrl: './branches.component.html',
})
export class BranchesComponent implements OnInit {
  private readonly branchService = inject(BranchService);
  private readonly toast = inject(ToastService);

  branches = signal<Branch[]>([]);
  loading = signal(true);

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedBranches = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.branches().slice(start, start + this.pageSize);
  });

  editingId = signal<string | null>(null);
  editingName = '';
  saving = signal(false);
  deletingId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.branches.set(await this.branchService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  startEdit(branch: Branch): void {
    this.editingId.set(branch.id);
    this.editingName = branch.name;
  }

  cancelEdit(): void {
    this.editingId.set(null);
  }

  async saveEdit(branch: Branch): Promise<void> {
    if (!this.editingName.trim()) return;

    this.saving.set(true);
    try {
      await this.branchService.update(branch.id, this.editingName.trim());
      this.branches.update((list) => list.map((b) => (b.id === branch.id ? { ...b, name: this.editingName.trim() } : b)));
      this.editingId.set(null);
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
