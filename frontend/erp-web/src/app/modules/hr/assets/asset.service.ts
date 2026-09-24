import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Asset {
  id: string;
  assetTag: string;
  name: string;
  category: string;
  serialNumber: string | null;
  condition: string;
  status: string;
  currentEmployeeId: string | null;
  currentEmployeeName: string | null;
  issuedAt: string | null;
  createdAt: string;
}

export interface CreateAssetRequest {
  assetTag: string;
  name: string;
  category: string;
  serialNumber: string | null;
  condition: string;
}

@Injectable({ providedIn: 'root' })
export class AssetService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/assets`;

  getAll(): Promise<Asset[]> {
    return firstValueFrom(this.http.get<Asset[]>(this.baseUrl));
  }

  create(request: CreateAssetRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  issue(id: string, employeeId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/issue`, { employeeId }));
  }

  return(id: string, conditionOnReturn: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/return`, { conditionOnReturn }));
  }

  retire(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/retire`, {}));
  }

  markRepaired(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/mark-repaired`, {}));
  }
}
