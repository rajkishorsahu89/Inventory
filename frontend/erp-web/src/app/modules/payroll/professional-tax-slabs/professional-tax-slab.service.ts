import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface ProfessionalTaxSlab {
  id: string;
  state: string;
  minIncome: number;
  maxIncome: number | null;
  amount: number;
}

export interface CreateProfessionalTaxSlabRequest {
  state: string;
  minIncome: number;
  maxIncome: number | null;
  amount: number;
}

export interface UpdateProfessionalTaxSlabRequest {
  minIncome: number;
  maxIncome: number | null;
  amount: number;
}

@Injectable({ providedIn: 'root' })
export class ProfessionalTaxSlabService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/tax/professional-tax-slabs`;

  getAll(state?: string): Promise<ProfessionalTaxSlab[]> {
    return firstValueFrom(this.http.get<ProfessionalTaxSlab[]>(this.baseUrl, { params: state ? { state } : {} }));
  }

  create(request: CreateProfessionalTaxSlabRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  update(id: string, request: UpdateProfessionalTaxSlabRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.baseUrl}/${id}`, request));
  }

  delete(id: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${this.baseUrl}/${id}`));
  }
}
