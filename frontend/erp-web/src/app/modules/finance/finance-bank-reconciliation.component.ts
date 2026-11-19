import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { FinanceService, BankAccount, BankStatementLine, CreateBankAccountRequest, AddStatementLineRequest } from './finance.service';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InputComponent } from '../../shared/components/input.component';
import type { BadgeTone } from '../../shared/components/badge.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-finance-bank-reconciliation',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, CurrencyPipe, StatCardComponent, BadgeComponent, ButtonComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, InputComponent, OrgCurrencyPipe],
  templateUrl: './finance-bank-reconciliation.component.html',
})
export class FinanceBankReconciliationComponent implements OnInit {
  private readonly svc = inject(FinanceService);

  accounts = signal<BankAccount[]>([]);
  selectedAccount = signal<BankAccount | null>(null);
  lines = signal<BankStatementLine[]>([]);
  loading = signal(true);
  loadingLines = signal(false);
  showAccountModal = signal(false);
  showLineModal = signal(false);
  saving = signal(false);
  actingId = signal<string | null>(null);
  error = signal<string | null>(null);

  accountForm = { accountName: '', accountNumber: '', bankName: '', openingBalance: 0 };
  lineForm = { transactionDate: '', description: '', amount: 0, reference: '' };

  reconciledCount = computed(() => this.lines().filter(l => l.isReconciled).length);
  unreconciledCount = computed(() => this.lines().filter(l => !l.isReconciled).length);
  unreconciledBalance = computed(() => this.lines().filter(l => !l.isReconciled).reduce((s, l) => s + l.amount, 0));

  async ngOnInit() {
    this.accounts.set(await this.svc.getBankAccounts());
    this.loading.set(false);
  }

  async selectAccount(acc: BankAccount) {
    this.selectedAccount.set(acc);
    this.loadingLines.set(true);
    try { this.lines.set(await this.svc.getStatementLines(acc.id)); }
    finally { this.loadingLines.set(false); }
  }

  openAccountModal() {
    this.accountForm = { accountName: '', accountNumber: '', bankName: '', openingBalance: 0 };
    this.error.set(null);
    this.showAccountModal.set(true);
  }

  async saveAccount() {
    if (!this.accountForm.accountName || !this.accountForm.accountNumber || !this.accountForm.bankName) {
      this.error.set('All account fields are required.');
      return;
    }
    this.saving.set(true);
    try {
      const r: CreateBankAccountRequest = { accountName: this.accountForm.accountName, accountNumber: this.accountForm.accountNumber, bankName: this.accountForm.bankName, openingBalance: this.accountForm.openingBalance };
      await this.svc.createBankAccount(r);
      this.accounts.set(await this.svc.getBankAccounts());
      this.showAccountModal.set(false);
    } catch { this.error.set('Failed to create bank account.'); }
    finally { this.saving.set(false); }
  }

  openLineModal() {
    this.lineForm = { transactionDate: new Date().toISOString().slice(0, 10), description: '', amount: 0, reference: '' };
    this.error.set(null);
    this.showLineModal.set(true);
  }

  async saveLine() {
    const acc = this.selectedAccount();
    if (!acc || !this.lineForm.description || this.lineForm.amount === 0) {
      this.error.set('Description and non-zero amount are required.');
      return;
    }
    this.saving.set(true);
    try {
      const r: AddStatementLineRequest = { transactionDate: this.lineForm.transactionDate, description: this.lineForm.description, amount: this.lineForm.amount, reference: this.lineForm.reference || null };
      await this.svc.addStatementLine(acc.id, r);
      this.lines.set(await this.svc.getStatementLines(acc.id));
      this.showLineModal.set(false);
    } catch { this.error.set('Failed to add statement line.'); }
    finally { this.saving.set(false); }
  }

  autoMatching = signal(false);
  autoMatchResult = signal<string | null>(null);

  async autoMatch() {
    const acc = this.selectedAccount();
    if (!acc) return;
    this.autoMatching.set(true);
    this.autoMatchResult.set(null);
    try {
      const result = await this.svc.autoMatchStatementLines(acc.id);
      this.autoMatchResult.set(`Auto-matched ${result.matched} line(s).`);
      this.lines.set(await this.svc.getStatementLines(acc.id));
    } catch { this.autoMatchResult.set('Auto-match failed.'); }
    finally { this.autoMatching.set(false); }
  }

  async toggleReconcile(line: BankStatementLine) {
    this.actingId.set(line.id);
    try {
      if (line.isReconciled) await this.svc.unreconcileLine(line.id);
      else await this.svc.reconcileLine(line.id);
      const acc = this.selectedAccount();
      if (acc) this.lines.set(await this.svc.getStatementLines(acc.id));
    } finally { this.actingId.set(null); }
  }

  lineTone(line: BankStatementLine): BadgeTone { return line.isReconciled ? 'success' : 'neutral'; }
}
