import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

const SUPPLIER_TOKEN_KEY = 'erp_supplier_token';
const SUPPLIER_NAME_KEY = 'erp_supplier_name';

@Injectable({ providedIn: 'root' })
export class SupplierAuthService {
  private readonly http = inject(HttpClient);

  private readonly tokenSignal = signal<string | null>(localStorage.getItem(SUPPLIER_TOKEN_KEY));
  private readonly nameSignal = signal<string | null>(localStorage.getItem(SUPPLIER_NAME_KEY));

  readonly token = this.tokenSignal.asReadonly();
  readonly supplierName = this.nameSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.tokenSignal() !== null);

  requestLoginLink(organisationId: string, email: string): Promise<{ message: string }> {
    return firstValueFrom(
      this.http.post<{ message: string }>(
        `${API_BASE_URL}/api/public/suppliers/${organisationId}/login/request`,
        { email }
      )
    );
  }

  async verifyLoginToken(organisationId: string, token: string): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<{ access_token: string; supplierName: string }>(
        `${API_BASE_URL}/api/public/suppliers/${organisationId}/login/verify`,
        { token }
      )
    );
    localStorage.setItem(SUPPLIER_TOKEN_KEY, response.access_token);
    localStorage.setItem(SUPPLIER_NAME_KEY, response.supplierName);
    this.tokenSignal.set(response.access_token);
    this.nameSignal.set(response.supplierName);
  }

  logout(): void {
    localStorage.removeItem(SUPPLIER_TOKEN_KEY);
    localStorage.removeItem(SUPPLIER_NAME_KEY);
    this.tokenSignal.set(null);
    this.nameSignal.set(null);
  }
}
