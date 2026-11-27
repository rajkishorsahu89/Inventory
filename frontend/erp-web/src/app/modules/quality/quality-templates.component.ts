import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';
import { QualityService, InspectionTemplate, CreateTemplateRequest, CreateTemplateLineRequest } from './quality.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { PurchasingService, Supplier } from '../purchasing/purchasing.service';

@Component({
  selector: 'app-quality-templates',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './quality-templates.component.html',
})
export class QualityTemplatesComponent implements OnInit {
  private readonly service = inject(QualityService);
  private readonly toast = inject(ToastService);
  private readonly inventorySvc = inject(InventoryService);
  private readonly purchasingSvc = inject(PurchasingService);

  templates = signal<InspectionTemplate[]>([]);
  loading = signal(true);
  search = signal('');

  products = signal<Product[]>([]);
  suppliers = signal<Supplier[]>([]);

  showForm = signal(false);
  showDeleteModal = signal(false);
  deletingTemplate = signal<InspectionTemplate | null>(null);
  saving = signal(false);
  editingId = signal<string | null>(null);

  formName = signal('');
  formProductName = signal('');
  formSupplierName = signal('');
  formInstructions = signal('');
  formLines = signal<{ checkPoint: string; criteria: string; sortOrder: number }[]>([]);

  productSearch = signal('');
  supplierSearch = signal('');
  showProductDrop = signal(false);
  showSupplierDrop = signal(false);

  filteredProducts = computed(() => {
    const q = this.productSearch().toLowerCase().trim();
    if (!q) return this.products().slice(0, 10);
    return this.products().filter(p => p.name.toLowerCase().includes(q) || p.sku.toLowerCase().includes(q)).slice(0, 10);
  });

  filteredSuppliers = computed(() => {
    const q = this.supplierSearch().toLowerCase().trim();
    if (!q) return this.suppliers().slice(0, 10);
    return this.suppliers().filter(s => s.name.toLowerCase().includes(q)).slice(0, 10);
  });

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return q ? this.templates().filter(t => t.name.toLowerCase().includes(q)) : this.templates();
  });

  async ngOnInit() {
    const [, prods, supps] = await Promise.all([
      this.load(),
      this.inventorySvc.getAll(),
      this.purchasingSvc.getSuppliers(),
    ]);
    this.products.set(prods);
    this.suppliers.set(supps);
  }

  async load() {
    this.loading.set(true);
    try { this.templates.set(await this.service.getTemplates()); } finally { this.loading.set(false); }
  }

  openCreate() {
    this.editingId.set(null);
    this.formName.set(''); this.formProductName.set(''); this.formSupplierName.set(''); this.formInstructions.set('');
    this.productSearch.set(''); this.supplierSearch.set('');
    this.formLines.set([{ checkPoint: '', criteria: '', sortOrder: 1 }]);
    this.showForm.set(true);
  }

  openEdit(t: InspectionTemplate) {
    this.editingId.set(t.id);
    this.formName.set(t.name); this.formProductName.set(t.productName ?? ''); this.formSupplierName.set(t.supplierName ?? ''); this.formInstructions.set(t.instructions ?? '');
    this.productSearch.set(t.productName ?? ''); this.supplierSearch.set(t.supplierName ?? '');
    this.formLines.set(t.lines.map(l => ({ checkPoint: l.checkPoint, criteria: l.criteria ?? '', sortOrder: l.sortOrder })));
    this.showForm.set(true);
  }

  selectProduct(p: Product) {
    this.formProductName.set(p.name);
    this.productSearch.set(p.name);
    this.showProductDrop.set(false);
  }

  clearProduct() {
    this.formProductName.set('');
    this.productSearch.set('');
  }

  selectSupplier(s: Supplier) {
    this.formSupplierName.set(s.name);
    this.supplierSearch.set(s.name);
    this.showSupplierDrop.set(false);
  }

  clearSupplier() {
    this.formSupplierName.set('');
    this.supplierSearch.set('');
  }

  onProductSearchChange(val: string) {
    this.productSearch.set(val);
    this.formProductName.set(val);
    this.showProductDrop.set(true);
  }

  onSupplierSearchChange(val: string) {
    this.supplierSearch.set(val);
    this.formSupplierName.set(val);
    this.showSupplierDrop.set(true);
  }

  closeDropsDelayed() {
    setTimeout(() => {
      this.showProductDrop.set(false);
      this.showSupplierDrop.set(false);
    }, 150);
  }

  addLine() {
    const lines = this.formLines();
    this.formLines.set([...lines, { checkPoint: '', criteria: '', sortOrder: lines.length + 1 }]);
  }

  removeLine(i: number) {
    const lines = this.formLines().filter((_, idx) => idx !== i).map((l, idx) => ({ ...l, sortOrder: idx + 1 }));
    this.formLines.set(lines);
  }

  updateLine(i: number, field: 'checkPoint' | 'criteria', value: string) {
    const lines = [...this.formLines()];
    lines[i] = { ...lines[i], [field]: value };
    this.formLines.set(lines);
  }

  async save() {
    if (!this.formName().trim()) { this.toast.error('Template name is required'); return; }
    const lines: CreateTemplateLineRequest[] = this.formLines()
      .filter(l => l.checkPoint.trim())
      .map((l, i) => ({ checkPoint: l.checkPoint.trim(), criteria: l.criteria.trim() || null, sortOrder: i + 1 }));
    const request: CreateTemplateRequest = {
      name: this.formName().trim(),
      productId: null, productName: this.formProductName().trim() || null,
      supplierId: null, supplierName: this.formSupplierName().trim() || null,
      instructions: this.formInstructions().trim() || null,
      lines,
    };
    this.saving.set(true);
    try {
      const id = this.editingId();
      if (id) {
        await this.service.updateTemplate(id, request);
        this.toast.success('Template updated');
      } else {
        await this.service.createTemplate(request);
        this.toast.success('Template created');
      }
      this.showForm.set(false);
      await this.load();
    } catch { this.toast.error('Failed to save template'); }
    finally { this.saving.set(false); }
  }

  openDeleteTemplate(t: InspectionTemplate) {
    this.deletingTemplate.set(t);
    this.showDeleteModal.set(true);
  }

  async confirmDeleteTemplate() {
    const t = this.deletingTemplate();
    if (!t) return;
    this.saving.set(true);
    try {
      await this.service.deleteTemplate(t.id);
      this.toast.success('Template deleted');
      this.showDeleteModal.set(false);
      this.deletingTemplate.set(null);
      await this.load();
    } catch { this.toast.error('Failed to delete template'); }
    finally { this.saving.set(false); }
  }
}
