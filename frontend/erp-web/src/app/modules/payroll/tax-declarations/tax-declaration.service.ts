import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export type TaxRegime = 'Old' | 'New';

export interface EmployeeTaxDeclaration {
  id: string;
  employeeId: string;
  financialYearStartYear: number;
  rentPaidAnnual: number;
  isMetroCity: boolean;
  ppfAmount: number;
  elssAmount: number;
  lifeInsurancePremiumAmount: number;
  homeLoanPrincipalAmount: number;
  tuitionFeesAmount: number;
  otherSection80CAmount: number;
  section80CAmount: number;
  section80DSelfAndFamily: number;
  section80DParents: number;
  regime: TaxRegime;
  status: string;
  submittedAt: string;
  rejectionReason: string | null;
}

// Admin-facing verification queue, gated by TaxDeclaration.View/TaxDeclaration.Manage
// — distinct from EssService's tax-declaration methods, which are always scoped to
// the logged-in user's own employee record.
@Injectable({ providedIn: 'root' })
export class TaxDeclarationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/tax/declarations`;

  getAll(): Promise<EmployeeTaxDeclaration[]> {
    return firstValueFrom(this.http.get<EmployeeTaxDeclaration[]>(this.baseUrl));
  }

  getPending(): Promise<EmployeeTaxDeclaration[]> {
    return firstValueFrom(this.http.get<EmployeeTaxDeclaration[]>(`${this.baseUrl}/pending`));
  }

  verify(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/verify`, {}));
  }

  reject(id: string, reason: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/reject`, { reason }));
  }
}
