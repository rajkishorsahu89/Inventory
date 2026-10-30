import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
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

  // ── StockItem methods (new dashboard / stock-items / movements components) ──

  getItems(): Promise<StockItem[]> {
    return firstValueFrom(this.http.get<StockItem[]>(`${this.base}/items`));
  }

  getItem(id: string): Promise<StockItem> {
    return firstValueFrom(this.http.get<StockItem>(`${this.base}/items/${id}`));
  }

  getMovements(itemId?: string): Promise<StockMovement[]> {
    const url = itemId ? `${this.base}/movements?itemId=${itemId}` : `${this.base}/movements`;
    return firstValueFrom(this.http.get<StockMovement[]>(url));
  }

  addMovement(dto: AddMovementRequest): Promise<StockMovement> {
    return firstValueFrom(this.http.post<StockMovement>(`${this.base}/movements`, dto));
  }

  getWarehouses(): Promise<WarehouseSummary[]> {
    return firstValueFrom(this.http.get<WarehouseSummary[]>(`${this.base}/warehouses`));
  }

  adjustStock(itemId: string, qtyOrPayload: number | AdjustStockRequest, notes?: string): Promise<StockItem> {
    const payload = typeof qtyOrPayload === 'object'
      ? qtyOrPayload
      : { qty: qtyOrPayload, notes };
    return firstValueFrom(this.http.post<StockItem>(`${this.base}/items/${itemId}/adjust`, payload));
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

  // ── Transfers ─────────────────────────────────────────────────────────────

  getTransfers(): Promise<StockTransfer[]> {
    return firstValueFrom(this.http.get<StockTransfer[]>(`${this.base}/transfers`));
  }

  createTransfer(dto: Omit<StockTransfer, 'id' | 'status' | 'createdBy' | 'completedDate'>): Promise<StockTransfer> {
    return firstValueFrom(this.http.post<StockTransfer>(`${this.base}/transfers`, dto));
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
}
