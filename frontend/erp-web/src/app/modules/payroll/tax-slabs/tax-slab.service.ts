import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface TaxSlab {
  id: string;
  minIncome: number;
  maxIncome: number | null;
  rate: number; // fraction, e.g. 0.05 for 5%
}

export interface TaxSlabRequest {
  minIncome: number;
  maxIncome: number | null;
  rate: number;
}

@Injectable({ providedIn: 'root' })
export class TaxSlabService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/tax/slabs`;

  getAll(): Promise<TaxSlab[]> {
    return firstValueFrom(this.http.get<TaxSlab[]>(this.baseUrl));
  }

  create(request: TaxSlabRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: TaxSlabRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
