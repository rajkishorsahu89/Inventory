import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InventoryService, Category, CreateCategoryRequest, UpdateCategoryRequest } from './inventory.service';

const COLOR_PRESETS = [
  { label: 'Slate',   value: '#64748b' },
  { label: 'Red',     value: '#ef4444' },
  { label: 'Orange',  value: '#f97316' },
  { label: 'Amber',   value: '#f59e0b' },
  { label: 'Green',   value: '#22c55e' },
  { label: 'Teal',    value: '#14b8a6' },
  { label: 'Blue',    value: '#3b82f6' },
  { label: 'Violet',  value: '#8b5cf6' },
  { label: 'Pink',    value: '#ec4899' },
];

@Component({
  selector: 'app-inventory-categories',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent],
  templateUrl: './inventory-categories.component.html',
})
export class InventoryCategoriesComponent implements OnInit {
  private readonly service = inject(InventoryService);

  categories = signal<Category[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  editingId = signal<string | null>(null);

  form = { name: '', description: '', color: '#3b82f6', sortOrder: 0 };
  readonly colorPresets = COLOR_PRESETS;

  filteredCategories = computed(() => {
    const q = this.search().toLowerCase();
    return this.categories().filter(c => !q || c.name.toLowerCase().includes(q) || (c.description ?? '').toLowerCase().includes(q));
  });

  activeCount = computed(() => this.categories().filter(c => c.isActive).length);
  inactiveCount = computed(() => this.categories().filter(c => !c.isActive).length);
  totalProducts = computed(() => this.categories().reduce((s, c) => s + c.productCount, 0));

  get modalTitle() { return this.editingId() ? 'Edit category' : 'New category'; }

  async ngOnInit() { await this.load(); }

  private async load() {
    this.loading.set(true);
    try { this.categories.set(await this.service.getCategories()); } finally { this.loading.set(false); }
  }

  openAdd() {
    this.editingId.set(null);
    this.form = { name: '', description: '', color: '#3b82f6', sortOrder: this.categories().length };
    this.modalError.set('');
    this.showModal.set(true);
  }

  openEdit(cat: Category) {
    this.editingId.set(cat.id);
    this.form = { name: cat.name, description: cat.description ?? '', color: cat.color ?? '#3b82f6', sortOrder: cat.sortOrder };
    this.modalError.set('');
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); }

  selectColor(value: string) { this.form.color = value; }

  async submit() {
    if (!this.form.name.trim()) { this.modalError.set('Name is required.'); return; }
    this.saving.set(true);
    try {
      const payload = {
        name: this.form.name.trim(),
        description: this.form.description.trim() || null,
        color: this.form.color || null,
        sortOrder: this.form.sortOrder,
      };
      const id = this.editingId();
      if (id) {
        await this.service.updateCategory(id, payload as UpdateCategoryRequest);
      } else {
        await this.service.createCategory(payload as CreateCategoryRequest);
      }
      await this.load();
      this.closeModal();
    } catch { this.modalError.set('Failed to save category.'); } finally { this.saving.set(false); }
  }

  async toggle(id: string) {
    this.actingId.set(id);
    try { await this.service.toggleCategory(id); await this.load(); } catch { } finally { this.actingId.set(null); }
  }

  async remove(id: string) {
    this.actingId.set(id);
    try { await this.service.deleteCategory(id); await this.load(); } catch { } finally { this.actingId.set(null); }
  }

  statusTone(cat: Category): BadgeTone { return cat.isActive ? 'success' : 'neutral'; }
}
