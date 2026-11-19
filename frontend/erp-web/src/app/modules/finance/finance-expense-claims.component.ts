import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { FinanceService, ExpenseClaimDto, CreateExpenseClaimRequest, CreateExpenseLineRequest } from './finance.service';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InputComponent } from '../../shared/components/input.component';
import type { BadgeTone } from '../../shared/components/badge.component';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

@Component({
  selector: 'app-finance-expense-claims',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, CurrencyPipe, StatCardComponent, TableToolbarComponent, BadgeComponent, ButtonComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, InputComponent, OrgCurrencyPipe],
  templateUrl: './finance-expense-claims.component.html',
})
export class FinanceExpenseClaimsComponent implements OnInit {
  private readonly svc = inject(FinanceService);

  claims = signal<ExpenseClaimDto[]>([]);
  loading = signal(true);
  search = signal('');
  showModal = signal(false);
  showDetail = signal(false);
  selected = signal<ExpenseClaimDto | null>(null);
  saving = signal(false);
  actingId = signal<string | null>(null);
  error = signal<string | null>(null);
  rejectId = signal<string | null>(null);
  rejectReason = signal('');

  form = { employeeName: '', department: '', notes: '' };
  lines: { category: string; description: string; amount: number; expenseDate: string }[] = [];

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.claims().filter(c =>
      c.claimNumber.toLowerCase().includes(q) ||
      c.employeeName.toLowerCase().includes(q) ||
      c.department.toLowerCase().includes(q));
  });

  draftCount = computed(() => this.claims().filter(c => c.status === 'Draft').length);
  submittedCount = computed(() => this.claims().filter(c => c.status === 'Submitted').length);
  approvedCount = computed(() => this.claims().filter(c => c.status === 'Approved').length);
  totalAmount = computed(() => this.claims().reduce((s, c) => s + c.totalAmount, 0));

  async ngOnInit() { await this.load(); this.loading.set(false); }
  private async load() { this.claims.set(await this.svc.getExpenseClaims()); }

  openModal() {
    this.form = { employeeName: '', department: '', notes: '' };
    this.lines = [{ category: '', description: '', amount: 0, expenseDate: new Date().toISOString().slice(0, 10) }];
    this.error.set(null);
    this.showModal.set(true);
  }

  addLine() { this.lines.push({ category: '', description: '', amount: 0, expenseDate: new Date().toISOString().slice(0, 10) }); }
  removeLine(i: number) { if (this.lines.length > 1) this.lines.splice(i, 1); }

  async save() {
    if (!this.form.employeeName || !this.form.department || this.lines.some(l => !l.category || l.amount <= 0)) {
      this.error.set('Employee name, department, and at least one valid line are required.');
      return;
    }
    this.saving.set(true);
    try {
      const r: CreateExpenseClaimRequest = { employeeName: this.form.employeeName, department: this.form.department, notes: this.form.notes || null, lines: this.lines.map(l => ({ category: l.category, description: l.description, amount: l.amount, expenseDate: l.expenseDate } as CreateExpenseLineRequest)) };
      await this.svc.createExpenseClaim(r);
      await this.load();
      this.showModal.set(false);
    } catch { this.error.set('Failed to create expense claim.'); }
    finally { this.saving.set(false); }
  }

  viewDetail(claim: ExpenseClaimDto) { this.selected.set(claim); this.showDetail.set(true); }

  async submit(id: string) { this.actingId.set(id); try { await this.svc.submitExpenseClaim(id); await this.load(); if (this.selected()?.id === id) { this.selected.set(this.claims().find(c => c.id === id) ?? null); } } finally { this.actingId.set(null); } }
  async approve(id: string) { this.actingId.set(id); try { await this.svc.approveExpenseClaim(id); await this.load(); if (this.selected()?.id === id) { this.selected.set(this.claims().find(c => c.id === id) ?? null); } } finally { this.actingId.set(null); } }
  async reimburse(id: string) { this.actingId.set(id); try { await this.svc.reimburseExpenseClaim(id); await this.load(); if (this.selected()?.id === id) { this.selected.set(this.claims().find(c => c.id === id) ?? null); } } finally { this.actingId.set(null); } }

  startReject(id: string) { this.rejectId.set(id); this.rejectReason.set(''); }
  async confirmReject() {
    const id = this.rejectId();
    if (!id || !this.rejectReason()) return;
    this.actingId.set(id);
    try { await this.svc.rejectExpenseClaim(id, this.rejectReason()); await this.load(); this.rejectId.set(null); }
    finally { this.actingId.set(null); }
  }

  uploadingId = signal<string | null>(null);
  uploadError = signal<string | null>(null);

  async uploadAttachment(claim: ExpenseClaimDto, event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    this.uploadingId.set(claim.id);
    this.uploadError.set(null);
    try {
      await this.svc.uploadExpenseAttachment(claim.id, file);
      await this.load();
      if (this.selected()?.id === claim.id) this.selected.set(this.claims().find(c => c.id === claim.id) ?? null);
    } catch { this.uploadError.set('Failed to upload attachment.'); }
    finally { this.uploadingId.set(null); input.value = ''; }
  }

  async downloadAttachment(claim: ExpenseClaimDto) {
    try {
      const blob = await this.svc.downloadExpenseAttachment(claim.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = claim.attachmentFileName ?? 'attachment';
      a.click(); URL.revokeObjectURL(url);
    } catch { this.uploadError.set('Failed to download attachment.'); }
  }

  tone(status: string): BadgeTone {
    const map: Record<string, BadgeTone> = { Draft: 'neutral', Submitted: 'primary', Approved: 'success', Rejected: 'danger', Reimbursed: 'warning' };
    return map[status] ?? 'neutral';
  }
}
