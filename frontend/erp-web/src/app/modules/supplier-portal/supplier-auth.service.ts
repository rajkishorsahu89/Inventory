import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

const SUPPLIER_TOKEN_KEY = 'erp_supplier_token';
const SUPPLIER_NAME_KEY = 'erp_supplier_name';
const SUPPLIER_ORG_SLUG_KEY = 'erp_supplier_org_slug';
const SUPPLIER_ORG_NAME_KEY = 'erp_supplier_org_name';
const SUPPLIER_ORG_LOGO_KEY = 'erp_supplier_org_logo';

export interface OrgChoice {
  id: string;
  name: string;
  slug: string;
}

@Injectable({ providedIn: 'root' })
export class SupplierAuthService {
  private readonly http = inject(HttpClient);

  private readonly tokenSignal = signal<string | null>(localStorage.getItem(SUPPLIER_TOKEN_KEY));
  private readonly nameSignal = signal<string | null>(localStorage.getItem(SUPPLIER_NAME_KEY));
  private readonly orgSlugSignal = signal<string | null>(localStorage.getItem(SUPPLIER_ORG_SLUG_KEY));
  private readonly orgNameSignal = signal<string | null>(localStorage.getItem(SUPPLIER_ORG_NAME_KEY));
  private readonly orgLogoSignal = signal<string | null>(localStorage.getItem(SUPPLIER_ORG_LOGO_KEY));

  readonly token = this.tokenSignal.asReadonly();
  readonly supplierName = this.nameSignal.asReadonly();
  readonly orgSlug = this.orgSlugSignal.asReadonly();
  readonly orgName = this.orgNameSignal.asReadonly();
  readonly orgLogo = this.orgLogoSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.tokenSignal() !== null);

  // Global request — no orgId needed; backend resolves which org(s) the email belongs to.
  // Returns { message } on single-org, or { multipleOrgs: true, orgs: [...] } on multiple.
  requestLoginLinkGlobal(email: string): Promise<{ message?: string; multipleOrgs?: boolean; orgs?: OrgChoice[] }> {
    return firstValueFrom(
      this.http.post<{ message?: string; multipleOrgs?: boolean; orgs?: OrgChoice[] }>(
        `${API_BASE_URL}/api/public/suppliers/login/request`,
        { email }
      )
    );
  }

  // Org-specific request — used from the multi-org picker.
  requestLoginLink(organisationId: string, email: string): Promise<{ message: string }> {
    return firstValueFrom(
      this.http.post<{ message: string }>(
        `${API_BASE_URL}/api/public/suppliers/${organisationId}/login/request`,
        { email }
      )
    );
  }

  // Global verify — token auto-resolves the org; returns orgSlug for redirect.
  async verifyLoginTokenGlobal(token: string): Promise<string> {
    const response = await firstValueFrom(
      this.http.post<{ access_token: string; supplierName: string; orgName: string; orgSlug: string; orgLogoUrl?: string }>(
        `${API_BASE_URL}/api/public/suppliers/login/verify`,
        { token }
      )
    );
    this.storeSession(response.access_token, response.supplierName, response.orgSlug, response.orgName, response.orgLogoUrl ?? null);
    return response.orgSlug;
  }

  // Legacy org-scoped verify (kept for old in-flight magic links).
  async verifyLoginToken(organisationId: string, token: string): Promise<string> {
    const response = await firstValueFrom(
      this.http.post<{ access_token: string; supplierName: string; orgName: string; orgSlug: string; orgLogoUrl?: string }>(
        `${API_BASE_URL}/api/public/suppliers/${organisationId}/login/verify`,
        { token }
      )
    );
    this.storeSession(response.access_token, response.supplierName, response.orgSlug, response.orgName, response.orgLogoUrl ?? null);
    return response.orgSlug;
  }

  private storeSession(token: string, name: string, slug: string, orgName: string, orgLogo: string | null): void {
    localStorage.setItem(SUPPLIER_TOKEN_KEY, token);
    localStorage.setItem(SUPPLIER_NAME_KEY, name);
    localStorage.setItem(SUPPLIER_ORG_SLUG_KEY, slug);
    localStorage.setItem(SUPPLIER_ORG_NAME_KEY, orgName);
    if (orgLogo) localStorage.setItem(SUPPLIER_ORG_LOGO_KEY, orgLogo);
    else localStorage.removeItem(SUPPLIER_ORG_LOGO_KEY);
    this.tokenSignal.set(token);
    this.nameSignal.set(name);
    this.orgSlugSignal.set(slug);
    this.orgNameSignal.set(orgName);
    this.orgLogoSignal.set(orgLogo);
  }

  setOrgLogo(url: string | null): void {
    if (url) localStorage.setItem(SUPPLIER_ORG_LOGO_KEY, url);
    else localStorage.removeItem(SUPPLIER_ORG_LOGO_KEY);
    this.orgLogoSignal.set(url);
  }

  logout(): void {
    localStorage.removeItem(SUPPLIER_TOKEN_KEY);
    localStorage.removeItem(SUPPLIER_NAME_KEY);
    localStorage.removeItem(SUPPLIER_ORG_SLUG_KEY);
    localStorage.removeItem(SUPPLIER_ORG_NAME_KEY);
    localStorage.removeItem(SUPPLIER_ORG_LOGO_KEY);
    this.tokenSignal.set(null);
    this.nameSignal.set(null);
    this.orgSlugSignal.set(null);
    this.orgNameSignal.set(null);
    this.orgLogoSignal.set(null);
  }
}
