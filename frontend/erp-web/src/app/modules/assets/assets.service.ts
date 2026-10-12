import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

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
  createdAt: string;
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
}

export interface RecordDepreciationRequest {
  periodYear: number;
  periodMonth: number;
  amount: number;
  notes: string | null;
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

  disposeAsset(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/dispose`, {}));
  }

  recordDepreciation(id: string, request: RecordDepreciationRequest): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/depreciate`, request));
  }

  getDepreciations(id: string): Promise<AssetDepreciation[]> {
    return firstValueFrom(this.http.get<AssetDepreciation[]>(`${this.baseUrl}/${id}/depreciations`));
  }
}
