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
import { ToastService } from '../../core/toast/toast.service';
import { ProductionService, Bom, CreateBomLineRequest, UpdateBomRequest } from './production.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';

@Component({
  selector: 'app-production-bom',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './production-bom.component.html',
})
export class ProductionBomComponent implements OnInit {
  private readonly service = inject(ProductionService);
  private readonly inventory = inject(InventoryService);
  private readonly toast = inject(ToastService);

  private inventoryProducts: Product[] = [];

  boms = signal<Bom[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  editingId = signal<string | null>(null);
  confirmToggle = signal<Bom | null>(null);
  saving = signal(false);
  modalError = signal('');

  form = { productName: '', outputQty: 1, unit: 'pcs' };
  formLines: { componentName: string; qty: number; unit: string }[] = [];

  totalBoms = computed(() => this.boms().length);
  totalActive = computed(() => this.boms().filter(b => b.isActive).length);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.boms().filter(b =>
      !q || b.productName.toLowerCase().includes(q) || b.bomNumber.toLowerCase().includes(q)
    );
  });

  async ngOnInit() {
    [this.inventoryProducts] = await Promise.all([
      this.inventory.getAll().catch(() => [] as Product[]),
    ]);
    this.boms.set(await this.service.getBoms());
    this.loading.set(false);
  }

  // Find an existing inventory product by name (case-insensitive) or create one.
  private async findOrCreateProduct(name: string, unit: string): Promise<string> {
    const key = name.trim().toLowerCase();
    let product = this.inventoryProducts.find(p => p.name.toLowerCase() === key);
    if (!product) {
      const sku = name.trim().toUpperCase().replace(/\s+/g, '-').slice(0, 20);
      const { id } = await this.inventory.create({
        name: name.trim(), sku, category: 'Production', description: undefined,
        unitPrice: 0, reorderLevel: 0, unit,
      });
      const created = await this.inventory.getById(id);
      this.inventoryProducts.push(created);
      return id;
    }
    return product.id;
  }

  openCreate() {
    this.editingId.set(null);
    this.form = { productName: '', outputQty: 1, unit: 'pcs' };
    this.formLines = [{ componentName: '', qty: 1, unit: 'pcs' }];
    this.modalError.set('');
    this.showModal.set(true);
  }

  openEdit(bom: Bom) {
    this.editingId.set(bom.id);
    this.form = { productName: bom.productName, outputQty: bom.outputQty, unit: bom.unit };
    this.formLines = bom.lines.map(l => ({ componentName: l.componentName, qty: l.qty, unit: l.unit }));
    this.modalError.set('');
    this.showModal.set(true);
  }

  addLine() { this.formLines.push({ componentName: '', qty: 1, unit: 'pcs' }); }
  removeLine(i: number) { this.formLines.splice(i, 1); }

  async saveBom() {
    if (!this.form.productName.trim()) { this.modalError.set('Product name is required.'); return; }
    if (this.formLines.length === 0 || this.formLines.some(l => !l.componentName.trim())) {
      this.modalError.set('All components must have a name.'); return;
    }
    this.saving.set(true);
    this.modalError.set('');
    try {
      // Resolve or auto-create inventory products for the finished good and all components
      const productId = await this.findOrCreateProduct(this.form.productName, this.form.unit);
      const lines: CreateBomLineRequest[] = await Promise.all(
        this.formLines.map(async l => ({
          componentProductId: await this.findOrCreateProduct(l.componentName, l.unit),
          componentName: l.componentName,
          qty: l.qty,
          unit: l.unit,
          notes: null,
        }))
      );

      const editId = this.editingId();
      if (editId) {
        await this.service.updateBom(editId, { productId, productName: this.form.productName, outputQty: this.form.outputQty, unit: this.form.unit, lines });
      } else {
        await this.service.createBom({ productId, productName: this.form.productName, outputQty: this.form.outputQty, unit: this.form.unit, lines });
      }
      this.boms.set(await this.service.getBoms());
      this.showModal.set(false);
    } catch { this.modalError.set(this.editingId() ? 'Failed to update BOM.' : 'Failed to create BOM.'); }
    this.saving.set(false);
  }

  async confirmAndToggle() {
    const bom = this.confirmToggle();
    if (!bom) return;
    this.confirmToggle.set(null);
    this.actingId.set(bom.id);
    try { await this.service.toggleBom(bom.id); this.boms.set(await this.service.getBoms()); }
    catch { this.toast.error('Failed to update BOM.'); }
    this.actingId.set(null);
  }

  toggleExpand(id: string) {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }

  tone(isActive: boolean): BadgeTone {
    return isActive ? 'success' : 'neutral';
  }
}
