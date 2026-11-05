import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';

export interface TaxProofDocument {
  id: string;
  employeeId: string;
  financialYearStartYear: number;
  category: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedAt: string;
  month: number | null;
  year: number | null;
  referenceNumber: string | null;
  reviewStatus: 'Pending' | 'Accepted' | 'Rejected' | 'ResubmissionRequired';
  reviewedAt: string | null;
  rejectionNote: string | null;
}

export interface ProofSubmissionStatus {
  id: string;
  employeeId: string;
  financialYearStartYear: number;
  status: 'Draft' | 'Submitted' | 'Approved' | 'ResubmissionRequired';
  submittedAt: string | null;
  updatedAt: string;
  reviewedAt: string | null;
  reviewNotes: string | null;
}

export type TaxRegime = 'Old' | 'New';

export interface TaxAnnualBreakup {
  grossSalary: number;
  standardDeduction: number;
  hraExemption: number;
  section80CAmount: number;
  section80DAmount: number;
  section24BAmount: number;
  section80CCD1BAmount: number;
  section80EAmount: number;
  section80GAmount: number;
  taxableIncome: number;
  totalTaxLiability: number;
  regime: TaxRegime;
  priorEmployerIncome: number;
  priorEmployerTaxDeducted: number;
  surcharge: number;
  section87ARebate: number;
}

export interface DeclarationTaxComputation {
  breakup: TaxAnnualBreakup;
  isProjected: boolean;
  annualCtc: number;
}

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

  getById(id: string): Promise<EmployeeTaxDeclaration | null> {
    return firstValueFrom(this.http.get<EmployeeTaxDeclaration>(`${this.baseUrl}/${id}`))
      .catch(() => null);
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

  getProofDocuments(id: string): Promise<TaxProofDocument[]> {
    return firstValueFrom(this.http.get<TaxProofDocument[]>(`${this.baseUrl}/${id}/proof-documents`));
  }

  downloadProofDocument(declarationId: string, docId: string, fileName: string): void {
    const url = `${this.baseUrl}/${declarationId}/proof-documents/${docId}/download`;
    this.http.get(url, { responseType: 'blob' }).subscribe(blob => {
      const a = document.createElement('a');
      a.href = URL.createObjectURL(blob);
      a.download = fileName;
      a.click();
      URL.revokeObjectURL(a.href);
    });
  }

  getProofDocumentBlobUrl(declarationId: string, docId: string): Promise<string> {
    const url = `${this.baseUrl}/${declarationId}/proof-documents/${docId}/download`;
    return firstValueFrom(this.http.get(url, { responseType: 'blob' }))
      .then(blob => URL.createObjectURL(blob));
  }

  reviewProofDocument(declarationId: string, docId: string, action: 'Accept' | 'Reject' | 'RequestResubmit', note: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${declarationId}/proof-documents/${docId}/review`, { action, note }));
  }

  getProofSubmission(declarationId: string): Promise<ProofSubmissionStatus | null> {
    return firstValueFrom(this.http.get<ProofSubmissionStatus>(`${this.baseUrl}/${declarationId}/proof-submission`))
      .catch(() => null);
  }

  approveProofSubmission(declarationId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${declarationId}/proof-submission/approve`, {}));
  }

  requestProofResubmission(declarationId: string, notes: string | null): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${this.baseUrl}/${declarationId}/proof-submission/request-resubmission`, { notes }));
  }

  getTaxComputation(declarationId: string): Promise<DeclarationTaxComputation | null> {
    return firstValueFrom(this.http.get<DeclarationTaxComputation>(`${this.baseUrl}/${declarationId}/tax-computation`))
      .catch(() => null);
  }
}
