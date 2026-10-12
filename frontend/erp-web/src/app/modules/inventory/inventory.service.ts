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
}

export interface UpdateProductRequest {
  name: string;
  category: string | null;
  description: string | null;
  unitPrice: number;
  reorderLevel: number;
  unit: string;
}

export interface AdjustStockRequest {
  movementType: string;
  quantity: number;
  note: string | null;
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

  getMovements(id: string): Promise<StockMovement[]> {
    return firstValueFrom(this.http.get<StockMovement[]>(`${this.baseUrl}/products/${id}/movements`));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/products/${id}`));
  }
}
