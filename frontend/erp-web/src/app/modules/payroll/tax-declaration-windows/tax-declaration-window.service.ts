import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface TaxDeclarationWindow {
  id: string;
  financialYearStartYear: number;
  openedAt: string;
  openedBy: string;
  startsAt: string;
  endsAt: string;
  closedAt: string | null;
  closedBy: string | null;
  isOpen: boolean;
}

@Injectable({ providedIn: 'root' })
export class TaxDeclarationWindowService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api`;

  getAll(): Promise<TaxDeclarationWindow[]> {
    return firstValueFrom(this.http.get<TaxDeclarationWindow[]>(`${this.base}/tax/declaration-windows`));
  }

  open(financialYearStartYear: number, startsAt: string, endsAt: string): Promise<TaxDeclarationWindow> {
    return firstValueFrom(this.http.post<TaxDeclarationWindow>(`${this.base}/tax/declaration-windows`, { financialYearStartYear, startsAt, endsAt }));
  }

  update(id: string, financialYearStartYear: number, startsAt: string, endsAt: string): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${this.base}/tax/declaration-windows/${id}`, { financialYearStartYear, startsAt, endsAt }));
  }

  close(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/tax/declaration-windows/${id}/close`, {}));
  }

  getActiveForEmployee(financialYearStartYear: number): Promise<TaxDeclarationWindow | null> {
    return firstValueFrom(
      this.http.get<TaxDeclarationWindow | null>(`${this.base}/ess/me/tax-declaration-window`, {
        params: { financialYearStartYear: String(financialYearStartYear) },
      })
    ).catch(() => null);
  }
}
