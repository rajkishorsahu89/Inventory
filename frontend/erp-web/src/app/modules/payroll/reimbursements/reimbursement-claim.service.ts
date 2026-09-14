import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface ReimbursementClaim {
  id: string;
  employeeId: string;
  category: string;
  amount: number;
  claimDate: string;
  description: string;
  status: string;
  requestedAt: string;
}

// Admin-facing claim access for any employee, gated by Reimbursement.View/
// Reimbursement.Approve — distinct from EssService's claim methods, which are
// always scoped to the logged-in user's own employee record.
@Injectable({ providedIn: 'root' })
export class ReimbursementClaimService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/payroll/reimbursement-claims`;

  getAll(): Promise<ReimbursementClaim[]> {
    return firstValueFrom(this.http.get<ReimbursementClaim[]>(this.baseUrl));
  }

  getPending(): Promise<ReimbursementClaim[]> {
    return firstValueFrom(this.http.get<ReimbursementClaim[]>(`${this.baseUrl}/pending`));
  }

  getForEmployee(employeeId: string): Promise<ReimbursementClaim[]> {
    return firstValueFrom(this.http.get<ReimbursementClaim[]>(`${this.baseUrl}/employee/${employeeId}`));
  }

  approve(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/approve`, {}));
  }

  reject(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/reject`, {}));
  }
}
