import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface GeoFenceZone {
  id: string;
  name: string;
  latitude: number;
  longitude: number;
  radiusMeters: number;
  isActive: boolean;
  branchId: string | null;
}

export interface GeoFenceZoneRequest {
  name: string;
  latitude: number;
  longitude: number;
  radiusMeters: number;
  isActive: boolean;
  branchId?: string | null;
}

@Injectable({ providedIn: 'root' })
export class GeoFenceZoneService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/hr/geo-fence-zones`;

  getAll(): Promise<GeoFenceZone[]> {
    return firstValueFrom(this.http.get<GeoFenceZone[]>(this.baseUrl));
  }

  create(request: Omit<GeoFenceZoneRequest, 'isActive'>): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: GeoFenceZoneRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
