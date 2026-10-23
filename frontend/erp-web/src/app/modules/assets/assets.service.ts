import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface AssetCategory {
  id: string;
  name: string;
  description: string | null;
  createdAt: string;
}

export interface Asset {
  id: string;
  assetCode: string;
  name: string;
  category: string | null;
  purchaseDate: string;
  purchaseCost: number;
  usefulLifeYears: number;
  depreciationMethod: string;
  currentValue: number;
  location: string | null;
  assignedTo: string | null;
  status: string;
  notes: string | null;
  warrantyExpiry: string | null;
  insurancePolicyNumber: string | null;
  insuranceExpiry: string | null;
  hrAssetId: string | null;
  createdAt: string;
  disposalReason: string | null;
  disposalProceeds: number | null;
  disposedAt: string | null;
}

export interface AssetDepreciation {
  id: string;
  assetId: string;
  periodYear: number;
  periodMonth: number;
  amount: number;
  closingValue: number;
  notes: string | null;
  recordedAt: string;
}

export interface AssetMaintenance {
  id: string;
  assetId: string;
  maintenanceDate: string;
  description: string;
  vendor: string | null;
  cost: number;
  status: string;
  resolvedDate: string | null;
  notes: string | null;
  createdAt: string;
}

export interface AssetAssignmentHistory {
  id: string;
  assetId: string;
  assignedTo: string | null;
  assignedAt: string;
  returnedAt: string | null;
}

export interface CreateAssetRequest {
  name: string;
  category: string | null;
  purchaseDate: string;
  purchaseCost: number;
  usefulLifeYears: number;
  depreciationMethod: string;
  location: string | null;
  assignedTo: string | null;
  notes: string | null;
  warrantyExpiry: string | null;
  insurancePolicyNumber: string | null;
  insuranceExpiry: string | null;
  hrAssetId: string | null;
}

export interface UpdateAssetRequest {
  name: string;
  category: string | null;
  purchaseDate: string;
  purchaseCost: number;
  usefulLifeYears: number;
  depreciationMethod: string;
  location: string | null;
  assignedTo: string | null;
  status: string;
  notes: string | null;
  warrantyExpiry: string | null;
  insurancePolicyNumber: string | null;
  insuranceExpiry: string | null;
  hrAssetId: string | null;
}

export interface ImportAssetRow {
  name: string;
  category: string | null;
  purchaseDate: string;
  purchaseCost: number;
  usefulLifeYears: number;
  depreciationMethod: string;
  location: string | null;
}

export interface RecordDepreciationRequest {
  periodYear: number;
  periodMonth: number;
  amount: number;
  notes: string | null;
}

export interface CreateMaintenanceRequest {
  maintenanceDate: string;
  description: string;
  vendor: string | null;
  cost: number;
  status: string;
  notes: string | null;
}

export interface BulkDepreciationResult {
  processed: number;
  skipped: number;
  totalAmount: number;
}

export interface DisposeAssetRequest {
  disposedAt: string;
  proceeds: number | null;
  reason: string | null;
}

export interface RevalueAssetRequest {
  newValue: number;
  reason: string | null;
}

@Injectable({ providedIn: 'root' })
export class AssetsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/assets`;

  getAssets(): Promise<Asset[]> {
    return firstValueFrom(this.http.get<Asset[]>(this.baseUrl));
  }

  getAsset(id: string): Promise<Asset> {
    return firstValueFrom(this.http.get<Asset>(`${this.baseUrl}/${id}`));
  }

  createAsset(request: CreateAssetRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(this.baseUrl, request));
  }

  updateAsset(id: string, request: UpdateAssetRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  disposeAsset(id: string, request: DisposeAssetRequest): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/dispose`, request));
  }

  revalueAsset(id: string, request: RevalueAssetRequest): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/revalue`, request));
  }

  recordDepreciation(id: string, request: RecordDepreciationRequest): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/depreciate`, request));
  }

  getDepreciations(id: string): Promise<AssetDepreciation[]> {
    return firstValueFrom(this.http.get<AssetDepreciation[]>(`${this.baseUrl}/${id}/depreciations`));
  }

  bulkDepreciate(periodYear: number, periodMonth: number): Promise<BulkDepreciationResult> {
    return firstValueFrom(this.http.post<BulkDepreciationResult>(`${this.baseUrl}/bulk-depreciate`, { periodYear, periodMonth }));
  }

  // Maintenance
  getMaintenanceLogs(id: string): Promise<AssetMaintenance[]> {
    return firstValueFrom(this.http.get<AssetMaintenance[]>(`${this.baseUrl}/${id}/maintenance`));
  }

  createMaintenanceLog(id: string, request: CreateMaintenanceRequest): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.baseUrl}/${id}/maintenance`, request));
  }

  updateMaintenanceLog(logId: string, request: CreateMaintenanceRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/maintenance/${logId}`, request));
  }

  deleteMaintenanceLog(logId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/maintenance/${logId}`));
  }

  // Assignment history
  getAssignmentHistory(id: string): Promise<AssetAssignmentHistory[]> {
    return firstValueFrom(this.http.get<AssetAssignmentHistory[]>(`${this.baseUrl}/${id}/assignment-history`));
  }

  exportPdf(): Promise<Blob> {
    return firstValueFrom(this.http.get(`${this.baseUrl}/export/pdf`, { responseType: 'blob' }));
  }

  downloadDepreciationSchedulePdf(id: string): Promise<Blob> {
    return firstValueFrom(this.http.get(`${this.baseUrl}/${id}/depreciation-schedule/pdf`, { responseType: 'blob' }));
  }

  getDepreciationPendingCount(year: number, month: number): Promise<{ pendingCount: number }> {
    return firstValueFrom(this.http.get<{ pendingCount: number }>(`${this.baseUrl}/bulk-depreciate/pending-count`, { params: { year, month } }));
  }

  importAssets(rows: ImportAssetRow[]): Promise<{ created: number; errors: string[] }> {
    return firstValueFrom(this.http.post<{ created: number; errors: string[] }>(`${this.baseUrl}/import`, rows));
  }

  // Categories
  getCategories(): Promise<AssetCategory[]> {
    return firstValueFrom(this.http.get<AssetCategory[]>(`${this.baseUrl}/categories`));
  }

  createCategory(request: { name: string; description: string | null }): Promise<{ id: string }> {
    return firstValueFrom(this.http.post<{ id: string }>(`${this.baseUrl}/categories`, request));
  }

  updateCategory(id: string, request: { name: string; description: string | null }): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/categories/${id}`, request));
  }

  deleteCategory(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/categories/${id}`));
  }
}
