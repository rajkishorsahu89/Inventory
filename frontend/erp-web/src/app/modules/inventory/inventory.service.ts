import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface Product {
  id: string;
  name: string;
  sku: string;
  category: string | null;
  description: string | null;
  unitPrice: number;
  reorderLevel: number;
  currentStock: number;
  unit: string;
  hsnCode: string | null;
  barcode: string | null;
  location: string | null;
  imageUrl: string | null;
  taxRatePercent: number;
  isActive: boolean;
  createdAt: string;
}

export interface StockMovement {
  id: string;
  productId: string;
  movementType: string;
  quantity: number;
  note: string | null;
  occurredAt: string;
}

export interface CreateProductRequest {
  name: string;
  sku: string;
  category: string | null;
  description: string | null;
  unitPrice: number;
  reorderLevel: number;
  unit: string;
  hsnCode?: string | null;
  barcode?: string | null;
  location?: string | null;
  initialStock?: number;
  taxRatePercent?: number;
}

export interface UpdateProductRequest {
  name: string;
  category: string | null;
  description: string | null;
  unitPrice: number;
  reorderLevel: number;
  unit: string;
  hsnCode?: string | null;
  barcode?: string | null;
  location?: string | null;
  taxRatePercent?: number;
}

export interface AdjustStockRequest {
  movementType: string;
  quantity: number;
  note: string | null;
}

export interface BatchAdjustItem {
  productId: string;
  movementType: string;
  quantity: number;
  note: string | null;
}

export interface BulkImportProductRequest {
  name: string;
  sku: string;
  category: string | null;
  unitPrice: number;
  reorderLevel: number;
  unit: string;
  initialStock: number;
}

export interface BulkImportResult {
  created: number;
  skipped: number;
  errors: string[];
}

export interface Category {
  id: string;
  name: string;
  description: string | null;
  color: string | null;
  sortOrder: number;
  isActive: boolean;
  productCount: number;
  createdAt: string;
}

export interface CreateCategoryRequest {
  name: string;
  description: string | null;
  color: string | null;
  sortOrder: number;
}

export interface UpdateCategoryRequest {
  name: string;
  description: string | null;
  color: string | null;
  sortOrder: number;
}

export interface StockTransfer {
  id: string;
  productId: string;
  productName: string;
  fromLocation: string;
  toLocation: string;
  qty: number;
  status: string;
  transferDate: string;
  notes: string | null;
  createdAt: string;
}
export interface CreateStockTransferRequest {
  productId: string;
  productName: string;
  fromLocation: string;
  toLocation: string;
  qty: number;
  transferDate: string;
  notes: string | null;
}

export interface SupplierProduct {
  id: string;
  supplierId: string;
  supplierName: string;
  productId: string;
  productName: string;
  sku: string;
  supplierSku: string | null;
  unitPrice: number;
  leadTimeDays: number;
  isPreferred: boolean;
}

export interface ProductImage {
  id: string;
  productId: string;
  url: string;
  isPrimary: boolean;
  sortOrder: number;
  createdAt: string;
}

export interface ReorderSuggestion {
  id: string;
  name: string;
  sku: string;
  category: string | null;
  unit: string;
  currentStock: number;
  reorderLevel: number;
  suggestedOrderQty: number;
  urgency: 'OutOfStock' | 'Critical' | 'Low';
}

export interface CreateSupplierProductRequest {
  supplierId: string;
  supplierName: string;
  productId: string;
  productName: string;
  sku: string;
  supplierSku: string | null;
  unitPrice: number;
  leadTimeDays: number;
  isPreferred: boolean;
}

@Injectable({ providedIn: 'root' })
export class InventoryService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/inventory`;

  getAll(): Promise<Product[]> {
    return firstValueFrom(this.http.get<Product[]>(`${this.baseUrl}/products`));
  }

  getById(id: string): Promise<Product> {
    return firstValueFrom(this.http.get<Product>(`${this.baseUrl}/products/${id}`));
  }

  create(request: CreateProductRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.baseUrl}/products`, request));
  }

  update(id: string, request: UpdateProductRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/products/${id}`, request));
  }

  adjustStock(id: string, request: AdjustStockRequest): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/products/${id}/stock`, request));
  }

  batchAdjustStock(items: BatchAdjustItem[]): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/products/batch-adjust`, items));
  }

  bulkImport(items: BulkImportProductRequest[]): Promise<BulkImportResult> {
    return firstValueFrom(this.http.post<BulkImportResult>(`${this.baseUrl}/products/import`, items));
  }

  getMovements(id: string): Promise<StockMovement[]> {
    return firstValueFrom(this.http.get<StockMovement[]>(`${this.baseUrl}/products/${id}/movements`));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/products/${id}`));
  }

  uploadImage(id: string, file: File): Promise<{ url: string }> {
    const form = new FormData();
    form.append('file', file);
    return firstValueFrom(this.http.post<{ url: string }>(`${this.baseUrl}/products/${id}/image`, form));
  }

  deleteImage(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/products/${id}/image`));
  }

  // Categories
  getCategories(): Promise<Category[]> {
    return firstValueFrom(this.http.get<Category[]>(`${this.baseUrl}/categories`));
  }

  createCategory(request: CreateCategoryRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.baseUrl}/categories`, request));
  }

  updateCategory(id: string, request: UpdateCategoryRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/categories/${id}`, request));
  }

  toggleCategory(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/categories/${id}/toggle`, {}));
  }

  deleteCategory(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/categories/${id}`));
  }

  getTransfers(): Promise<StockTransfer[]> { return firstValueFrom(this.http.get<StockTransfer[]>(`${this.baseUrl}/transfers`)); }
  createTransfer(r: CreateStockTransferRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.baseUrl}/transfers`, r)); }
  completeTransfer(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.baseUrl}/transfers/${id}/complete`, {})); }
  cancelTransfer(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.baseUrl}/transfers/${id}/cancel`, {})); }

  getSupplierProducts(): Promise<SupplierProduct[]> {
    return firstValueFrom(this.http.get<SupplierProduct[]>(`${this.baseUrl}/supplier-products`));
  }

  createSupplierProduct(req: CreateSupplierProductRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.baseUrl}/supplier-products`, req));
  }

  updateSupplierProduct(id: string, req: Partial<CreateSupplierProductRequest>): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/supplier-products/${id}`, req));
  }

  deleteSupplierProduct(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/supplier-products/${id}`));
  }

  setPreferredSupplier(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/supplier-products/${id}/set-preferred`, {}));
  }

  getReorderSuggestions(): Promise<ReorderSuggestion[]> {
    return firstValueFrom(this.http.get<ReorderSuggestion[]>(`${this.baseUrl}/reorder-suggestions`));
  }

  getProductImages(productId: string): Promise<ProductImage[]> {
    return firstValueFrom(this.http.get<ProductImage[]>(`${this.baseUrl}/products/${productId}/images`));
  }

  addProductImage(productId: string, file: File): Promise<{ id: string; url: string }> {
    const fd = new FormData();
    fd.append('file', file);
    return firstValueFrom(this.http.post<{ id: string; url: string }>(`${this.baseUrl}/products/${productId}/images`, fd));
  }

  deleteProductImage(productId: string, imageId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/products/${productId}/images/${imageId}`));
  }

  setPrimaryProductImage(productId: string, imageId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/products/${productId}/images/${imageId}/set-primary`, {}));
  }
}
