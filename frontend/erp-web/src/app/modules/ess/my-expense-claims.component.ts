import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, model, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { EssService, ReimbursementClaim } from './ess.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Paid: 'neutral',
};

const EXPENSE_CATEGORIES = [
  { value: 'Travel', label: 'Travel / Transport' },
  { value: 'Accommodation', label: 'Accommodation / Hotel' },
  { value: 'Meals', label: 'Meals & Entertainment' },
  { value: 'Internet', label: 'Internet / Communication' },
  { value: 'Stationery', label: 'Office Stationery' },
  { value: 'Software', label: 'Software / Subscriptions' },
  { value: 'Other', label: 'Other Business Expense' },
];

interface LineItem {
  category: string;
  amount: number;
  description: string;
  expenseDate: string;
}

function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

@Component({
  selector: 'app-my-expense-claims',
  standalone: true,
  imports: [DatePipe, FormsModule, BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent, OrgCurrencyPipe],
  templateUrl: './my-expense-claims.component.html',
})
export class MyExpenseClaimsComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  readonly categories = EXPENSE_CATEGORIES;

  loading = signal(true);
  saving = signal(false);
  claims = signal<ReimbursementClaim[]>([]);
  search = model('');

  showForm = signal(false);
  formError = signal('');
  reportTitle = signal('');
  lines = signal<LineItem[]>([{ category: 'Travel', amount: 0, description: '', expenseDate: todayIso() }]);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.claims().filter(
      (c) => !q || c.description.toLowerCase().includes(q) || c.category.toLowerCase().includes(q),
    );
  });

  pendingCount = computed(() => this.claims().filter((c) => c.status === 'Pending').length);
  approvedCount = computed(() => this.claims().filter((c) => c.status === 'Approved').length);
  pendingAmount = computed(() =>
    this.claims().filter((c) => c.status === 'Pending').reduce((s, c) => s + c.amount, 0),
  );

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  async ngOnInit(): Promise<void> {
    this.claims.set(await this.ess.getMyClaims());
    this.loading.set(false);
  }

  openCreate(): void {
    this.reportTitle.set('');
    this.lines.set([{ category: 'Travel', amount: 0, description: '', expenseDate: todayIso() }]);
    this.formError.set('');
    this.showForm.set(true);
  }

  addLine(): void {
    this.lines.update((ls) => [...ls, { category: 'Travel', amount: 0, description: '', expenseDate: todayIso() }]);
  }

  removeLine(i: number): void {
    this.lines.update((ls) => ls.filter((_, idx) => idx !== i));
  }

  updateLine(i: number, field: keyof LineItem, value: string | number): void {
    this.lines.update((ls) => ls.map((l, idx) => idx === i ? { ...l, [field]: value } : l));
  }

  get totalAmount(): number {
    return this.lines().reduce((s, l) => s + (l.amount || 0), 0);
  }

  async submit(): Promise<void> {
    const title = this.reportTitle().trim();
    if (!title) { this.formError.set('Report title is required.'); return; }
    if (this.lines().length === 0) { this.formError.set('Add at least one expense line.'); return; }
    if (this.lines().some((l) => !l.amount || l.amount <= 0)) { this.formError.set('All lines need a positive amount.'); return; }

    this.saving.set(true);
    this.formError.set('');
    try {
      for (const line of this.lines()) {
        await this.ess.submitClaim({
          category: line.category,
          amount: line.amount,
          claimDate: line.expenseDate,
          description: `[${title}] ${line.description}`.trim(),
        });
      }
      this.toast.success(`Expense report submitted (${this.lines().length} item${this.lines().length > 1 ? 's' : ''}).`);
      this.showForm.set(false);
      this.claims.set(await this.ess.getMyClaims());
    } catch (err) {
      const msg = err instanceof HttpErrorResponse && typeof err.error?.error === 'string' ? err.error.error : 'Could not submit expense claim.';
      this.formError.set(msg);
    } finally {
      this.saving.set(false);
    }
  }
}
