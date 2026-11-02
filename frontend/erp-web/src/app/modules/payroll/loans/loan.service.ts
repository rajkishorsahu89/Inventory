import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface Loan {
  id: string;
  employeeId: string;
  principalAmount: number;
  monthlyEmi: number;
  tenureMonths: number;
  interestRateAnnual: number;
  purpose: string;
  status: string;
  requestedAt: string;
  disbursedOn: string | null;
  outstandingBalance: number;
}

export interface LoanRepaymentEntry {
  installmentNumber: number;
  dueDate: string;
  emiAmount: number;
  principalComponent: number;
  outstandingAfter: number;
  status: string;
  paidOn: string | null;
  payrollRunId: string | null;
}

export interface CreateLoanRequest {
  employeeId: string;
  principalAmount: number;
  monthlyEmi: number;
  tenureMonths: number;
  interestRateAnnual: number;
  purpose: string;
  disbursedOn: string;
}

// Admin-facing loan access for any employee, gated by Loan.View/Loan.Approve —
// distinct from EssService's loan methods, which are always scoped to the
// logged-in user's own employee record.
@Injectable({ providedIn: 'root' })
export class LoanService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api/payroll/loans`;

  getAll(): Promise<Loan[]> {
    return firstValueFrom(this.http.get<Loan[]>(this.baseUrl));
  }

  getPending(): Promise<Loan[]> {
    return firstValueFrom(this.http.get<Loan[]>(`${this.baseUrl}/pending`));
  }

  getForEmployee(employeeId: string): Promise<Loan[]> {
    return firstValueFrom(this.http.get<Loan[]>(`${this.baseUrl}/employee/${employeeId}`));
  }

  getById(id: string): Promise<Loan> {
    return firstValueFrom(this.http.get<Loan>(`${this.baseUrl}/${id}`));
  }

  getRepaymentSchedule(id: string): Promise<LoanRepaymentEntry[]> {
    return firstValueFrom(this.http.get<LoanRepaymentEntry[]>(`${this.baseUrl}/${id}/repayment-schedule`));
  }

  create(request: CreateLoanRequest): Promise<string> {
    return firstValueFrom(this.http.post<string>(this.baseUrl, request));
  }

  approve(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/approve`, {}));
  }

  reject(id: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${id}/reject`, {}));
  }
}
