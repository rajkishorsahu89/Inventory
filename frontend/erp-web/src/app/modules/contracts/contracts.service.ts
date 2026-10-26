import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface ContractLine { id: string; description: string; qty: number; unitPrice: number; amount: number; }
export interface Contract {
  id: string; contractNumber: string; title: string;
  partyType: string; partyId: string | null; partyName: string;
  contractType: string; startDate: string; endDate: string | null;
  value: number; status: string; renewalAlertDays: number;
  notes: string | null; createdAt: string; lines: ContractLine[];
}
export interface ContractSummary {
  id: string; contractNumber: string; title: string;
  partyType: string; partyName: string; contractType: string;
  startDate: string; endDate: string | null; value: number;
  status: string; createdAt: string;
}
export interface ContractLineRequest { description: string; qty: number; unitPrice: number; }
export interface CreateContractRequest {
  title: string; partyType: string; partyId: string | null; partyName: string;
  contractType: string; startDate: string; endDate: string | null;
  value: number; renewalAlertDays: number; notes: string | null;
  lines: ContractLineRequest[];
}

@Injectable({ providedIn: 'root' })
export class ContractsService {
  private http = inject(HttpClient);
  private base = API_BASE_URL;

  getAll() { return firstValueFrom(this.http.get<ContractSummary[]>(`${this.base}/api/contracts`)); }
  getById(id: string) { return firstValueFrom(this.http.get<Contract>(`${this.base}/api/contracts/${id}`)); }
  create(r: CreateContractRequest) { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/api/contracts`, r)); }
  update(id: string, r: CreateContractRequest) { return firstValueFrom(this.http.put(`${this.base}/api/contracts/${id}`, r)); }
  sign(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/contracts/${id}/sign`, {})); }
  terminate(id: string) { return firstValueFrom(this.http.post(`${this.base}/api/contracts/${id}/terminate`, {})); }
  delete(id: string) { return firstValueFrom(this.http.delete(`${this.base}/api/contracts/${id}`)); }
  getRenewalDue(days = 30) { return firstValueFrom(this.http.get<ContractSummary[]>(`${this.base}/api/contracts/renewal-due?withinDays=${days}`)); }
}
