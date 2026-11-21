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
  approvalStatus: string;
  approvalRejectionReason: string | null;
  totalDebit: number;
  totalCredit: number;
  createdAt: string;
  lines: JournalEntryLineDto[];
}

export interface FinancialPeriodDto {
  id: string;
  year: number;
  month: number;
  isClosed: boolean;
  closedAt: string | null;
  closedBy: string | null;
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

export interface BudgetSummaryDto {
  id: string;
  name: string;
  year: number;
  createdAt: string;
  lineCount: number;
  totalBudget: number;
}

export interface BudgetLineDto {
  id: string;
  accountId: string;
  accountCode: string;
  accountName: string;
  accountType: string;
  month: number;
  amount: number;
}

export interface BudgetDetailDto {
  id: string;
  name: string;
  year: number;
  createdAt: string;
  lines: BudgetLineDto[];
}

export interface BudgetVarianceLineDto {
  accountId: string;
  accountCode: string;
  accountName: string;
  accountType: string;
  month: number;
  budgeted: number;
  actual: number;
  variance: number;
}

export interface BudgetVarianceDto {
  budgetId: string;
  budgetName: string;
  year: number;
  lines: BudgetVarianceLineDto[];
}

export interface UpsertBudgetLineRequest {
  accountId: string;
  accountCode: string;
  accountName: string;
  accountType: string;
  month: number;
  amount: number;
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

  getBudgets(): Promise<BudgetSummaryDto[]> { return firstValueFrom(this.http.get<BudgetSummaryDto[]>(`${this.base}/budgets`)); }
  createBudget(r: { name: string; year: number }): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/budgets`, r)); }
  getBudget(id: string): Promise<BudgetDetailDto> { return firstValueFrom(this.http.get<BudgetDetailDto>(`${this.base}/budgets/${id}`)); }
  upsertBudgetLines(id: string, lines: UpsertBudgetLineRequest[]): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/budgets/${id}/lines`, lines)); }
  getBudgetVariance(id: string): Promise<BudgetVarianceDto> { return firstValueFrom(this.http.get<BudgetVarianceDto>(`${this.base}/budgets/${id}/variance`)); }

  getBankAccounts(): Promise<BankAccount[]> { return firstValueFrom(this.http.get<BankAccount[]>(`${this.base}/bank-accounts`)); }
  createBankAccount(r: CreateBankAccountRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/bank-accounts`, r)); }
  getStatementLines(bankAccountId: string): Promise<BankStatementLine[]> { return firstValueFrom(this.http.get<BankStatementLine[]>(`${this.base}/bank-accounts/${bankAccountId}/lines`)); }
  addStatementLine(bankAccountId: string, r: AddStatementLineRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/bank-accounts/${bankAccountId}/lines`, r)); }
  reconcileLine(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/bank-lines/${id}/reconcile`, {})); }
  unreconcileLine(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/bank-lines/${id}/unreconcile`, {})); }

  getExpenseClaims(): Promise<ExpenseClaimDto[]> { return firstValueFrom(this.http.get<ExpenseClaimDto[]>(`${this.base}/expense-claims`)); }
  createExpenseClaim(r: CreateExpenseClaimRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/expense-claims`, r)); }
  submitExpenseClaim(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/expense-claims/${id}/submit`, {})); }
  approveExpenseClaim(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/expense-claims/${id}/approve`, {})); }
  rejectExpenseClaim(id: string, reason: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/expense-claims/${id}/reject`, { reason })); }
  reimburseExpenseClaim(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/expense-claims/${id}/reimburse`, {})); }

  getGstReturns(): Promise<GstReturnDto[]> { return firstValueFrom(this.http.get<GstReturnDto[]>(`${this.base}/gst-returns`)); }
  draftGstReturn(r: DraftGstReturnRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/gst-returns`, r)); }
  fileGstReturn(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/gst-returns/${id}/file`, {})); }

  getRecurringTemplates(): Promise<RecurringTemplateSummaryDto[]> { return firstValueFrom(this.http.get<RecurringTemplateSummaryDto[]>(`${this.base}/recurring-templates`)); }
  getRecurringTemplate(id: string): Promise<RecurringTemplateDetailDto> { return firstValueFrom(this.http.get<RecurringTemplateDetailDto>(`${this.base}/recurring-templates/${id}`)); }
  createRecurringTemplate(r: CreateRecurringTemplateRequest): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/recurring-templates`, r)); }
  updateRecurringTemplate(id: string, r: UpdateRecurringTemplateRequest): Promise<void> { return firstValueFrom(this.http.put<void>(`${this.base}/recurring-templates/${id}`, r)); }
  deleteRecurringTemplate(id: string): Promise<void> { return firstValueFrom(this.http.delete<void>(`${this.base}/recurring-templates/${id}`)); }
  toggleRecurringTemplate(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/recurring-templates/${id}/toggle`, {})); }

  uploadExpenseAttachment(id: string, file: File): Promise<void> {
    const fd = new FormData(); fd.append('file', file);
    return firstValueFrom(this.http.post<void>(`${this.base}/expense-claims/${id}/attachment`, fd));
  }
  downloadExpenseAttachment(id: string): Promise<Blob> { return firstValueFrom(this.http.get(`${this.base}/expense-claims/${id}/attachment`, { responseType: 'blob' })); }

  getFinancialPeriods(): Promise<FinancialPeriodDto[]> { return firstValueFrom(this.http.get<FinancialPeriodDto[]>(`${this.base}/periods`)); }
  generatePeriods(year: number): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/periods/generate`, { year })); }
  closeFinancialPeriod(year: number, month: number): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/periods/close`, { year, month })); }
  reopenFinancialPeriod(year: number, month: number): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/periods/reopen`, { year, month })); }

  approveJournalEntry(id: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/journal-entries/${id}/approve`, {})); }
  rejectJournalEntry(id: string, reason: string): Promise<void> { return firstValueFrom(this.http.post<void>(`${this.base}/journal-entries/${id}/reject`, { reason })); }

  autoMatchStatementLines(bankAccountId: string): Promise<{ matched: number }> { return firstValueFrom(this.http.post<{ matched: number }>(`${this.base}/bank-accounts/${bankAccountId}/auto-match`, {})); }

  createRevaluationJournal(fromCurrency: string, newRate: number, description: string): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/journal-entries/revalue`, { fromCurrency, newRate, description })); }

  postAssetDepreciationJournal(assetId: string, assetName: string, amount: number, periodDate: string): Promise<{ id: string }> { return firstValueFrom(this.http.post<{ id: string }>(`${this.base}/depreciation-journal`, { assetId, assetName, amount, periodDate })); }
}

export interface BankAccount { id: string; accountName: string; accountNumber: string; bankName: string; openingBalance: number; createdAt: string; }
export interface CreateBankAccountRequest { accountName: string; accountNumber: string; bankName: string; openingBalance: number; }
export interface BankStatementLine { id: string; bankAccountId: string; transactionDate: string; description: string; amount: number; isReconciled: boolean; reference: string | null; createdAt: string; }
export interface AddStatementLineRequest { transactionDate: string; description: string; amount: number; reference: string | null; }

export interface ExpenseClaimLineDto { id: string; category: string; description: string; amount: number; expenseDate: string; }
export interface ExpenseClaimDto { id: string; claimNumber: string; employeeName: string; department: string; submittedAt: string; totalAmount: number; status: string; notes: string | null; rejectionReason: string | null; attachmentFileName: string | null; createdAt: string; lines: ExpenseClaimLineDto[]; }
export interface CreateExpenseLineRequest { category: string; description: string; amount: number; expenseDate: string; }
export interface CreateExpenseClaimRequest { employeeName: string; department: string; notes: string | null; lines: CreateExpenseLineRequest[]; }

export interface GstReturnDto { id: string; returnNumber: string; year: number; month: number; outputTax: number; inputTax: number; netTax: number; status: string; filedAt: string | null; createdAt: string; }
export interface DraftGstReturnRequest { year: number; month: number; outputTax: number; inputTax: number; netTax: number; }

export interface RecurringTemplateLineDto { id: string; accountId: string; accountCode: string; accountName: string; description: string | null; debit: number; credit: number; }
export interface RecurringTemplateSummaryDto { id: string; name: string; description: string | null; frequency: string; dayOfPeriod: number; isActive: boolean; lastPostedAt: string | null; nextRunDate: string | null; lineCount: number; createdAt: string; }
export interface RecurringTemplateDetailDto { id: string; name: string; description: string | null; frequency: string; dayOfPeriod: number; isActive: boolean; lastPostedAt: string | null; nextRunDate: string | null; createdAt: string; lines: RecurringTemplateLineDto[]; }
export interface RecurringTemplateLineRequest { accountId: string; accountCode: string; accountName: string; description: string | null; debit: number; credit: number; }
export interface CreateRecurringTemplateRequest { name: string; description: string | null; frequency: string; dayOfPeriod: number; lines: RecurringTemplateLineRequest[]; }
export interface UpdateRecurringTemplateRequest { name: string; description: string | null; frequency: string; dayOfPeriod: number; lines: RecurringTemplateLineRequest[]; }
