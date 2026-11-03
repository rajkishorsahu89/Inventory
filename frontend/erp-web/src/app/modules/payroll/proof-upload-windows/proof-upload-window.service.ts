import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface ProofUploadWindow {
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
export class ProofUploadWindowService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/tax/proof-upload-windows`;

  getAll(): Promise<ProofUploadWindow[]> {
    return firstValueFrom(this.http.get<ProofUploadWindow[]>(this.base));
  }

  open(financialYearStartYear: number, startsAt: string, endsAt: string): Promise<ProofUploadWindow> {
    return firstValueFrom(this.http.post<ProofUploadWindow>(this.base, { financialYearStartYear, startsAt, endsAt }));
  }

  update(id: string, financialYearStartYear: number, startsAt: string, endsAt: string): Promise<void> {
    return firstValueFrom(this.http.patch<void>(`${this.base}/${id}`, { financialYearStartYear, startsAt, endsAt }));
  }

  close(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.base}/${id}/close`, {}));
  }

  getActiveForEmployee(financialYearStartYear: number): Promise<ProofUploadWindow | null> {
    return firstValueFrom(
      this.http.get<ProofUploadWindow | null>(`${API_BASE_URL}/api/tax/proof-upload-windows/active/${financialYearStartYear}`)
    ).catch(() => null);
  }
}
