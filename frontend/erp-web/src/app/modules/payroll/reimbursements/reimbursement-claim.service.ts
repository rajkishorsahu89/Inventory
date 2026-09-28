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
  invoiceNumber: string | null;
  billDate: string | null;
  status: string;
  requestedAt: string;
  autoApproved: boolean;
  receiptCount: number;
}

export interface ReimbursementPolicy {
  category: string;
  autoApproveLimit: number;
  receiptRequiredAbove: number;
}

export interface ReimbursementReceipt {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedAt: string;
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

  getReceipts(claimId: string): Promise<ReimbursementReceipt[]> {
    return firstValueFrom(this.http.get<ReimbursementReceipt[]>(`${this.baseUrl}/${claimId}/receipts`));
  }

  async downloadReceipt(claimId: string, receipt: ReimbursementReceipt): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get(`${this.baseUrl}/${claimId}/receipts/${receipt.id}/download`, { responseType: 'blob' }),
    );
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = receipt.fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  getPolicies(): Promise<ReimbursementPolicy[]> {
    return firstValueFrom(this.http.get<ReimbursementPolicy[]>(`${this.baseUrl}/policies`));
  }

  setPolicy(category: string, autoApproveLimit: number, receiptRequiredAbove: number): Promise<void> {
    return firstValueFrom(
      this.http.put<void>(`${this.baseUrl}/policies/${category}`, { autoApproveLimit, receiptRequiredAbove }),
    );
  }
}
