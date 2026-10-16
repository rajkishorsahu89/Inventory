import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

interface CustomerLoginResponse {
  access_token: string;
  customerId: string;
  customerName: string;
}

@Injectable({ providedIn: 'root' })
export class CustomerAuthService {
  private readonly http = inject(HttpClient);

  private readonly tokenSignal = signal<string | null>(
    (() => { try { return localStorage.getItem('erp_customer_token'); } catch { return null; } })()
  );

  readonly token = this.tokenSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.tokenSignal() !== null);

  customerName(): string {
    try { return localStorage.getItem('erp_customer_name') ?? ''; } catch { return ''; }
  }

  async requestLoginLink(organisationId: string, email: string): Promise<void> {
    await firstValueFrom(
      this.http.post(`${API_BASE_URL}/api/public/customers/${organisationId}/login/request`, { email })
    );
  }

  async verifyLoginToken(organisationId: string, token: string): Promise<void> {
    const res = await firstValueFrom(
      this.http.post<CustomerLoginResponse>(
        `${API_BASE_URL}/api/public/customers/${organisationId}/login/verify`,
        { token }
      )
    );
    try {
      localStorage.setItem('erp_customer_token', res.access_token);
      localStorage.setItem('erp_customer_name', res.customerName);
    } catch { /* storage unavailable */ }
    this.tokenSignal.set(res.access_token);
  }

  logout(): void {
    try {
      localStorage.removeItem('erp_customer_token');
      localStorage.removeItem('erp_customer_name');
    } catch { /* storage unavailable */ }
    this.tokenSignal.set(null);
  }
}
