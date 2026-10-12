import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';

export interface AccountDto {
  id: string;
  accountCode: string;
  name: string;
  type: string;
  description: string | null;
  isActive: boolean;
  balance: number;
  createdAt: string;
}

export interface JournalEntryLineDto {
  id: string;
  accountId: string;
  accountCode: string;
  accountName: string;
  description: string | null;
  debit: number;
  credit: number;
}

export interface JournalEntryDto {
  id: string;
  entryNumber: string;
  entryDate: string;
  description: string;
  reference: string | null;
  status: string;
  totalDebit: number;
  totalCredit: number;
  createdAt: string;
  lines: JournalEntryLineDto[];
}

export interface CreateAccountRequest {
  accountCode: string;
  name: string;
  type: string;
  description: string | null;
}

export interface UpdateAccountRequest {
  accountCode: string;
  name: string;
  type: string;
  description: string | null;
}

export interface CreateJournalLineRequest {
  accountId: string;
  accountCode: string;
  accountName: string;
  description: string | null;
  debit: number;
  credit: number;
}

export interface CreateJournalEntryRequest {
  entryDate: string;
  description: string;
  reference: string | null;
  lines: CreateJournalLineRequest[];
}

@Injectable({ providedIn: 'root' })
export class FinanceService {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE_URL}/api/finance`;

  getAccounts(): Promise<AccountDto[]> { return firstValueFrom(this.http.get<AccountDto[]>(`${this.base}/accounts`)); }
  createAccount(r: CreateAccountRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/accounts`, r)); }
  updateAccount(id: string, r: UpdateAccountRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/accounts/${id}`, r)); }
  toggleAccount(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/accounts/${id}/toggle`, {})); }

  getJournalEntries(): Promise<JournalEntryDto[]> { return firstValueFrom(this.http.get<JournalEntryDto[]>(`${this.base}/journal-entries`)); }
  getJournalEntry(id: string): Promise<JournalEntryDto> { return firstValueFrom(this.http.get<JournalEntryDto>(`${this.base}/journal-entries/${id}`)); }
  createJournalEntry(r: CreateJournalEntryRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/journal-entries`, r)); }
  postJournalEntry(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/journal-entries/${id}/post`, {})); }
}
