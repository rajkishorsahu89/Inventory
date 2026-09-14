import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type TaxRegime = 'Old' | 'New';

export interface TaxSlab {
  id: string;
  financialYearStartYear: number;
  regime: TaxRegime;
  minIncome: number;
  maxIncome: number | null;
  rate: number; // fraction, e.g. 0.05 for 5%
}

export interface CreateTaxSlabRequest {
  financialYearStartYear: number;
  regime: TaxRegime;
  minIncome: number;
  maxIncome: number | null;
  rate: number;
}

export interface UpdateTaxSlabRequest {
  minIncome: number;
  maxIncome: number | null;
  rate: number;
}

// Indian financial year: 1 April - 31 March. Mirrors
// ERP.BuildingBlocks.Time.FinancialYear.StartYearFor server-side.
export function currentFinancialYearStartYear(today: Date = new Date()): number {
  const month = today.getMonth() + 1; // JS months are 0-indexed
  return month >= 4 ? today.getFullYear() : today.getFullYear() - 1;
}

export function financialYearDisplay(startYear: number): string {
  return `${startYear}-${String((startYear + 1) % 100).padStart(2, '0')}`;
}

@Injectable({ providedIn: 'root' })
export class TaxSlabService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/tax/slabs`;

  getAll(financialYearStartYear: number, regime: TaxRegime): Promise<TaxSlab[]> {
    return firstValueFrom(
      this.http.get<TaxSlab[]>(this.baseUrl, { params: { financialYearStartYear, regime } }),
    );
  }

  create(request: CreateTaxSlabRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: UpdateTaxSlabRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
