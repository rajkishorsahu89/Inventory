import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent } from '../../shared/components/icon.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ToastService } from '../../core/toast/toast.service';
import { exportToCsv } from '../../shared/utils/csv-export';
import { FinanceService, JournalEntryDto, AccountDto } from './finance.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';

@Component({
  selector: 'app-finance-journal',
  standalone: true,
  imports: [FormsModule, CurrencyPipe, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent, OrgCurrencyPipe],
  templateUrl: './finance-journal.component.html',
})
export class FinanceJournalComponent implements OnInit {
  private readonly service = inject(FinanceService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  entries = signal<JournalEntryDto[]>([]);
  accounts = signal<AccountDto[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  confirmPost = signal<JournalEntryDto | null>(null);

  form = { entryDate: '', description: '', reference: '' };
  formLines: { accountId: string; accountCode: string; accountName: string; description: string; debit: number; credit: number }[] = [];

  accountOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Select account' },
    ...this.accounts().filter(a => a.isActive).map(a => ({ value: a.id, label: `${a.accountCode} · ${a.name}` })),
  ]);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.entries().filter(e =>
      !q || e.entryNumber.toLowerCase().includes(q) || e.description.toLowerCase().includes(q) || e.status.toLowerCase().includes(q)
    );
  });

  totalEntries = computed(() => this.entries().length);
  postedEntries = computed(() => this.entries().filter(e => e.status === 'Posted').length);
  draftEntries = computed(() => this.entries().filter(e => e.status === 'Draft').length);
  totalPostedAmount = computed(() =>
    this.entries().filter(e => e.status === 'Posted').reduce((s, e) => s + e.totalDebit, 0)
  );

  lineDebitTotal = computed(() => this.formLines.reduce((s, l) => s + (l.debit || 0), 0));
  lineCreditTotal = computed(() => this.formLines.reduce((s, l) => s + (l.credit || 0), 0));
  lineBalance = computed(() => Math.abs(this.lineDebitTotal() - this.lineCreditTotal()));
  isBalanced = computed(() => this.formLines.length > 0 && this.lineBalance() < 0.0001);

  async ngOnInit() {
    const [entries, accounts] = await Promise.all([
      this.service.getJournalEntries(),
      this.service.getAccounts(),
    ]);
    this.entries.set(entries);
    this.accounts.set(accounts);
    this.loading.set(false);
  }

  openCreate() {
    const today = new Date().toISOString().slice(0, 10);
    this.form = { entryDate: today, description: '', reference: '' };
    this.formLines = [
      { accountId: '', accountCode: '', accountName: '', description: '', debit: 0, credit: 0 },
      { accountId: '', accountCode: '', accountName: '', description: '', debit: 0, credit: 0 },
    ];
    this.modalError.set('');
    this.service.getAccounts().then(a => this.accounts.set(a)).catch(() => {});
    this.showModal.set(true);
  }

  addLine() {
    this.formLines.push({ accountId: '', accountCode: '', accountName: '', description: '', debit: 0, credit: 0 });
  }

  removeLine(i: number) {
    if (this.formLines.length > 1) this.formLines.splice(i, 1);
  }

  onAccountSelect(i: number) {
    const a = this.accounts().find(x => x.id === this.formLines[i].accountId);
    if (a) {
      this.formLines[i].accountCode = a.accountCode;
      this.formLines[i].accountName = a.name;
    }
  }

  async saveCreate() {
    if (!this.form.description.trim()) { this.modalError.set('Description is required.'); return; }
    if (!this.form.entryDate) { this.modalError.set('Entry date is required.'); return; }
    if (this.formLines.length === 0 || this.formLines.some(l => !l.accountId)) { this.modalError.set('All lines must have an account selected.'); return; }
    if (!this.isBalanced()) { this.modalError.set(`Entry is not balanced. Difference: ${this.lineBalance().toFixed(2)}`); return; }
    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.createJournalEntry({
        entryDate: this.form.entryDate,
        description: this.form.description,
        reference: this.form.reference || null,
        lines: this.formLines.map(l => ({
          accountId: l.accountId,
          accountCode: l.accountCode,
          accountName: l.accountName,
          description: l.description || null,
          debit: l.debit || 0,
          credit: l.credit || 0,
        })),
      });
      this.entries.set(await this.service.getJournalEntries());
      this.showModal.set(false);
    } catch (err: unknown) {
      const msg = (err as { error?: { message?: string } })?.error?.message;
      this.modalError.set(msg ?? 'Failed to create journal entry.');
    }
    this.saving.set(false);
  }

  async confirmAndPost() {
    const entry = this.confirmPost();
    if (!entry) return;
    this.confirmPost.set(null);
    this.actingId.set(entry.id);
    try {
      await this.service.postJournalEntry(entry.id);
      this.entries.set(await this.service.getJournalEntries());
      this.accounts.set(await this.service.getAccounts());
    } catch (err: unknown) {
      const msg = (err as { error?: { message?: string } })?.error?.message;
      this.toast.error(msg ?? 'Failed to post journal entry.');
    }
    this.actingId.set(null);
  }

  toggleExpand(id: string) {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }

  // ── Approval ──────────────────────────────────────────────────────────────

  rejectEntry = signal<JournalEntryDto | null>(null);
  rejectReason = signal('');

  pendingApprovalCount = computed(() => this.entries().filter(e => e.approvalStatus === 'PendingApproval').length);

  async approve(entry: JournalEntryDto) {
    this.actingId.set(entry.id);
    try {
      await this.service.approveJournalEntry(entry.id);
      this.entries.set(await this.service.getJournalEntries());
      this.accounts.set(await this.service.getAccounts());
      this.toast.success('Journal entry approved and posted.');
    } catch { this.toast.error('Failed to approve journal entry.'); }
    this.actingId.set(null);
  }

  startReject(entry: JournalEntryDto) { this.rejectEntry.set(entry); this.rejectReason.set(''); }

  async confirmReject() {
    const entry = this.rejectEntry();
    if (!entry || !this.rejectReason().trim()) return;
    this.actingId.set(entry.id);
    try {
      await this.service.rejectJournalEntry(entry.id, this.rejectReason());
      this.entries.set(await this.service.getJournalEntries());
      this.rejectEntry.set(null);
      this.toast.success('Journal entry rejected.');
    } catch { this.toast.error('Failed to reject journal entry.'); }
    this.actingId.set(null);
  }

  // ── FX Revaluation ────────────────────────────────────────────────────────

  showFxModal = signal(false);
  fxForm = { fromCurrency: '', newRate: 1, description: '' };
  fxSaving = signal(false);

  openFxModal() { this.fxForm = { fromCurrency: '', newRate: 1, description: 'FX Revaluation' }; this.showFxModal.set(true); }

  async saveFxRevaluation() {
    if (!this.fxForm.fromCurrency || this.fxForm.newRate <= 0) {
      this.toast.error('Currency and rate are required.');
      return;
    }
    this.fxSaving.set(true);
    try {
      await this.service.createRevaluationJournal(this.fxForm.fromCurrency, this.fxForm.newRate, this.fxForm.description);
      this.entries.set(await this.service.getJournalEntries());
      this.showFxModal.set(false);
      this.toast.success('FX revaluation journal created.');
    } catch { this.toast.error('Failed to create revaluation journal.'); }
    this.fxSaving.set(false);
  }

  tone(status: string): BadgeTone {
    if (status === 'Posted') return 'success';
    if (status === 'Draft') return 'neutral';
    if (status === 'PendingApproval') return 'warning';
    return 'neutral';
  }

  exportCsv(): void {
    exportToCsv('journal-entries.csv', this.filtered().map(e => ({
      'Entry #': e.entryNumber,
      Date: e.entryDate.slice(0, 10),
      Description: e.description,
      Reference: e.reference ?? '',
      Status: e.status,
      Debit: e.totalDebit,
      Credit: e.totalCredit,
    })));
  }
}
