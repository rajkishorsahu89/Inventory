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

interface AttributeRow { name: string; values: string; }

interface VariantRow {
  variantId?: string;        // set once saved
  sku: string;
  attributeValues: Record<string, string>;
  unitPrice: number | null;
  currentStock: number;
  isActive: boolean;
  dirty: boolean;
  saving: boolean;
}

@Component({
  selector: 'app-inventory-variants',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, BadgeComponent, InputComponent, SelectComponent, ModalComponent],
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

  // SKU matrix rows
  matrixRows = signal<VariantRow[]>([]);

  readonly productOptions = computed<SelectOption[]>(() =>
    this.products().map(p => ({ value: p.id, label: `${p.name} (${p.sku})` }))
  );

  readonly attrNames = computed(() => this.group()?.attributeNames ?? []);

  ngOnInit() { this.loadProducts(); }

  async loadProducts() {
    this.products.set(await this.inventoryService.getAll());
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
      this.attributes.set(g.attributeNames.map(n => ({ name: n, values: '' })));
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

  // ── Matrix row management ─────────────────────────────────────────────────

  addRow() {
    const names = this.attrNames();
    const attrs: Record<string, string> = {};
    names.forEach(n => attrs[n] = '');
    this.matrixRows.update(rows => [...rows, {
      variantId: undefined, sku: '', attributeValues: attrs,
      unitPrice: null, currentStock: 0, isActive: true, dirty: true, saving: false,
    }]);
  }

  markDirty(row: VariantRow) { row.dirty = true; }

  async saveRow(row: VariantRow) {
    if (!row.sku.trim()) return;
    row.saving = true;
    this.error.set(null);
    try {
      const g = this.group()!;
      if (!row.variantId) {
        const req: CreateProductVariantRequest = {
          sku: row.sku, attributeValues: row.attributeValues, unitPrice: row.unitPrice,
        };
        const { id } = await this.inventoryService.addVariant(g.id, req);
        row.variantId = id;
      } else {
        await this.inventoryService.updateVariant(row.variantId, {
          sku: row.sku, unitPrice: row.unitPrice, isActive: row.isActive,
        });
      }
      row.dirty = false;
    } catch (e: any) {
      this.error.set(e?.error?.message ?? 'Failed to save variant.');
    } finally { row.saving = false; }
  }

  async deleteRow(row: VariantRow, index: number) {
    if (row.variantId) {
      row.saving = true;
      try { await this.inventoryService.deleteVariant(row.variantId); }
      finally { row.saving = false; }
    }
    this.matrixRows.update(rows => rows.filter((_, i) => i !== index));
  }

  async adjustStock(row: VariantRow, direction: 'In' | 'Out', qty: number) {
    if (!row.variantId || qty <= 0) return;
    await this.inventoryService.adjustVariantStock(row.variantId, direction, qty);
    row.currentStock = direction === 'In' ? row.currentStock + qty : Math.max(0, row.currentStock - qty);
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
