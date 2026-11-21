import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface SignRequest { signatureType: string | null; signatureName: string | null; signatureData: string | null; }
export interface PartyItem { id: string; name: string; }
export interface SalesOrderItem { id: string; name: string; }

export interface ContractLine { id: string; description: string; qty: number; unitPrice: number; amount: number; }
export interface PublicContract {
  contractNumber: string; title: string; orgName: string; orgLogoUrl: string | null; partyName: string; partyType: string;
  contractType: string; startDate: string; endDate: string | null; value: number;
  status: string; notes: string | null; lines: ContractLine[];
  orgSignatureType: string | null; orgSignatureName: string | null;
  orgSignatureData: string | null; orgSignedAt: string | null;
  isExpired: boolean; isUsed: boolean;
}

export interface Contract {
  id: string; contractNumber: string; title: string;
  partyType: string; partyId: string | null; partyName: string;
  contractType: string; startDate: string; endDate: string | null;
  value: number; status: string; renewalAlertDays: number;
  notes: string | null; createdAt: string; lines: ContractLine[];
  signatureType: string | null; signatureName: string | null; signatureData: string | null; signedAt: string | null;
  partySignatureType: string | null; partySignatureName: string | null; partySignatureData: string | null; partySignedAt: string | null;
}
export interface ContractSummary {
  id: string; contractNumber: string; title: string;
  partyType: string; partyName: string; contractType: string;
  startDate: string; endDate: string | null; value: number;
  status: string; createdAt: string;
  isSigned: boolean; isPartySigned: boolean; hasAttachment: boolean;
}
export interface ContractLineRequest { description: string; qty: number; unitPrice: number; }
export interface CreateContractRequest {
  title: string; partyType: string; partyId: string | null; partyName: string;
  contractType: string; startDate: string; endDate: string | null;
  value: number; renewalAlertDays: number; notes: string | null;
  lines: ContractLineRequest[];
}

export interface ContractHistoryEntry { id: string; eventType: string; description: string; actor: string | null; occurredAt: string; }
export interface ApprovalStep { id: string; order: number; approverName: string; approverEmail: string; }
export interface ApprovalPolicy { id: string | null; isEnabled: boolean; requireAboveValue: number | null; steps: ApprovalStep[]; }
export interface SaveApprovalPolicyRequest { isEnabled: boolean; requireAboveValue: number | null; steps: { approverName: string; approverEmail: string; order: number }[]; }
export interface ContractApproval { id: string; contractId: string; contractNumber: string; title: string; partyName: string; contractType: string; value: number; approvalStatus: string; notes: string | null; requestedAt: string; decidedAt: string | null; decidedByName: string | null; }

export interface ContractTemplateLine { id: string; description: string; qty: number; unitPrice: number; }
export interface ContractTemplate {
  id: string; name: string; description: string | null; contractType: string;
  defaultNotes: string | null; renewalAlertDays: number; defaultValue: number;
  createdAt: string; lines: ContractTemplateLine[];
}
export interface CreateContractTemplateRequest {
  name: string; description: string | null; contractType: string;
  defaultNotes: string | null; renewalAlertDays: number; defaultValue: number;
  lines: ContractLineRequest[];
}

export interface ContractAmendment {
  id: string; versionNumber: number; description: string;
  changeType: string; amendedBy: string | null; amendedAt: string;
}
export interface AmendContractRequest {
  description: string; changeType: string; amendedBy: string | null;
  title: string | null; notes: string | null; value: number | null; endDate: string | null;
}
export interface ContractClause {
  id: string; title: string; content: string; category: string; createdAt: string;
}
export interface SaveClauseRequest { title: string; content: string; category: string; }
export interface BulkPartyRequest { partyId: string | null; partyName: string; }
export interface BulkCreateContractsRequest {
  templateId: string | null; contractType: string; startDate: string;
  endDate: string | null; value: number; renewalAlertDays: number;
  notes: string | null; partyType: string;
  parties: BulkPartyRequest[]; lines: ContractLineRequest[];
}

@Injectable({ providedIn: 'root' })
export class ContractsService {
  private http = inject(HttpClient);
  private base = API_BASE_URL;

  getAll() { return firstValueFrom(this.http.get<ContractSummary[]>(`${this.base}/api/contracts`)); }
  getById(id: string) { return firstValueFrom(this.http.get<Contract>(`${this.base}/api/contracts/${id}`)); }
  create(r: CreateContractRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/contracts`, r)); }
  update(id: string, r: CreateContractRequest) { return firstValueFrom(this.http.put(`${this.base}/api/contracts/${id}`, r)); }
  sign(id: string, payload: SignRequest) { return firstValueFrom(this.http.post(`${this.base}/api/contracts/${id}/sign`, payload)); }
  terminate(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/contracts/${id}/terminate`, {})); }
  delete(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/contracts/${id}`)); }
  renew(id: string) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/contracts/${id}/renew`, {})); }
  getHistory(id: string) { return firstValueFrom(this.http.get<ContractHistoryEntry[]>(`${this.base}/api/contracts/${id}/history`)); }
  getRenewalDue(days = 30) { return firstValueFrom(this.http.get<ContractSummary[]>(`${this.base}/api/contracts/renewal-due?withinDays=${days}`)); }

  async getSalesOrders(): Promise<SalesOrderItem[]> {
    const list = await firstValueFrom(this.http.get<{ id: string; soNumber: string; customerName: string }[]>(`${this.base}/api/sales/orders`));
    return list.map(o => ({ id: o.id, name: `${o.soNumber} — ${o.customerName}` }));
  }

  getCustomers() { return firstValueFrom(this.http.get<PartyItem[]>(`${this.base}/api/sales/customers`)); }
  getSuppliers() { return firstValueFrom(this.http.get<PartyItem[]>(`${this.base}/api/purchasing/suppliers`)); }
  async getEmployees(): Promise<PartyItem[]> {
    const list = await firstValueFrom(this.http.get<{ id: string; firstName: string; lastName: string; employeeCode: string }[]>(`${this.base}/api/hr/employees`));
    return list.map(e => ({ id: e.id, name: `${e.firstName} ${e.lastName}`.trim() || e.employeeCode }));
  }

  downloadPdf(id: string): void {
    this.http.get(`${this.base}/api/contracts/${id}/pdf`, { responseType: 'blob' }).subscribe(blob => {
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `contract-${id}.pdf`;
      a.click();
      setTimeout(() => URL.revokeObjectURL(url), 10000);
    });
  }

  sendEmail(id: string, recipientEmail: string) {
    return firstValueFrom(this.http.post(`${this.base}/api/contracts/${id}/email`, { recipientEmail }));
  }

  sendForSignature(id: string, recipientEmail: string) {
    return firstValueFrom(this.http.post(`${this.base}/api/contracts/${id}/send-for-signature`, { recipientEmail }));
  }

  uploadAttachment(id: string, file: File) {
    const form = new FormData();
    form.append('file', file, file.name);
    return firstValueFrom(this.http.post<{ hasAttachment: boolean }>(`${this.base}/api/contracts/${id}/attachment`, form));
  }

  removeAttachment(id: string) {
    return firstValueFrom(this.http.delete(`${this.base}/api/contracts/${id}/attachment`));
  }

  getPublicContract(token: string) {
    return firstValueFrom(this.http.get<PublicContract>(`${this.base}/api/public/contracts/sign/${token}`));
  }

  signPublicContract(token: string, payload: SignRequest) {
    return firstValueFrom(this.http.post(`${this.base}/api/public/contracts/sign/${token}`, payload));
  }

  getPublicPdfUrl(token: string) {
    return `${this.base}/api/public/contracts/sign/${token}/pdf`;
  }

  getApprovalPolicy() { return firstValueFrom(this.http.get<ApprovalPolicy>(`${this.base}/api/contract-approvals/policy`)); }
  saveApprovalPolicy(r: SaveApprovalPolicyRequest) { return firstValueFrom(this.http.put(`${this.base}/api/contract-approvals/policy`, r)); }
  submitForApproval(contractId: string) { return firstValueFrom(this.http.post(`${this.base}/api/contract-approvals/${contractId}/submit`, {})); }
  getPendingApprovals() { return firstValueFrom(this.http.get<ContractApproval[]>(`${this.base}/api/contract-approvals/pending`)); }
  getApprovalHistory() { return firstValueFrom(this.http.get<ContractApproval[]>(`${this.base}/api/contract-approvals/history`)); }
  approveContract(contractId: string, notes: string | null, decidedByName: string, signatureType: string | null, signatureName: string | null, signatureData: string | null) { return firstValueFrom(this.http.post(`${this.base}/api/contract-approvals/${contractId}/approve`, { notes, decidedByName, signatureType, signatureName, signatureData })); }
  rejectContract(contractId: string, notes: string | null, decidedByName: string, signatureType: string | null, signatureName: string | null, signatureData: string | null) { return firstValueFrom(this.http.post(`${this.base}/api/contract-approvals/${contractId}/reject`, { notes, decidedByName, signatureType, signatureName, signatureData })); }

  getAllTemplates() { return firstValueFrom(this.http.get<ContractTemplate[]>(`${this.base}/api/contract-templates`)); }
  getTemplateById(id: string) { return firstValueFrom(this.http.get<ContractTemplate>(`${this.base}/api/contract-templates/${id}`)); }
  createTemplate(r: CreateContractTemplateRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/contract-templates`, r)); }
  updateTemplate(id: string, r: CreateContractTemplateRequest) { return firstValueFrom(this.http.put(`${this.base}/api/contract-templates/${id}`, r)); }
  deleteTemplate(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/contract-templates/${id}`)); }

  // Amendments
  getAmendments(id: string) { return firstValueFrom(this.http.get<ContractAmendment[]>(`${this.base}/api/contracts/${id}/amendments`)); }
  amendContract(id: string, r: AmendContractRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/contracts/${id}/amend`, r)); }

  // Clause library
  getClauses() { return firstValueFrom(this.http.get<ContractClause[]>(`${this.base}/api/contracts/clauses`)); }
  createClause(r: SaveClauseRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/contracts/clauses`, r)); }
  updateClause(id: string, r: SaveClauseRequest) { return firstValueFrom(this.http.put(`${this.base}/api/contracts/clauses/${id}`, r)); }
  deleteClause(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/contracts/clauses/${id}`)); }

  // Bulk generation
  bulkCreate(r: BulkCreateContractsRequest) { return firstValueFrom(this.http.post<{ count: number; ids: string[] }>(`${this.base}/api/contracts/bulk`, r)); }

  // Integration
  createFromSalesOrder(orderId: string) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/contracts/from-sales-order/${orderId}`, {})); }
  createFromEmployee(employeeId: string) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/contracts/from-employee/${employeeId}`, {})); }
}
