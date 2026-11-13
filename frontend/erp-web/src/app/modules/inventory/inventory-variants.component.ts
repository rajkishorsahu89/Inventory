import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  InventoryService, Product, ProductVariantGroup, ProductVariant,
  CreateProductVariantRequest
} from './inventory.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent } from '../../shared/components/icon.component';

interface AttributeRow { name: string; values: string; }

interface VariantRow {
  variantId?: string;
  sku: string;
  attributeValues: Record<string, string>;
  unitPrice: number | null;
  currentStock: number;
  isActive: boolean;
  dirty: boolean;
  saving: boolean;
}

interface VariantForm {
  variantId?: string;
  sku: string;
  attributeValues: Record<string, string>;
  unitPrice: number | null;
  isActive: boolean;
}

@Component({
  selector: 'app-inventory-variants',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, BadgeComponent, InputComponent, SelectComponent, ModalComponent, IconComponent],
  templateUrl: './inventory-variants.component.html',
})
export class InventoryVariantsComponent implements OnInit {
  constructor(private inventoryService: InventoryService) {}

  products = signal<Product[]>([]);
  selectedProductId = signal('');
  group = signal<ProductVariantGroup | null>(null);
  loading = signal(false);
  saving = signal(false);
  error = signal<string | null>(null);

  // attribute editor
  attributes = signal<AttributeRow[]>([]);
  showAttrModal = signal(false);

  // row add/edit modal
  showRowModal = signal(false);
  rowModalTitle = signal('Add Variant');
  rowForm = signal<VariantForm>({ sku: '', attributeValues: {}, unitPrice: null, isActive: true });
  rowModalError = signal<string | null>(null);
  rowSaving = signal(false);

  // SKU matrix rows
  matrixRows = signal<VariantRow[]>([]);

  // Delete confirmation
  deleteConfirmRow = signal<{ row: VariantRow; index: number } | null>(null);
  deleteConfirming = signal(false);

  // Bulk save
  saveAllLoading = signal(false);

  // Bulk delete
  selectedIndices = signal<Set<number>>(new Set());
  showBulkDeleteConfirm = signal(false);
  bulkDeleteLoading = signal(false);

  readonly selectedCount = computed(() => this.selectedIndices().size);
  readonly selectedIndexArray = computed(() => [...this.selectedIndices()].sort((a, b) => a - b));
  readonly allSelected = computed(() =>
    this.matrixRows().length > 0 && this.selectedIndices().size === this.matrixRows().length
  );
  readonly someSelected = computed(() =>
    this.selectedIndices().size > 0 && this.selectedIndices().size < this.matrixRows().length
  );

  readonly productOptions = computed<SelectOption[]>(() =>
    this.products().map(p => ({ value: p.id, label: `${p.name} (${p.sku})` }))
  );

  readonly attrNames = computed(() => this.group()?.attributeNames ?? []);

  ngOnInit() { this.loadProducts(); }

  async loadProducts() {
    const products = await this.inventoryService.getAll();
    this.products.set(products);
    if (products.length > 0) {
      await this.onProductChange(products[0].id);
    }
  }

  async onProductChange(productId: string) {
    this.selectedProductId.set(productId);
    this.group.set(null);
    this.matrixRows.set([]);
    this.error.set(null);
    if (!productId) return;
    this.loading.set(true);
    try {
      const g = await this.inventoryService.getVariantGroupByProduct(productId);
      this.group.set(g);
      if (g) this.buildMatrix(g);
    } finally { this.loading.set(false); }
  }

  buildMatrix(g: ProductVariantGroup) {
    this.matrixRows.set(g.variants.map(v => ({
      variantId: v.id,
      sku: v.sku,
      attributeValues: { ...v.attributeValues },
      unitPrice: v.unitPrice ?? null,
      currentStock: v.currentStock,
      isActive: v.isActive,
      dirty: false,
      saving: false,
    })));
  }

  // ── Attribute editor ──────────────────────────────────────────────────────

  openAttrModal() {
    const g = this.group();
    if (g) {
      const rows = this.matrixRows();
      this.attributes.set(g.attributeNames.map(n => {
        const unique = [...new Set(rows.map(r => r.attributeValues[n]).filter(Boolean))];
        return { name: n, values: unique.join(', ') };
      }));
    } else {
      this.attributes.set([{ name: '', values: '' }]);
    }
    this.showAttrModal.set(true);
  }

  addAttrRow() { this.attributes.update(a => [...a, { name: '', values: '' }]); }

  removeAttrRow(i: number) { this.attributes.update(a => a.filter((_, idx) => idx !== i)); }

  closeAttrModal() { this.showAttrModal.set(false); }

  async saveAttributes() {
    const attrs = this.attributes().filter(a => a.name.trim());
    if (!attrs.length) { this.error.set('Add at least one attribute.'); return; }
    this.saving.set(true);
    this.error.set(null);
    try {
      const g = this.group();
      if (!g) {
        const { id } = await this.inventoryService.createVariantGroup({
          productId: this.selectedProductId(),
          attributeNames: attrs.map(a => a.name.trim()),
        });
        const fresh = await this.inventoryService.getVariantGroupByProduct(this.selectedProductId());
        this.group.set(fresh);
        if (fresh) this.buildMatrix(fresh);
      } else {
        await this.inventoryService.updateVariantGroupAttributes(g.id, attrs.map(a => a.name.trim()));
        const fresh = await this.inventoryService.getVariantGroupByProduct(this.selectedProductId());
        this.group.set(fresh);
        if (fresh) this.buildMatrix(fresh);
      }
      this.showAttrModal.set(false);
    } catch (e: any) {
      this.error.set(e?.error?.message ?? 'Failed to save attributes.');
    } finally { this.saving.set(false); }
  }

  // ── Matrix row modal ──────────────────────────────────────────────────────

  openAddRow() {
    const attrs: Record<string, string> = {};
    this.attrNames().forEach(n => attrs[n] = '');
    this.rowForm.set({ sku: '', attributeValues: attrs, unitPrice: null, isActive: true });
    this.rowModalTitle.set('Add Variant');
    this.rowModalError.set(null);
    this.showRowModal.set(true);
  }

  openEditRow(row: VariantRow) {
    this.rowForm.set({
      variantId: row.variantId,
      sku: row.sku,
      attributeValues: { ...row.attributeValues },
      unitPrice: row.unitPrice,
      isActive: row.isActive,
    });
    this.rowModalTitle.set(row.variantId ? 'Edit Variant' : 'Add Variant');
    this.rowModalError.set(null);
    this.showRowModal.set(true);
  }

  closeRowModal() { this.showRowModal.set(false); }

  setRowAttr(attr: string, value: string) {
    this.rowForm.update(f => ({ ...f, attributeValues: { ...f.attributeValues, [attr]: value } }));
  }

  async saveRowModal() {
    const f = this.rowForm();
    if (!f.sku.trim()) { this.rowModalError.set('SKU is required.'); return; }
    this.rowSaving.set(true);
    this.rowModalError.set(null);
    try {
      const g = this.group()!;
      if (!f.variantId) {
        const { id } = await this.inventoryService.addVariant(g.id, {
          sku: f.sku, attributeValues: f.attributeValues, unitPrice: f.unitPrice,
        });
        this.matrixRows.update(rows => [...rows, {
          variantId: id, sku: f.sku, attributeValues: f.attributeValues,
          unitPrice: f.unitPrice, currentStock: 0, isActive: f.isActive, dirty: false, saving: false,
        }]);
      } else {
        await this.inventoryService.updateVariant(f.variantId, {
          sku: f.sku, unitPrice: f.unitPrice, isActive: f.isActive, attributeValues: f.attributeValues,
        });
        this.matrixRows.update(rows => rows.map(r =>
          r.variantId === f.variantId
            ? { ...r, sku: f.sku, unitPrice: f.unitPrice, isActive: f.isActive, attributeValues: { ...f.attributeValues }, dirty: false }
            : r
        ));
      }
      this.showRowModal.set(false);
    } catch (e: any) {
      this.rowModalError.set(e?.error?.message ?? 'Failed to save variant.');
    } finally { this.rowSaving.set(false); }
  }

  markDirty(row: VariantRow) { row.dirty = true; }

  toggleRowSelection(index: number) {
    this.selectedIndices.update(s => {
      const next = new Set(s);
      next.has(index) ? next.delete(index) : next.add(index);
      return next;
    });
  }

  toggleAllSelection() {
    if (this.allSelected()) {
      this.selectedIndices.set(new Set());
    } else {
      this.selectedIndices.set(new Set(this.matrixRows().map((_, i) => i)));
    }
  }

  clearSelection() {
    this.selectedIndices.set(new Set());
    this.showBulkDeleteConfirm.set(false);
  }

  async executeBulkDelete() {
    this.bulkDeleteLoading.set(true);
    try {
      const indices = [...this.selectedIndices()].sort((a, b) => b - a);
      await Promise.all(
        indices
          .map(i => this.matrixRows()[i])
          .filter(r => r?.variantId)
          .map(r => this.inventoryService.deleteVariant(r.variantId!))
      );
      this.matrixRows.update(rows => rows.filter((_, i) => !this.selectedIndices().has(i)));
      this.selectedIndices.set(new Set());
      this.showBulkDeleteConfirm.set(false);
    } finally {
      this.bulkDeleteLoading.set(false);
    }
  }

  async saveAllUnsaved() {
    const g = this.group();
    if (!g) return;
    this.saveAllLoading.set(true);
    this.error.set(null);
    try {
      const rows = this.matrixRows();
      await Promise.all(rows.map(async row => {
        if (!row.dirty) return;
        try {
          if (!row.variantId) {
            const { id } = await this.inventoryService.addVariant(g.id, {
              sku: row.sku, attributeValues: row.attributeValues, unitPrice: row.unitPrice,
            });
            row.variantId = id;
          } else {
            await this.inventoryService.updateVariant(row.variantId, {
              sku: row.sku, unitPrice: row.unitPrice, isActive: row.isActive, attributeValues: row.attributeValues,
            });
          }
          row.dirty = false;
        } catch { /* skip failed rows — leave dirty */ }
      }));
      this.matrixRows.update(r => [...r]);
    } finally {
      this.saveAllLoading.set(false);
    }
  }

  confirmDelete(row: VariantRow, index: number) {
    this.deleteConfirmRow.set({ row, index });
  }

  cancelDelete() {
    this.deleteConfirmRow.set(null);
  }

  async confirmDeleteNow() {
    const pending = this.deleteConfirmRow();
    if (!pending) return;
    const { row, index } = pending;
    this.deleteConfirming.set(true);
    try {
      if (row.variantId) await this.inventoryService.deleteVariant(row.variantId);
      this.matrixRows.update(rows => rows.filter((_, i) => i !== index));
      this.deleteConfirmRow.set(null);
    } finally {
      this.deleteConfirming.set(false);
    }
  }

  async adjustStock(row: VariantRow, direction: 'In' | 'Out', qty: number) {
    if (!row.variantId || qty <= 0) return;
    await this.inventoryService.adjustVariantStock(row.variantId, direction, qty);
    row.currentStock = direction === 'In' ? row.currentStock + qty : Math.max(0, row.currentStock - qty);
    this.matrixRows.update(r => [...r]);
  }

  // ── Generate combinations ─────────────────────────────────────────────────

  generateFromAttributes() {
    const attrs = this.attributes().filter(a => a.name.trim() && a.values.trim());
    if (!attrs.length) return;
    const names = attrs.map(a => a.name.trim());
    const valueSets = attrs.map(a => a.values.split(',').map(v => v.trim()).filter(Boolean));
    const combos = this.cartesian(valueSets);
    const product = this.products().find(p => p.id === this.selectedProductId());
    const baseSku = product?.sku ?? 'SKU';
    const existing = new Set(this.matrixRows().map(r => JSON.stringify(r.attributeValues)));

    const newRows: VariantRow[] = combos
      .map(combo => {
        const av: Record<string, string> = {};
        names.forEach((n, i) => av[n] = combo[i]);
        return av;
      })
      .filter(av => !existing.has(JSON.stringify(av)))
      .map(av => ({
        variantId: undefined,
        sku: `${baseSku}-${Object.values(av).join('-').toUpperCase()}`,
        attributeValues: av,
        unitPrice: null,
        currentStock: 0,
        isActive: true,
        dirty: true,
        saving: false,
      }));

    this.matrixRows.update(rows => [...rows, ...newRows]);
  }

  private cartesian(arrays: string[][]): string[][] {
    return arrays.reduce<string[][]>(
      (acc, arr) => acc.flatMap(combo => arr.map(v => [...combo, v])),
      [[]]
    );
  }

  get hasUnsaved() { return this.matrixRows().some(r => r.dirty); }
}
