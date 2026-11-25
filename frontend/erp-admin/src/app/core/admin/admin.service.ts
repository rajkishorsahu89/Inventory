import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api.config';

export interface OrganisationSummary {
  id: string;
  name: string;
  createdAt: string;
  activeModuleCount: number;
  subscriptionStatus: string | null;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface ModuleEntitlement {
  moduleCode: string;
  isActive: boolean;
}

export interface Subscription {
  orgName: string;
  planCode: string;
  status: string;
  startDate: string;
  trialEndsAt: string | null;
  convertedAt: string | null;
}

export interface PlatformStats {
  totalOrgs: number;
  trialCount: number;
  activeCount: number;
  pastDueCount: number;
  expiredCount: number;
  cancelledCount: number;
}

export interface AuditLogEntry {
  id: string;
  platformUserId: string;
  action: string;
  targetOrganisationId: string | null;
  targetOrganisationName: string | null;
  details: string;
  occurredAt: string;
}

// All module codes the platform knows about (mirrors ERP.Platform.Subscriptions.PlanCatalog's
// ModuleCodes) — the entitlements endpoint only returns modules an org has ever had
// activated, so the toggle list needs the full catalog to offer "activate" for one
// it's never had.
export const ALL_MODULE_CODES = [
  'HR', 'PAYROLL', 'BENEFITS', 'TAX',
  'CRM', 'SALES', 'PURCHASING', 'INVENTORY',
  'FINANCE', 'PROJECTS', 'PRODUCTION', 'POS',
  'QUALITY', 'ASSETS',
  'CONTRACTS', 'MAINTENANCE', 'SUBSCRIPTIONS', 'WORKFLOWS',
  'MARKETING',
] as const;

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/admin`;

  getStats(): Promise<PlatformStats> {
    return firstValueFrom(this.http.get<PlatformStats>(`${this.baseUrl}/organisations/stats`));
  }

  listOrganisations(search: string, page: number, pageSize: number): Promise<PagedResult<OrganisationSummary>> {
    const params: Record<string, string> = { page: String(page), pageSize: String(pageSize) };
    if (search.trim()) {
      params['search'] = search.trim();
    }
    const query = new URLSearchParams(params).toString();
    return firstValueFrom(this.http.get<PagedResult<OrganisationSummary>>(`${this.baseUrl}/organisations?${query}`));
  }

  getEntitlements(organisationId: string): Promise<ModuleEntitlement[]> {
    return firstValueFrom(this.http.get<ModuleEntitlement[]>(`${this.baseUrl}/organisations/${organisationId}/modules`));
  }

  activateModule(organisationId: string, moduleCode: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/organisations/${organisationId}/modules/${moduleCode}/activate`, {}));
  }

  deactivateModule(organisationId: string, moduleCode: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/organisations/${organisationId}/modules/${moduleCode}/deactivate`, {}));
  }

  async getSubscription(organisationId: string): Promise<Subscription | null> {
    try {
      return await firstValueFrom(this.http.get<Subscription>(`${this.baseUrl}/organisations/${organisationId}/subscription`));
    } catch (err) {
      if (err instanceof HttpErrorResponse && err.status === 404) {
        return null;
      }
      throw err;
    }
  }


  extendTrial(organisationId: string, additionalDays: number): Promise<void> {
    return firstValueFrom(
      this.http.post<void>(`${this.baseUrl}/organisations/${organisationId}/subscription/extend-trial`, { additionalDays })
    );
  }

  activateSubscription(organisationId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/organisations/${organisationId}/subscription/activate`, {}));
  }

  suspendSubscription(organisationId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/organisations/${organisationId}/subscription/suspend`, {}));
  }

  cancelSubscription(organisationId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/organisations/${organisationId}/subscription/cancel`, {}));
  }

  reactivateSubscription(organisationId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/organisations/${organisationId}/subscription/reactivate`, {}));
  }

  getAuditLog(take = 100): Promise<AuditLogEntry[]> {
    return firstValueFrom(this.http.get<AuditLogEntry[]>(`${this.baseUrl}/audit-log?take=${take}`));
  }
}
