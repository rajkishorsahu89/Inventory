import { Component, OnInit, computed, signal, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { AssetCategory, AssetsService } from './assets.service';

@Component({
  selector: 'app-asset-categories',
  standalone: true,
  imports: [
    FormsModule,
    DatePipe,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    PageHeaderComponent,
    SkeletonComponent,
    StatCardComponent,
    TableToolbarComponent,
  ],
  templateUrl: './asset-categories.component.html',
})
export class AssetCategoriesComponent implements OnInit {
  private readonly assetsService = inject(AssetsService);
  private readonly toast = inject(ToastService);

  categories = signal<AssetCategory[]>([]);
  loading = signal(true);
  search = signal('');
  deletingId = signal<string | null>(null);
  deleteTarget = signal<AssetCategory | null>(null);

  filteredCategories = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.categories();
    return this.categories().filter((c) =>
      c.name.toLowerCase().includes(term) ||
      (c.description ?? '').toLowerCase().includes(term),
    );
  });

  // Add modal
  showAddModal = signal(false);
  addSaving = signal(false);
  addError = signal('');
  addForm = { name: '', description: '' };

  // Edit modal
  editingCategory = signal<AssetCategory | null>(null);
  editSaving = signal(false);
  editError = signal('');
  editForm = { name: '', description: '' };

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.categories.set(await this.assetsService.getCategories());
    } finally {
      this.loading.set(false);
    }
  }

  openAddModal(): void {
    this.addForm = { name: '', description: '' };
    this.addError.set('');
    this.showAddModal.set(true);
  }

  closeAddModal(): void {
    this.showAddModal.set(false);
  }

  async submitAdd(): Promise<void> {
    if (!this.addForm.name.trim()) return;
    this.addSaving.set(true);
    this.addError.set('');
    try {
      await this.assetsService.createCategory({
        name: this.addForm.name.trim(),
        description: this.addForm.description.trim() || null,
      });
      this.showAddModal.set(false);
      await this.refresh();
      this.toast.success(`Category "${this.addForm.name}" added.`);
    } catch {
      this.addError.set('Could not add category. Name may already exist.');
    } finally {
      this.addSaving.set(false);
    }
  }

  openEditModal(category: AssetCategory): void {
    this.editingCategory.set(category);
    this.editForm = { name: category.name, description: category.description ?? '' };
    this.editError.set('');
  }

  closeEditModal(): void {
    this.editingCategory.set(null);
  }

  async submitEdit(): Promise<void> {
    const category = this.editingCategory();
    if (!category) return;
    this.editSaving.set(true);
    this.editError.set('');
    try {
      await this.assetsService.updateCategory(category.id, {
        name: this.editForm.name.trim(),
        description: this.editForm.description.trim() || null,
      });
      this.editingCategory.set(null);
      await this.refresh();
      this.toast.success('Category updated.');
    } catch {
      this.editError.set('Could not update category. Name may already exist.');
    } finally {
      this.editSaving.set(false);
    }
  }

  confirmDelete(category: AssetCategory): void {
    this.deleteTarget.set(category);
  }

  cancelDelete(): void {
    this.deleteTarget.set(null);
  }

  async deleteCategory(): Promise<void> {
    const category = this.deleteTarget();
    if (!category) return;
    this.deletingId.set(category.id);
    try {
      await this.assetsService.deleteCategory(category.id);
      this.deleteTarget.set(null);
      await this.refresh();
      this.toast.info(`Category "${category.name}" deleted.`);
    } catch {
      this.toast.error('Could not delete category.');
    } finally {
      this.deletingId.set(null);
    }
  }
}
