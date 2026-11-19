import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { map } from 'rxjs/operators';
import { API_BASE_URL } from '../../core/api/api.config';

// ── Movement types ────────────────────────────────────────────────────────────
export type MovementType = 'In' | 'Out' | 'Receipt' | 'Issue' | 'Transfer' | 'Adjustment' | 'Return';

// ── Stock / warehouse types ───────────────────────────────────────────────────
export type StockStatus = 'InStock' | 'LowStock' | 'OutOfStock' | 'Discontinued';

export interface StockItem {
  id: string;
  sku: string;
  name: string;
  category: string;
  warehouse: string;
  unit: string;
  currentQty: number;
  reorderPoint: number;
  reorderQty: number;
  unitCost: number;
  totalValue: number;
  status: StockStatus;
  lastMovementDate: string;
}

export interface StockMovement {
  id: string;
  stockItemId: string;
  productId?: string;
  itemName: string;
  sku: string;
  movementType: MovementType;
  quantity: number;
  balanceAfter: number;
  reference: string;
  warehouse: string;
  notes?: string;
  note?: string;
  date: string;
  occurredAt: string;
  createdBy: string;
}

export interface WarehouseSummary {
  warehouse: string;
  totalItems: number;
  totalValue: number;
  lowStockItems: number;
  outOfStockItems: number;
}

export interface AddMovementRequest {
  stockItemId: string;
  movementType: MovementType;
  quantity: number;
  reference: string;
  warehouse: string;
  notes?: string;
}

// ── Product types (pre-existing components use Product, not StockItem) ────────
export interface Product {
  id: string;
  sku: string;
  name: string;
  description?: string | null;
  category: string;
  categoryId?: string;
  unit: string;
  currentStock: number;
  reorderLevel: number;
  reorderQty?: number;
  unitCost: number;
  unitPrice: number;
  sellingPrice?: number;
  totalValue?: number;
  isActive: boolean;
  status?: StockStatus;
  warehouse?: string;
  lastMovementDate?: string;
  primaryImageUrl?: string;
  imageUrl?: string;
  taxRatePercent?: number;
  costingMethod?: string;
  isKit?: boolean;
}

// ── Bin location types ────────────────────────────────────────────────────────
export interface BinLocation {
  id: string;
  warehouseId: string;
  code: string;
  name: string;
  description?: string | null;
  isActive: boolean;
  createdAt: string;
}
export interface CreateBinLocationRequest { warehouseId: string; code: string; name: string; description?: string | null; }
export interface UpdateBinLocationRequest { code: string; name: string; description?: string | null; }

// ── Product kitting types ─────────────────────────────────────────────────────
export interface ProductKitLine {
  id: string;
  componentProductId: string;
  componentProductName: string;
  componentSku: string;
  qty: number;
}
export interface ProductKit {
  kitProductId: string;
  kitProductName: string;
  lines: ProductKitLine[];
}
export interface KitLineItem { componentProductId: string; qty: number; }
export interface SetKitLinesRequest { lines: KitLineItem[]; }

// ── Stock aging types ─────────────────────────────────────────────────────────
export interface StockAgingLine {
  productId: string;
  productName: string;
  sku: string;
  category?: string | null;
  currentStock: number;
  unitPrice: number;
  totalValue: number;
  lastMovementDate?: string | null;
  daysSinceMovement: number;
  agingBucket: string;
}

export interface ProductImage {
  id: string;
  productId: string;
  url: string;
  isPrimary: boolean;
  fileName: string;
}

export interface CreateProductRequest {
  sku: string;
  name: string;
  description?: string | null;
  categoryId?: string;
  category?: string | null;
  unit: string;
  reorderLevel?: number;
  reorderQty?: number;
  unitCost?: number;
  unitPrice?: number;
  sellingPrice?: number;
  taxRatePercent?: number;
  isActive?: boolean;
}

export interface AdjustStockRequest {
  qty?: number;
  quantity?: number;
  notes?: string | null;
  note?: string | null;
  movementType?: MovementType;
}

// ── Category types ────────────────────────────────────────────────────────────
export interface Category {
  id: string;
  name: string;
  description?: string | null;
  isActive: boolean;
  productCount: number;
  color?: string;
  sortOrder?: number;
}

export interface CreateCategoryRequest { name: string; description?: string; }
export interface UpdateCategoryRequest { name?: string; description?: string; isActive?: boolean; }

// ── Supplier pricing types ────────────────────────────────────────────────────
export interface SupplierProduct {
  id: string;
  productId: string;
  productName: string;
  supplierId: string;
  supplierName: string;
  sku?: string;
  supplierSku?: string;
  unitPrice: number;
  leadTimeDays?: number;
  minOrderQty?: number;
  isPreferred: boolean;
}

export interface CreateSupplierProductRequest {
  productId: string;
  supplierId: string;
  supplierName?: string;
  productName?: string;
  sku?: string;
  supplierSku?: string | null;
  unitPrice: number;
  leadTimeDays?: number;
  minOrderQty?: number;
  isPreferred?: boolean;
}

// ── Transfer types ────────────────────────────────────────────────────────────
export interface StockTransferLine {
  productId: string;
  productName: string;
  qty: number;
}

export interface StockTransfer {
  id: string;
  productId: string;
  productName: string;
  fromWarehouse?: string;
  toWarehouse?: string;
  fromLocation: string;
  toLocation: string;
  quantity?: number;
  qty: number;
  status: 'Pending' | 'InTransit' | 'Completed' | 'Cancelled';
  requestedDate?: string;
  transferDate: string;
  completedDate?: string;
  notes?: string | null;
  createdBy: string;
  lines?: StockTransferLine[] | null;
}

// ── Adjustment batch types ─────────────────────────────────────────────────
export interface AdjustmentBatchLine {
  productId: string;
  productName: string;
  movementType: string;
  quantity: number;
  note?: string | null;
}

export interface StockAdjustmentBatch {
  id: string;
  batchRef: string;
  status: 'PendingApproval' | 'Approved' | 'Rejected';
  designatedApprovers: string[];
  submittedBy: string;
  approvedBy?: string | null;
  rejectionReason?: string | null;
  submittedAt: string;
  reviewedAt?: string | null;
  lines: AdjustmentBatchLine[];
}

// ── Product variant types ─────────────────────────────────────────────────────
export interface ProductVariant {
  id: string;
  groupId: string;
  productId: string;
  sku: string;
  attributeValues: Record<string, string>;
  unitPrice?: number | null;
  currentStock: number;
  isActive: boolean;
  createdAt: string;
}

export interface ProductVariantGroup {
  id: string;
  productId: string;
  productName: string;
  attributeNames: string[];
  createdAt: string;
  variants: ProductVariant[];
}

export interface CreateVariantGroupRequest { productId: string; attributeNames: string[]; }
export interface CreateProductVariantRequest { sku: string; attributeValues: Record<string, string>; unitPrice?: number | null; }
export interface UpdateProductVariantRequest { sku: string; unitPrice?: number | null; isActive: boolean; attributeValues?: Record<string, string>; }

// ── Warehouse master types ────────────────────────────────────────────────────
export interface WarehouseMaster {
  id: string;
  code: string;
  name: string;
  description?: string | null;
  isActive: boolean;
  createdAt: string;
}
export interface CreateWarehouseRequest { code: string; name: string; description?: string | null; }
export interface UpdateWarehouseRequest { code: string; name: string; description?: string | null; isActive: boolean; }

// ── Stock valuation types ─────────────────────────────────────────────────────
export interface StockValuationLine {
  productId: string;
  productName: string;
  sku: string;
  currentStock: number;
  averageCost: number;
  totalValue: number;
}

// ── Stock lot (serial/lot tracking) types ─────────────────────────────────────
export interface StockLot {
  id: string;
  productId: string;
  productName: string;
  lotNumber: string;
  serialNumber?: string | null;
  qty: number;
  remainingQty: number;
  expiryDate?: string | null;
  createdAt: string;
}
export interface CreateStockLotRequest {
  productId: string;
  lotNumber: string;
  serialNumber?: string | null;
  qty: number;
  expiryDate?: string | null;
}

// ── Bulk import types ─────────────────────────────────────────────────────────
export interface BulkImportProductRequest {
  sku: string;
  name: string;
  category?: string | null;
  unit?: string;
  unitCost?: number;
  unitPrice?: number;
  currentStock?: number;
  initialStock?: number;
  reorderLevel?: number;
}

export interface BulkImportResult {
  imported: number;
  created: number;
  skipped: number;
  errors: { row: number; message: string }[];
}

@Injectable({ providedIn: 'root' })
export class InventoryService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/inventory`;

  // ── StockItem methods — backed by /products endpoints ──────────────────────

  async getItems(): Promise<StockItem[]> {
    const products = await this.getAll();
    return products.map(p => this.productToStockItem(p));
  }

  async getItem(id: string): Promise<StockItem> {
    const p = await this.getById(id);
    return this.productToStockItem(p);
  }

  private mapMovement(m: any): StockMovement {
    return { ...m, itemName: m.itemName ?? m.productName ?? '', date: m.date ?? m.occurredAt ?? '' };
  }

  getMovements(itemId?: string): Promise<StockMovement[]> {
    const url = itemId
      ? `${this.base}/products/${itemId}/movements`
      : `${this.base}/movements`;
    return firstValueFrom(this.http.get<any[]>(url).pipe(map(rows => rows.map(r => this.mapMovement(r)))));
  }

  addMovement(dto: AddMovementRequest): Promise<StockMovement> {
    return firstValueFrom(this.http.post<any>(`${this.base}/movements`, {
      productId: dto.stockItemId,
      movementType: dto.movementType,
      quantity: dto.quantity,
      reference: dto.reference,
      warehouse: dto.warehouse,
      note: dto.notes,
    }).pipe(map(r => this.mapMovement(r))));
  }

  getWarehouses(): Promise<WarehouseSummary[]> {
    return firstValueFrom(this.http.get<WarehouseSummary[]>(`${this.base}/warehouses`));
  }

  async adjustStock(itemId: string, qtyOrPayload: number | AdjustStockRequest, notes?: string): Promise<StockItem> {
    const rawQty = typeof qtyOrPayload === 'object' ? (qtyOrPayload.qty ?? qtyOrPayload.quantity ?? 0) : qtyOrPayload;
    const note = typeof qtyOrPayload === 'object' ? (qtyOrPayload.note ?? qtyOrPayload.notes ?? null) : (notes ?? null);
    const movementType = typeof qtyOrPayload === 'object' && qtyOrPayload.movementType
      ? qtyOrPayload.movementType
      : rawQty >= 0 ? 'In' : 'Out';
    await firstValueFrom(this.http.post<void>(`${this.base}/products/${itemId}/stock`, {
      movementType,
      quantity: Math.abs(rawQty),
      note,
    }));
    return this.getItem(itemId);
  }

  private productToStockItem(p: Product): StockItem {
    const loc = (p as any).location as string | undefined;
    const status: StockStatus = !p.isActive ? 'Discontinued'
      : p.currentStock === 0 ? 'OutOfStock'
      : p.currentStock <= p.reorderLevel ? 'LowStock'
      : 'InStock';
    return {
      id: p.id,
      sku: p.sku,
      name: p.name,
      category: p.category ?? '',
      warehouse: p.warehouse ?? loc ?? '',
      unit: p.unit,
      currentQty: p.currentStock,
      reorderPoint: p.reorderLevel,
      reorderQty: p.reorderQty ?? 0,
      unitCost: p.unitCost ?? p.unitPrice ?? 0,
      totalValue: p.currentStock * (p.unitCost ?? p.unitPrice ?? 0),
      status,
      lastMovementDate: p.lastMovementDate ?? new Date().toISOString(),
    };
  }

  // ── Product methods (existing inventory.component + cross-module consumers) ──

  getAll(): Promise<Product[]> {
    return firstValueFrom(this.http.get<Product[]>(`${this.base}/products`));
  }

  getById(id: string): Promise<Product> {
    return firstValueFrom(this.http.get<Product>(`${this.base}/products/${id}`));
  }

  create(dto: CreateProductRequest): Promise<Product> {
    return firstValueFrom(this.http.post<Product>(`${this.base}/products`, dto));
  }

  update(id: string, dto: Partial<CreateProductRequest>): Promise<Product> {
    return firstValueFrom(this.http.put<Product>(`${this.base}/products/${id}`, dto));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/products/${id}`));
  }

  // ── Categories ────────────────────────────────────────────────────────────

  getCategories(): Promise<Category[]> {
    return firstValueFrom(this.http.get<Category[]>(`${this.base}/categories`));
  }

  createCategory(dto: CreateCategoryRequest): Promise<Category> {
    return firstValueFrom(this.http.post<Category>(`${this.base}/categories`, dto));
  }

  updateCategory(id: string, dto: UpdateCategoryRequest): Promise<Category> {
    return firstValueFrom(this.http.put<Category>(`${this.base}/categories/${id}`, dto));
  }

  deleteCategory(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/categories/${id}`));
  }

  toggleCategory(id: string): Promise<Category> {
    return firstValueFrom(this.http.post<Category>(`${this.base}/categories/${id}/toggle`, {}));
  }

  // ── Batch adjust ──────────────────────────────────────────────────────────

  batchAdjustStock(items: { id?: string; productId?: string; qty?: number; quantity?: number; notes?: string | null; note?: string | null; movementType?: string }[]): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/products/batch-adjust`, { items }));
  }

  // ── Adjustment batch approvals ────────────────────────────────────────────

  submitAdjustmentBatch(lines: AdjustmentBatchLine[], notifyApprovers?: string[]): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/adjustment-batches`, { lines, notifyApprovers: notifyApprovers ?? [] }));
  }

  getAdjustmentBatches(): Promise<StockAdjustmentBatch[]> {
    return firstValueFrom(this.http.get<StockAdjustmentBatch[]>(`${this.base}/adjustment-batches`));
  }

  approveAdjustmentBatch(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/adjustment-batches/${id}/approve`, {}));
  }

  rejectAdjustmentBatch(id: string, reason: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/adjustment-batches/${id}/reject`, { reason }));
  }

  reassignApprovers(id: string, approvers: string[]): Promise<{ approvers: string[] }> {
    return firstValueFrom(this.http.put<{ approvers: string[] }>(`${this.base}/adjustment-batches/${id}/approvers`, { approvers }));
  }

  // ── Transfers ─────────────────────────────────────────────────────────────

  getTransfers(): Promise<StockTransfer[]> {
    return firstValueFrom(this.http.get<StockTransfer[]>(`${this.base}/transfers`));
  }

  createTransfer(dto: { fromLocation: string; toLocation: string; transferDate: string; notes?: string | null; lines: StockTransferLine[] }): Promise<StockTransfer> {
    const payload = { fromLocation: dto.fromLocation, toLocation: dto.toLocation, notes: dto.notes, lines: dto.lines, productId: '00000000-0000-0000-0000-000000000000', productName: '', qty: 0 };
    return firstValueFrom(this.http.post<StockTransfer>(`${this.base}/transfers`, payload));
  }

  completeTransfer(id: string): Promise<StockTransfer> {
    return firstValueFrom(this.http.post<StockTransfer>(`${this.base}/transfers/${id}/complete`, {}));
  }

  cancelTransfer(id: string): Promise<StockTransfer> {
    return firstValueFrom(this.http.post<StockTransfer>(`${this.base}/transfers/${id}/cancel`, {}));
  }

  // ── Supplier pricing ──────────────────────────────────────────────────────

  getSupplierProducts(): Promise<SupplierProduct[]> {
    return firstValueFrom(this.http.get<SupplierProduct[]>(`${this.base}/supplier-products`));
  }

  createSupplierProduct(dto: CreateSupplierProductRequest): Promise<SupplierProduct> {
    return firstValueFrom(this.http.post<SupplierProduct>(`${this.base}/supplier-products`, dto));
  }

  updateSupplierProduct(id: string, dto: Partial<CreateSupplierProductRequest>): Promise<SupplierProduct> {
    return firstValueFrom(this.http.put<SupplierProduct>(`${this.base}/supplier-products/${id}`, dto));
  }

  deleteSupplierProduct(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/supplier-products/${id}`));
  }

  setPreferredSupplier(id: string): Promise<SupplierProduct> {
    return firstValueFrom(this.http.post<SupplierProduct>(`${this.base}/supplier-products/${id}/set-preferred`, {}));
  }

  // ── Bulk import ───────────────────────────────────────────────────────────

  bulkImport(items: BulkImportProductRequest[]): Promise<BulkImportResult> {
    return firstValueFrom(this.http.post<BulkImportResult>(`${this.base}/products/bulk-import`, { items }));
  }

  // ── Product images ────────────────────────────────────────────────────────

  getProductImages(productId: string): Promise<ProductImage[]> {
    return firstValueFrom(this.http.get<ProductImage[]>(`${this.base}/products/${productId}/images`));
  }

  addProductImage(productId: string, file: File): Promise<ProductImage> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<ProductImage>(`${this.base}/products/${productId}/images`, form));
  }

  deleteProductImage(productId: string, imageId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/products/${productId}/images/${imageId}`));
  }

  setPrimaryProductImage(productId: string, imageId: string): Promise<ProductImage> {
    return firstValueFrom(this.http.post<ProductImage>(`${this.base}/products/${productId}/images/${imageId}/set-primary`, {}));
  }

  // ── Product variants ──────────────────────────────────────────────────────

  getVariantGroups(): Promise<ProductVariantGroup[]> {
    return firstValueFrom(this.http.get<ProductVariantGroup[]>(`${this.base}/variant-groups`));
  }

  getVariantGroupByProduct(productId: string): Promise<ProductVariantGroup | null> {
    return firstValueFrom(this.http.get<ProductVariantGroup>(`${this.base}/products/${productId}/variant-group`)).catch(() => null);
  }

  createVariantGroup(dto: CreateVariantGroupRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/variant-groups`, dto));
  }

  updateVariantGroupAttributes(groupId: string, attributeNames: string[]): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/variant-groups/${groupId}/attributes`, { attributeNames }));
  }

  deleteVariantGroup(groupId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/variant-groups/${groupId}`));
  }

  addVariant(groupId: string, dto: CreateProductVariantRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/variant-groups/${groupId}/variants`, dto));
  }

  updateVariant(variantId: string, dto: UpdateProductVariantRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/variants/${variantId}`, dto));
  }

  deleteVariant(variantId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/variants/${variantId}`));
  }

  adjustVariantStock(variantId: string, movementType: string, qty: number): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/variants/${variantId}/adjust-stock`, { movementType, quantity: qty }));
  }

  // ── Warehouse master ──────────────────────────────────────────────────────

  getWarehouseMasters(): Promise<WarehouseMaster[]> {
    return firstValueFrom(this.http.get<WarehouseMaster[]>(`${this.base}/warehouses`));
  }

  createWarehouseMaster(dto: CreateWarehouseRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/warehouses`, dto));
  }

  updateWarehouseMaster(id: string, dto: UpdateWarehouseRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/warehouses/${id}`, dto));
  }

  deleteWarehouseMaster(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/warehouses/${id}`));
  }

  // ── Stock valuation ───────────────────────────────────────────────────────

  getStockValuation(): Promise<StockValuationLine[]> {
    return firstValueFrom(this.http.get<StockValuationLine[]>(`${this.base}/valuation`));
  }

  // ── Stock lots ────────────────────────────────────────────────────────────

  getStockLots(productId: string): Promise<StockLot[]> {
    return firstValueFrom(this.http.get<StockLot[]>(`${this.base}/products/${productId}/lots`));
  }

  createStockLot(dto: CreateStockLotRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/lots`, dto));
  }

  consumeStockLot(id: string, qty: number): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/lots/${id}/consume`, { qty }));
  }

  // ── Bin locations ──────────────────────────────────────────────────────────

  getBinLocations(warehouseId: string): Promise<BinLocation[]> {
    return firstValueFrom(this.http.get<BinLocation[]>(`${this.base}/warehouses/${warehouseId}/bin-locations`));
  }

  createBinLocation(dto: CreateBinLocationRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/bin-locations`, dto));
  }

  updateBinLocation(id: string, dto: UpdateBinLocationRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/bin-locations/${id}`, dto));
  }

  deleteBinLocation(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.base}/bin-locations/${id}`));
  }

  // ── Product kitting ───────────────────────────────────────────────────────

  getKitLines(productId: string): Promise<ProductKit | null> {
    return firstValueFrom(this.http.get<ProductKit>(`${this.base}/products/${productId}/kit-lines`)).catch(() => null);
  }

  setKitLines(productId: string, dto: SetKitLinesRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.base}/products/${productId}/kit-lines`, dto));
  }

  // ── Stock aging report ────────────────────────────────────────────────────

  getStockAgingReport(): Promise<StockAgingLine[]> {
    return firstValueFrom(this.http.get<StockAgingLine[]>(`${this.base}/reports/stock-aging`));
  }
}
