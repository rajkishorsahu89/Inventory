import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { ReimbursementClaim, ReimbursementClaimService, ReimbursementPolicy, ReimbursementReceipt } from './reimbursement-claim.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

const CATEGORY_LABELS: Record<string, string> = {
  Travel: 'Travel',
  Medical: 'Medical',
  Food: 'Food',
  Internet: 'Internet',
  MobileBill: 'Mobile Bill',
  Other: 'Other',
};

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Paid: 'neutral',
};

type StatusFilter = 'All' | 'Pending' | 'Approved' | 'Rejected' | 'Paid';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-reimbursements',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent, StatCardComponent, TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './reimbursements.component.html',
})
export class ReimbursementsComponent implements OnInit {
  private readonly claimService = inject(ReimbursementClaimService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  claims = signal<ReimbursementClaim[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);

  pendingClaimsCount = computed(() => this.claims().filter((c) => c.status === 'Pending').length);
  approvedClaimsCount = computed(() => this.claims().filter((c) => c.status === 'Approved').length);
  totalPendingAmount = computed(() =>
    this.claims().filter((c) => c.status === 'Pending').reduce((s, c) => s + c.amount, 0),
  );

  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  expandedClaimId = signal<string | null>(null);
  receiptsByClaim = signal<Record<string, ReimbursementReceipt[]>>({});
  downloadingReceiptId = signal<string | null>(null);

  readonly categoryLabels = CATEGORY_LABELS;
  showPolicy = signal(false);
  policies = signal<ReimbursementPolicy[]>([]);
  policyDraft: Record<string, { autoApproveLimit: number; receiptRequiredAbove: number }> = {};
  savingPolicyCategory = signal<string | null>(null);

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Pending', label: 'Pending' },
    { value: 'Approved', label: 'Approved' },
    { value: 'Rejected', label: 'Rejected' },
    { value: 'Paid', label: 'Paid' },
  ];

  filteredClaims = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.claims().filter((c) => {
      if (status !== 'All' && c.status !== status) return false;
      if (!term) return true;
      const haystack = `${this.employeeName(c.employeeId)} ${c.description} ${c.category}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  sort = signal<SortState | null>({ key: 'claimDate', direction: 'desc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  sortedClaims = computed(() => {
    const state = this.sort();
    const list = [...this.filteredClaims()];
    if (!state) return list;

    const direction = state.direction === 'asc' ? 1 : -1;
    return list.sort((a, b) => {
      const left = this.sortValue(a, state.key);
      const right = this.sortValue(b, state.key);
      if (left < right) return -1 * direction;
      if (left > right) return 1 * direction;
      return 0;
    });
  });

  pagedClaims = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedClaims().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredClaims();
      this.page.set(1);
    });
  }

  private sortValue(claim: ReimbursementClaim, key: string): string | number {
    switch (key) {
      case 'employee':
        return this.employeeName(claim.employeeId).toLowerCase();
      case 'category':
        return claim.category;
      case 'amount':
        return claim.amount;
      case 'claimDate':
        return claim.claimDate;
      case 'status':
        return claim.status;
      default:
        return '';
    }
  }

  onSort(state: SortState): void {
    this.sort.set(state);
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [claims, employees, policies] = await Promise.all([
        this.claimService.getAll(),
        this.employeeService.getAll(),
        this.claimService.getPolicies(),
      ]);
      this.claims.set(claims);
      this.employees.set(employees);
      this.policies.set(policies);
      for (const policy of policies) {
        this.policyDraft[policy.category] = {
          autoApproveLimit: policy.autoApproveLimit,
          receiptRequiredAbove: policy.receiptRequiredAbove,
        };
      }
    } finally {
      this.loading.set(false);
    }
  }

  async savePolicy(policy: ReimbursementPolicy): Promise<void> {
    const draft = this.policyDraft[policy.category] ?? { autoApproveLimit: 0, receiptRequiredAbove: 0 };
    const autoApproveLimit = Number(draft.autoApproveLimit ?? 0);
    const receiptRequiredAbove = Number(draft.receiptRequiredAbove ?? 0);
    this.savingPolicyCategory.set(policy.category);
    try {
      await this.claimService.setPolicy(policy.category, autoApproveLimit, receiptRequiredAbove);
      this.policies.update((list) =>
        list.map((p) => (p.category === policy.category ? { ...p, autoApproveLimit, receiptRequiredAbove } : p)),
      );
      this.toast.success(`${this.categoryLabels[policy.category] ?? policy.category} policy updated.`);
    } catch {
      this.toast.error('Could not update this policy.');
    } finally {
      this.savingPolicyCategory.set(null);
    }
  }

  // A claim needs a receipt before it can be approved once its amount exceeds
  // the category's ReceiptRequiredAbove threshold — mirrors
  // ReimbursementPolicy.RequiresReceiptFor on the backend, which is the actual
  // enforcement; this just lets the UI warn/disable before the call fails.
  receiptRequired(claim: ReimbursementClaim): boolean {
    const policy = this.policies().find((p) => p.category === claim.category);
    return !!policy && policy.receiptRequiredAbove > 0 && claim.amount > policy.receiptRequiredAbove;
  }

  missingRequiredReceipt(claim: ReimbursementClaim): boolean {
    return this.receiptRequired(claim) && claim.receiptCount === 0;
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  async approve(claim: ReimbursementClaim): Promise<void> {
    this.actingId.set(claim.id);
    try {
      await this.claimService.approve(claim.id);
      this.toast.success(`Approved ${this.employeeName(claim.employeeId)}'s claim.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not approve this claim.');
    } finally {
      this.actingId.set(null);
    }
  }

  async reject(claim: ReimbursementClaim): Promise<void> {
    this.actingId.set(claim.id);
    try {
      await this.claimService.reject(claim.id);
      this.toast.info(`Rejected ${this.employeeName(claim.employeeId)}'s claim.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not reject this claim.');
    } finally {
      this.actingId.set(null);
    }
  }

  receiptsFor(claim: ReimbursementClaim): ReimbursementReceipt[] {
    return this.receiptsByClaim()[claim.id] ?? [];
  }

  async toggleReceipts(claim: ReimbursementClaim): Promise<void> {
    if (this.expandedClaimId() === claim.id) {
      this.expandedClaimId.set(null);
      return;
    }

    this.expandedClaimId.set(claim.id);
    if (!this.receiptsByClaim()[claim.id]) {
      try {
        const receipts = await this.claimService.getReceipts(claim.id);
        this.receiptsByClaim.update((byClaim) => ({ ...byClaim, [claim.id]: receipts }));
      } catch {
        this.toast.error('Could not load receipts for this claim.');
      }
    }
  }

  async downloadReceipt(claim: ReimbursementClaim, receipt: ReimbursementReceipt): Promise<void> {
    this.downloadingReceiptId.set(receipt.id);
    try {
      await this.claimService.downloadReceipt(claim.id, receipt);
    } catch {
      this.toast.error('Could not download this receipt.');
    } finally {
      this.downloadingReceiptId.set(null);
    }
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }
}
