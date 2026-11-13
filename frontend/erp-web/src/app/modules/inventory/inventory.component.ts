import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import QRCode from 'qrcode';
import JsBarcode from 'jsbarcode';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { ModalComponent } from '../../shared/components/modal.component';
import { AdjustStockRequest, Category, CreateProductRequest, InventoryService, Product, ProductImage, ProductVariantGroup, StockMovement } from './inventory.service';

function generateBarcodeSvgUrl(value: string): Promise<string> {
  return new Promise((resolve, reject) => {
    const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    try {
      JsBarcode(svg, value, { format: 'CODE128', width: 1.6, height: 50, displayValue: true, fontSize: 11, margin: 4 });
      const xml = new XMLSerializer().serializeToString(svg);
      resolve('data:image/svg+xml;base64,' + btoa(unescape(encodeURIComponent(xml))));
    } catch { reject(new Error('Barcode generation failed')); }
  });
}

function escapeHtml(s: string): string {
  return s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

interface PrintItem {
  id: string;
  sku: string;
  displayName: string;
  barcode?: string;
  selected: boolean;
  isVariant: boolean;
  productId: string;
}

interface PrintGroup {
  productId: string;
  productName: string;
  items: PrintItem[];
}

const STOCK_STATUS_TONES: Record<string, BadgeTone> = {
  ok: 'success',
  low: 'warning',
  out: 'danger',
};

const MOVEMENT_TYPE_OPTIONS: SelectOption[] = [
  { value: 'In', label: 'Stock In (receive)' },
  { value: 'Out', label: 'Stock Out (issue)' },
  { value: 'Adjustment', label: 'Adjustment (correction)' },
];

const UNIT_OPTIONS: SelectOption[] = [
  { value: 'pcs', label: 'Pieces' },
  { value: 'kg', label: 'Kilograms' },
  { value: 'ltr', label: 'Litres' },
  { value: 'box', label: 'Box' },
  { value: 'set', label: 'Set' },
  { value: 'mtr', label: 'Metres' },
];

const TAX_RATE_OPTIONS: SelectOption[] = [
  { value: '0', label: 'No Tax (0%)' },
  { value: '5', label: 'GST 5%' },
  { value: '12', label: 'GST 12%' },
  { value: '18', label: 'GST 18%' },
  { value: '28', label: 'GST 28%' },
];

import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-inventory',
  standalone: true,
  imports: [
    DatePipe,
    DecimalPipe,
    FormsModule,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    ModalComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
    TableToolbarComponent, OrgCurrencyPipe, RouterLink],
  templateUrl: './inventory.component.html',
})
export class InventoryComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly movementTypeOptions = MOVEMENT_TYPE_OPTIONS;
  readonly unitOptions = UNIT_OPTIONS;
  readonly taxRateOptions = TAX_RATE_OPTIONS;

  products = signal<Product[]>([]);
  allCategories = signal<Category[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  confirmDelete = signal<Product | null>(null);
  readonly categoryFilter = signal('');
  get categoryFilterValue(): string { return this.categoryFilter(); }
  set categoryFilterValue(v: string) { this.categoryFilter.set(v); }

  totalCount = computed(() => this.products().length);
  lowStockCount = computed(() => this.products().filter((p) => p.currentStock > 0 && p.currentStock <= p.reorderLevel).length);
  lowStockProducts = computed(() => this.products().filter((p) => p.currentStock <= p.reorderLevel && p.reorderLevel > 0));
  outOfStockCount = computed(() => this.products().filter((p) => p.currentStock === 0).length);
  totalSkus = computed(() => new Set(this.products().map((p) => p.category ?? 'Uncategorized')).size);

  categories = computed(() => {
    const cats = [...new Set(this.products().map((p) => p.category).filter(Boolean))] as string[];
    return cats.sort();
  });

  categoryFilterOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'All categories' },
    ...this.categories().map((c) => ({ value: c, label: c })),
  ]);

  activeCategoryOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— No category —' },
    ...this.allCategories().filter(c => c.isActive).map(c => ({ value: c.name, label: c.name })),
  ]);

  filteredProducts = computed(() => {
    const term = this.search().trim().toLowerCase();
    const cat = this.categoryFilter();
    return this.products().filter((p) => {
      if (cat && p.category !== cat) return false;
      if (!term) return true;
      return `${p.name} ${p.sku} ${p.category ?? ''} ${p.description ?? ''}`.toLowerCase().includes(term);
    });
  });

  // Add product modal
  showAddModal = signal(false);
  addSaving = signal(false);
  addError = signal('');
  addForm = { name: '', sku: '', category: '', description: '', unitPrice: 0, reorderLevel: 0, unit: 'pcs', initialStock: 0, hsnCode: '', barcode: '', location: '', taxRate: '0' };
  addShowMore = signal(false);
  addImageFile = signal<File | null>(null);
  addImagePreview = signal<string | null>(null);

  clearAddImage(): void {
    this.addImageFile.set(null);
    this.addImagePreview.set(null);
  }

  // Edit product modal
  editingId = signal<string | null>(null);
  editSaving = signal(false);
  editError = signal('');
  editForm = { name: '', category: '', description: '', unitPrice: 0, reorderLevel: 0, unit: 'pcs', hsnCode: '', barcode: '', location: '', taxRate: '0' };
  editShowMore = signal(false);
  editImageFile = signal<File | null>(null);
  editImagePreview = signal<string | null>(null);
  editCurrentImageUrl = signal<string | null>(null);
  editRemoveImage = signal(false);

  clearEditImage(): void {
    if (this.editImageFile()) {
      this.editImageFile.set(null);
      this.editImagePreview.set(null);
    } else {
      this.editRemoveImage.set(true);
    }
  }

  onImageFileSelected(event: Event, context: 'add' | 'edit'): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    const reader = new FileReader();
    if (context === 'add') {
      this.addImageFile.set(file);
      reader.onload = e => this.addImagePreview.set(e.target?.result as string);
    } else {
      this.editImageFile.set(file);
      reader.onload = e => this.editImagePreview.set(e.target?.result as string);
    }
    reader.readAsDataURL(file);
  }

  // Gallery
  galleryProductId = signal<string | null>(null);
  galleryProduct = computed(() => this.products().find(p => p.id === this.galleryProductId()) ?? null);
  galleryImages = signal<ProductImage[]>([]);
  galleryLoading = signal(false);
  galleryUploading = signal(false);

  openGallery(product: Product): void {
    this.galleryProductId.set(product.id);
    this.galleryLoading.set(true);
    this.galleryImages.set([]);
    this.inventoryService.getProductImages(product.id).then(imgs => {
      this.galleryImages.set(imgs);
    }).finally(() => this.galleryLoading.set(false));
  }

  closeGallery(): void {
    this.galleryProductId.set(null);
  }

  async setPrimaryGalleryImage(img: ProductImage): Promise<void> {
    const id = this.galleryProductId();
    if (!id) return;
    await this.inventoryService.setPrimaryProductImage(id, img.id);
    const imgs = await this.inventoryService.getProductImages(id);
    this.galleryImages.set(imgs);
  }

  async removeGalleryImage(img: ProductImage): Promise<void> {
    const id = this.galleryProductId();
    if (!id) return;
    await this.inventoryService.deleteProductImage(id, img.id);
    this.galleryImages.update(list => list.filter(i => i.id !== img.id));
  }

  async onGalleryFileSelected(event: Event): Promise<void> {
    const id = this.galleryProductId();
    if (!id) return;
    const files = (event.target as HTMLInputElement).files;
    if (!files?.length) return;
    this.galleryUploading.set(true);
    try {
      for (const file of Array.from(files)) {
        await this.inventoryService.addProductImage(id, file);
      }
      this.galleryImages.set(await this.inventoryService.getProductImages(id));
    } finally {
      this.galleryUploading.set(false);
    }
  }

  // Stock adjustment panel
  adjustingProductId = signal<string | null>(null);
  adjustingProduct = computed(() => this.products().find((p) => p.id === this.adjustingProductId()) ?? null);
  adjustSaving = signal(false);
  adjustError = signal('');
  adjustForm: AdjustStockRequest = { movementType: 'In', quantity: 1, note: null };

  // Movements panel
  viewingMovementsId = signal<string | null>(null);
  viewingProduct = computed(() => this.products().find((p) => p.id === this.viewingMovementsId()) ?? null);
  movements = signal<StockMovement[]>([]);
  movementsLoading = signal(false);

  async ngOnInit(): Promise<void> {
    const [, cats] = await Promise.all([this.refresh(), this.inventoryService.getCategories()]);
    this.allCategories.set(cats);
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.products.set(await this.inventoryService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  stockStatus(product: Product): 'ok' | 'low' | 'out' {
    if (product.currentStock === 0) return 'out';
    if (product.currentStock <= product.reorderLevel) return 'low';
    return 'ok';
  }

  stockStatusLabel(product: Product): string {
    const s = this.stockStatus(product);
    if (s === 'out') return 'Out of stock';
    if (s === 'low') return 'Low stock';
    return 'In stock';
  }

  stockTone(product: Product): BadgeTone {
    return STOCK_STATUS_TONES[this.stockStatus(product)];
  }

  abcMap = computed(() => {
    const sorted = [...this.products()]
      .map(p => ({ id: p.id, val: p.currentStock * p.unitPrice }))
      .sort((a, b) => b.val - a.val);
    const total = sorted.reduce((s, p) => s + p.val, 0);
    const result = new Map<string, 'A' | 'B' | 'C'>();
    let cum = 0;
    for (const p of sorted) {
      cum += p.val;
      result.set(p.id, cum / total <= 0.70 ? 'A' : cum / total <= 0.90 ? 'B' : 'C');
    }
    return result;
  });

  abcClass(p: Product): 'A' | 'B' | 'C' {
    return this.abcMap().get(p.id) ?? 'C';
  }

  abcTone(cls: 'A' | 'B' | 'C'): BadgeTone {
    return cls === 'A' ? 'success' : cls === 'B' ? 'warning' : 'primary';
  }

  // Add
  openAddModal(): void {
    this.addForm = { name: '', sku: '', category: '', description: '', unitPrice: 0, reorderLevel: 0, unit: 'pcs', initialStock: 0, hsnCode: '', barcode: '', location: '', taxRate: '0' };
    this.addError.set('');
    this.addShowMore.set(false);
    this.clearAddImage();
    this.showAddModal.set(true);
  }

  closeAddModal(): void {
    this.showAddModal.set(false);
  }

  async submitAdd(): Promise<void> {
    this.addSaving.set(true);
    this.addError.set('');
    try {
      await this.inventoryService.create({
        name: this.addForm.name.trim(),
        sku: this.addForm.sku.trim(),
        category: this.addForm.category.trim() || null,
        description: this.addForm.description.trim() || null,
        unitPrice: this.addForm.unitPrice,
        reorderLevel: this.addForm.reorderLevel,
        unit: this.addForm.unit,
        taxRatePercent: parseFloat(this.addForm.taxRate) || 0,
      });
      this.showAddModal.set(false);
      await this.refresh();
      this.toast.success(`${this.addForm.name} added.`);
    } catch {
      this.addError.set('Could not add this product — SKU may already exist.');
    } finally {
      this.addSaving.set(false);
    }
  }

  // Edit
  openEditModal(product: Product): void {
    this.editingId.set(product.id);
    this.editForm = {
      name: product.name,
      category: product.category ?? '',
      description: product.description ?? '',
      unitPrice: product.unitPrice,
      reorderLevel: product.reorderLevel,
      unit: product.unit,
      hsnCode: (product as any).hsnCode ?? '',
      barcode: (product as any).barcode ?? '',
      location: (product as any).location ?? '',
      taxRate: String(product.taxRatePercent ?? 0),
    };
    this.editCurrentImageUrl.set(product.imageUrl ?? null);
    this.editRemoveImage.set(false);
    this.editImageFile.set(null);
    this.editImagePreview.set(null);
    this.editShowMore.set(false);
    this.editError.set('');
  }

  closeEditModal(): void {
    this.editingId.set(null);
  }

  async submitEdit(): Promise<void> {
    const id = this.editingId();
    if (!id) return;
    this.editSaving.set(true);
    this.editError.set('');
    try {
      await this.inventoryService.update(id, {
        name: this.editForm.name.trim(),
        category: this.editForm.category.trim() || null,
        description: this.editForm.description.trim() || null,
        unitPrice: this.editForm.unitPrice,
        reorderLevel: this.editForm.reorderLevel,
        unit: this.editForm.unit,
        taxRatePercent: parseFloat(this.editForm.taxRate) || 0,
      });
      this.editingId.set(null);
      await this.refresh();
      this.toast.success('Product updated.');
    } catch {
      this.editError.set('Could not update this product.');
    } finally {
      this.editSaving.set(false);
    }
  }

  // Stock adjustment
  openAdjust(product: Product): void {
    this.viewingMovementsId.set(null);
    this.adjustingProductId.set(product.id);
    this.adjustForm = { movementType: 'In', quantity: 1, note: null };
    this.adjustError.set('');
  }

  closeAdjust(): void {
    this.adjustingProductId.set(null);
  }

  async submitAdjust(): Promise<void> {
    const id = this.adjustingProductId();
    if (!id) return;
    this.adjustSaving.set(true);
    this.adjustError.set('');
    try {
      await this.inventoryService.adjustStock(id, {
        movementType: this.adjustForm.movementType,
        quantity: this.adjustForm.quantity,
        note: this.adjustForm.note?.trim() || null,
      });
      this.adjustingProductId.set(null);
      await this.refresh();
      this.toast.success('Stock adjusted.');
    } catch {
      this.adjustError.set('Could not adjust stock.');
    } finally {
      this.adjustSaving.set(false);
    }
  }

  // Movements history
  async openMovements(product: Product): Promise<void> {
    this.adjustingProductId.set(null);
    this.viewingMovementsId.set(product.id);
    this.movementsLoading.set(true);
    this.movements.set([]);
    try {
      this.movements.set(await this.inventoryService.getMovements(product.id));
    } finally {
      this.movementsLoading.set(false);
    }
  }

  closeMovements(): void {
    this.viewingMovementsId.set(null);
  }

  movementLabel(type: string): string {
    return MOVEMENT_TYPE_OPTIONS.find((o) => o.value === type)?.label ?? type;
  }

  // Delete
  async deleteProduct(product: Product): Promise<void> {
    this.confirmDelete.set(null);
    this.actingId.set(product.id);
    try {
      await this.inventoryService.delete(product.id);
      await this.refresh();
      this.toast.info(`${product.name} deleted.`);
    } catch {
      this.toast.error('Could not delete this product — it may have stock movements.');
    } finally {
      this.actingId.set(null);
    }
  }

  // QR code label
  qrProduct = signal<Product | null>(null);
  qrDataUrl = signal<string | null>(null);
  qrLoading = signal(false);

  async openQrModal(product: Product): Promise<void> {
    this.qrProduct.set(product);
    this.qrDataUrl.set(null);
    this.qrLoading.set(true);
    const value = (product as any).barcode?.trim() || product.sku;
    try {
      const url = await QRCode.toDataURL(value, { width: 240, margin: 2, errorCorrectionLevel: 'M' });
      this.qrDataUrl.set(url);
    } finally {
      this.qrLoading.set(false);
    }
  }

  closeQrModal(): void { this.qrProduct.set(null); this.qrDataUrl.set(null); }

  printQrLabel(product: Product, dataUrl: string): void {
    const scanValue = (product as any).barcode?.trim() || product.sku;
    const html = `<!DOCTYPE html><html><head><meta charset="utf-8"/><title>Label – ${product.name}</title>
<style>
  body{font-family:Arial,sans-serif;text-align:center;padding:24px;margin:0}
  img{display:block;margin:0 auto 8px;width:160px;height:160px}
  .name{font-size:14px;font-weight:700;margin:4px 0 2px}
  .sku{font-size:11px;color:#666;margin:0}
  @media print{body{padding:0}}
</style></head><body>
<img src="${dataUrl}" alt="QR"/>
<p class="name">${product.name}</p>
<p class="sku">SKU: ${product.sku}${(product as any).barcode ? ' · Barcode: ' + (product as any).barcode : ''}</p>
<p class="sku" style="font-size:10px;margin-top:4px;color:#999">Scan value: ${scanValue}</p>
<script>window.onload=function(){window.addEventListener(\"afterprint\",function(){window.close()});window.print()}<\/script>
</body></html>`;
    const w = window.open('', '_blank');
    if (w) { w.document.write(html); w.document.close(); }
  }

  // ── Bulk print labels ──────────────────────────────────────────────────────

  showBulkPrintModal = signal(false);
  bulkPrintMode = signal<'qr' | 'barcode'>('qr');
  bulkPrintLoading = signal(false);
  bulkPrintGenerating = signal(false);
  printGroups = signal<PrintGroup[]>([]);

  readonly selectedPrintCount = computed(() =>
    this.printGroups().reduce((n, g) => n + g.items.filter(i => i.selected).length, 0)
  );
  readonly allPrintSelected = computed(() => {
    const all = this.printGroups().flatMap(g => g.items);
    return all.length > 0 && all.every(i => i.selected);
  });

  async openBulkPrintModal(): Promise<void> {
    this.showBulkPrintModal.set(true);
    this.bulkPrintMode.set('qr');
    this.bulkPrintLoading.set(true);
    try {
      const groups: ProductVariantGroup[] = await this.inventoryService.getVariantGroups();
      const groupByProductId = new Map(groups.map(g => [g.productId, g]));
      const result: PrintGroup[] = this.products().map(p => {
        const vg = groupByProductId.get(p.id);
        const productItem: PrintItem = {
          id: p.id, sku: p.sku, displayName: p.name,
          barcode: (p as any).barcode, selected: true,
          isVariant: false, productId: p.id,
        };
        const variantItems: PrintItem[] = (vg?.variants ?? []).map(v => ({
          id: v.id, sku: v.sku,
          displayName: vg!.attributeNames.map(a => v.attributeValues[a]).filter(Boolean).join(' / ') || v.sku,
          selected: true, isVariant: true, productId: p.id,
        }));
        return { productId: p.id, productName: p.name, items: [productItem, ...variantItems] };
      });
      this.printGroups.set(result);
    } finally {
      this.bulkPrintLoading.set(false);
    }
  }

  closeBulkPrintModal(): void { this.showBulkPrintModal.set(false); this.printGroups.set([]); }

  togglePrintItem(item: PrintItem): void {
    this.printGroups.update(groups => groups.map(g => ({
      ...g,
      items: g.items.map(i => i.id === item.id ? { ...i, selected: !i.selected } : i),
    })));
  }

  toggleAllPrint(select: boolean): void {
    this.printGroups.update(groups => groups.map(g => ({
      ...g, items: g.items.map(i => ({ ...i, selected: select })),
    })));
  }

  toggleGroupPrint(productId: string): void {
    const group = this.printGroups().find(g => g.productId === productId);
    if (!group) return;
    const allSelected = group.items.every(i => i.selected);
    this.printGroups.update(groups => groups.map(g =>
      g.productId === productId
        ? { ...g, items: g.items.map(i => ({ ...i, selected: !allSelected })) }
        : g
    ));
  }

  async doBulkPrint(): Promise<void> {
    const selected = this.printGroups().flatMap(g => g.items).filter(i => i.selected);
    if (!selected.length) return;
    this.bulkPrintGenerating.set(true);
    const isBarcode = this.bulkPrintMode() === 'barcode';
    try {
      const labelData = await Promise.all(selected.map(async item => {
        const value = item.barcode?.trim() || item.sku;
        let imgSrc: string;
        if (isBarcode) {
          imgSrc = await generateBarcodeSvgUrl(value);
        } else {
          imgSrc = await QRCode.toDataURL(value, { width: 180, margin: 1, errorCorrectionLevel: 'M' });
        }
        return { item, imgSrc, value };
      }));

      const labelHtml = labelData.map(({ item, imgSrc }) => {
        const imgStyle = isBarcode
          ? 'width:160px;height:auto;max-height:60px'
          : 'width:110px;height:110px';
        return `<div class="label">
          <img src="${imgSrc}" style="${imgStyle}" alt="label"/>
          <div class="name">${escapeHtml(item.displayName)}</div>
          <div class="sku">${escapeHtml(item.sku)}</div>
        </div>`;
      }).join('');

      const html = `<!DOCTYPE html><html><head><meta charset="utf-8"/><title>Print Labels</title>
<style>
  *{box-sizing:border-box;margin:0;padding:0}
  body{font-family:Arial,sans-serif;background:#fff;padding:8mm}
  .grid{display:grid;grid-template-columns:repeat(3,1fr);gap:4mm}
  .label{border:0.5px solid #ccc;border-radius:3px;padding:4mm;display:flex;flex-direction:column;
         align-items:center;gap:2mm;page-break-inside:avoid}
  img{display:block}
  .name{font-size:9px;font-weight:700;text-align:center;line-height:1.2;max-width:140px;
        white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
  .sku{font-size:8px;color:#666;font-family:monospace;text-align:center}
  @media print{body{padding:4mm}@page{margin:5mm}}
</style></head><body>
<div class="grid">${labelHtml}</div>
<script>window.onload=function(){window.addEventListener(\"afterprint\",function(){window.close()});window.print()}<\/script>
</body></html>`;
      const w = window.open('', '_blank');
      if (w) { w.document.write(html); w.document.close(); }
    } finally {
      this.bulkPrintGenerating.set(false);
    }
  }

  // CSV export
  exportCsv(): void {
    const rows = this.filteredProducts();
    const header = ['Name', 'SKU', 'Category', 'Unit', 'Unit Price', 'Current Stock', 'Reorder Level', 'Status'];
    const lines = rows.map(p => [
      p.name, p.sku, p.category ?? '', p.unit,
      p.unitPrice, p.currentStock, p.reorderLevel,
      this.stockStatusLabel(p),
    ].map(v => `"${String(v).replace(/"/g, '""')}"`).join(','));
    const csv = [header.join(','), ...lines].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = 'inventory-products.csv'; a.click();
    URL.revokeObjectURL(url);
  }

  // Bulk selection
  selectedIds = signal<Set<string>>(new Set());
  confirmBulkDelete = signal(false);
  bulkDeleting = signal(false);

  allSelected = computed(() => {
    const filtered = this.filteredProducts();
    return filtered.length > 0 && filtered.every(p => this.selectedIds().has(p.id));
  });

  toggleSelect(id: string): void {
    const next = new Set(this.selectedIds());
    if (next.has(id)) next.delete(id); else next.add(id);
    this.selectedIds.set(next);
  }

  toggleAll(): void {
    const filtered = this.filteredProducts();
    const current = this.selectedIds();
    const next = new Set(current);
    if (filtered.every(p => current.has(p.id))) {
      filtered.forEach(p => next.delete(p.id));
    } else {
      filtered.forEach(p => next.add(p.id));
    }
    this.selectedIds.set(next);
  }

  clearSelection(): void { this.selectedIds.set(new Set()); }

  async bulkDelete(): Promise<void> {
    const ids = [...this.selectedIds()];
    this.confirmBulkDelete.set(false);
    this.bulkDeleting.set(true);
    let failed = 0;
    for (const id of ids) {
      try { await this.inventoryService.delete(id); } catch { failed++; }
    }
    this.selectedIds.set(new Set());
    await this.refresh();
    this.bulkDeleting.set(false);
    if (failed > 0) {
      this.toast.error(`${ids.length - failed} deleted; ${failed} could not be removed (may have stock movements).`);
    } else {
      this.toast.info(`${ids.length} product${ids.length === 1 ? '' : 's'} deleted.`);
    }
  }
}
