import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  FinanceService,
  RecurringTemplateSummaryDto,
  RecurringTemplateDetailDto,
  RecurringTemplateLineRequest,
  AccountDto,
} from './finance.service';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import type { BadgeTone } from '../../shared/components/badge.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

interface LineForm {
  accountId: string;
  accountCode: string;
  accountName: string;
  description: string;
  debit: number;
  credit: number;
}

@Component({
  selector: 'app-finance-recurring',
  standalone: true,
  imports: [
    CommonModule, FormsModule, DatePipe,
    StatCardComponent, TableToolbarComponent, BadgeComponent, ButtonComponent,
    ModalComponent, PageHeaderComponent, SkeletonComponent, InputComponent,
    SelectComponent, EmptyStateComponent, IconComponent, OrgCurrencyPipe,
  ],
  templateUrl: './finance-recurring.component.html',
})
export class FinanceRecurringComponent implements OnInit {
  private readonly svc = inject(FinanceService);

  templates = signal<RecurringTemplateSummaryDto[]>([]);
  loading = signal(true);
  search = signal('');
  showModal = signal(false);
  editId = signal<string | null>(null);
  saving = signal(false);
  actingId = signal<string | null>(null);
  error = signal<string | null>(null);
  accounts = signal<AccountDto[]>([]);

  form = { name: '', description: '', frequency: 'Monthly', dayOfPeriod: 1 };
  lines: LineForm[] = [];

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.templates().filter(
      (t) => t.name.toLowerCase().includes(q) || (t.description ?? '').toLowerCase().includes(q),
    );
  });

  activeCount = computed(() => this.templates().filter((t) => t.isActive).length);
  inactiveCount = computed(() => this.templates().filter((t) => !t.isActive).length);

  frequencyOptions: SelectOption[] = [
    { value: 'Monthly', label: 'Monthly' },
    { value: 'Weekly', label: 'Weekly' },
  ];

  accountOptions = computed<SelectOption[]>(() =>
    this.accounts()
      .filter((a) => a.isActive)
      .map((a) => ({ value: a.id, label: `${a.accountCode} – ${a.name}` })),
  );

  async ngOnInit() {
    await Promise.all([this.load(), this.loadAccounts()]);
  }

  private async load() {
    this.loading.set(true);
    try { this.templates.set(await this.svc.getRecurringTemplates()); }
    finally { this.loading.set(false); }
  }

  private async loadAccounts() {
    try { this.accounts.set(await this.svc.getAccounts()); } catch { /* non-fatal */ }
  }

  openAdd() {
    this.editId.set(null);
    this.form = { name: '', description: '', frequency: 'Monthly', dayOfPeriod: 1 };
    this.lines = [this.blankLine()];
    this.error.set(null);
    this.showModal.set(true);
  }

  async openEdit(t: RecurringTemplateSummaryDto) {
    this.actingId.set(t.id);
    try {
      const detail: RecurringTemplateDetailDto = await this.svc.getRecurringTemplate(t.id);
      this.editId.set(t.id);
      this.form = { name: detail.name, description: detail.description ?? '', frequency: detail.frequency, dayOfPeriod: detail.dayOfPeriod };
      this.lines = detail.lines.map((l) => ({
        accountId: l.accountId, accountCode: l.accountCode, accountName: l.accountName,
        description: l.description ?? '', debit: l.debit, credit: l.credit,
      }));
      this.error.set(null);
      this.showModal.set(true);
    } finally { this.actingId.set(null); }
  }

  closeModal() { this.showModal.set(false); }

  blankLine(): LineForm {
    return { accountId: '', accountCode: '', accountName: '', description: '', debit: 0, credit: 0 };
  }

  addLine() { this.lines.push(this.blankLine()); }

  removeLine(i: number) { this.lines.splice(i, 1); }

  pickAccount(i: number, accountId: string) {
    const acc = this.accounts().find((a) => a.id === accountId);
    if (acc) {
      this.lines[i].accountId = acc.id;
      this.lines[i].accountCode = acc.accountCode;
      this.lines[i].accountName = acc.name;
    }
  }

  linesValid(): boolean {
    const totalDebit = this.lines.reduce((s, l) => s + (l.debit || 0), 0);
    const totalCredit = this.lines.reduce((s, l) => s + (l.credit || 0), 0);
    return this.lines.length > 0 && Math.abs(totalDebit - totalCredit) < 0.01;
  }

  totalDebit = computed(() => this.lines.reduce((s, l) => s + (l.debit || 0), 0));
  totalCredit = computed(() => this.lines.reduce((s, l) => s + (l.credit || 0), 0));
  isBalanced = computed(() => Math.abs(this.totalDebit() - this.totalCredit()) < 0.01);

  async submit() {
    if (!this.form.name.trim()) { this.error.set('Name is required.'); return; }
    if (!this.linesValid()) { this.error.set('Lines must balance (total debit = total credit) and have at least one line.'); return; }
    this.saving.set(true);
    this.error.set(null);
    try {
      const payload = {
        name: this.form.name.trim(),
        description: this.form.description.trim() || null,
        frequency: this.form.frequency,
        dayOfPeriod: this.form.dayOfPeriod,
        lines: this.lines.map((l): RecurringTemplateLineRequest => ({
          accountId: l.accountId, accountCode: l.accountCode, accountName: l.accountName,
          description: l.description.trim() || null, debit: l.debit, credit: l.credit,
        })),
      };
      if (this.editId()) {
        await this.svc.updateRecurringTemplate(this.editId()!, payload);
      } else {
        await this.svc.createRecurringTemplate(payload);
      }
      this.showModal.set(false);
      await this.load();
    } catch (e: any) {
      this.error.set(e?.error?.detail ?? e?.message ?? 'Error saving template.');
    } finally { this.saving.set(false); }
  }

  async toggle$(t: RecurringTemplateSummaryDto) {
    this.actingId.set(t.id);
    try { await this.svc.toggleRecurringTemplate(t.id); await this.load(); }
    finally { this.actingId.set(null); }
  }

  async delete$(t: RecurringTemplateSummaryDto) {
    if (!confirm(`Delete template "${t.name}"? This cannot be undone.`)) return;
    this.actingId.set(t.id);
    try { await this.svc.deleteRecurringTemplate(t.id); await this.load(); }
    finally { this.actingId.set(null); }
  }

  statusTone(active: boolean): BadgeTone { return active ? 'success' : 'warning'; }

  dayLabel(t: RecurringTemplateSummaryDto): string {
    if (t.frequency === 'Weekly') {
      const days = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
      return `Every ${days[(t.dayOfPeriod - 1) % 7]}`;
    }
    const d = t.dayOfPeriod;
    const suffix = d === 1 ? 'st' : d === 2 ? 'nd' : d === 3 ? 'rd' : 'th';
    return `${d}${suffix} of month`;
  }

  dayOptions(): SelectOption[] {
    if (this.form.frequency === 'Weekly') {
      return ['Monday','Tuesday','Wednesday','Thursday','Friday','Saturday','Sunday']
        .map((d, i) => ({ value: String(i + 1), label: d }));
    }
    return Array.from({ length: 28 }, (_, i) => {
      const d = i + 1;
      const s = d === 1 ? 'st' : d === 2 ? 'nd' : d === 3 ? 'rd' : 'th';
      return { value: String(d), label: `${d}${s}` };
    });
  }
}
