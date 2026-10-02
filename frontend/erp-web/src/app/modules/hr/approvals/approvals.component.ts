import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { LeaveAdminService, LeaveRequestAdmin } from '../leave/leave-admin.service';
import { SalaryRevisionRequest, SalaryStructureService } from '../../payroll/salary-structures/salary-structure.service';
import { ReimbursementClaim, ReimbursementClaimService } from '../../payroll/reimbursements/reimbursement-claim.service';

type Tab = 'leave' | 'revisions' | 'reimbursements';

const REIMBURSEMENT_CATEGORY_LABELS: Record<string, string> = {
  Travel: 'Travel',
  Medical: 'Medical',
  Food: 'Food',
  Internet: 'Internet',
  MobileBill: 'Mobile Bill',
  Other: 'Other',
};

@Component({
  selector: 'app-approvals',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, DecimalPipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './approvals.component.html',
})
export class ApprovalsComponent implements OnInit {
  private readonly leaveService = inject(LeaveAdminService);
  private readonly salaryService = inject(SalaryStructureService);
  private readonly employeeService = inject(EmployeeService);
  private readonly reimbursementService = inject(ReimbursementClaimService);
  private readonly toast = inject(ToastService);

  activeTab = signal<Tab>('leave');
  loading = signal(true);
  actingId = signal<string | null>(null);

  leave = signal<LeaveRequestAdmin[]>([]);
  revisions = signal<SalaryRevisionRequest[]>([]);
  employees = signal<Employee[]>([]);
  reimbursements = signal<ReimbursementClaim[]>([]);

  pendingLeave = computed(() => this.leave().filter(r => r.status === 'Pending'));
  pendingRevisions = computed(() => this.revisions().filter(r => r.status === 'Pending'));
  pendingReimbursements = computed(() => this.reimbursements());

  readonly categoryLabels = REIMBURSEMENT_CATEGORY_LABELS;

  showRejectModal = signal(false);
  rejectingRevisionId = signal<string | null>(null);
  rejectionReason = signal('');
  rejecting = signal(false);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [leave, revisions, employees, reimbursements] = await Promise.all([
        this.leaveService.getAll(),
        this.salaryService.getPendingRevisions(),
        this.employeeService.getAll(),
        this.reimbursementService.getPending().catch(() => [] as ReimbursementClaim[]),
      ]);
      this.leave.set(leave);
      this.revisions.set(revisions);
      this.employees.set(employees);
      this.reimbursements.set(reimbursements);
    } finally {
      this.loading.set(false);
    }
  }

  setTab(tab: Tab): void { this.activeTab.set(tab); }

  employeeName(id: string): string {
    const e = this.employees().find(e => e.id === id);
    return e ? `${e.firstName} ${e.lastName}` : '—';
  }

  leaveDays(r: LeaveRequestAdmin): number {
    const a = new Date(r.startDate), b = new Date(r.endDate);
    return Math.round((b.getTime() - a.getTime()) / 86400000) + 1;
  }

  async approveLeave(req: LeaveRequestAdmin): Promise<void> {
    this.actingId.set(req.id);
    try {
      await this.leaveService.approve(req.id);
      await this.refresh();
      this.toast.success(`Leave approved for ${req.employeeName}.`);
    } catch {
      this.toast.error('Could not approve leave.');
    } finally {
      this.actingId.set(null);
    }
  }

  async rejectLeave(req: LeaveRequestAdmin): Promise<void> {
    this.actingId.set(req.id);
    try {
      await this.leaveService.reject(req.id);
      await this.refresh();
      this.toast.info(`Leave rejected for ${req.employeeName}.`);
    } catch {
      this.toast.error('Could not reject leave.');
    } finally {
      this.actingId.set(null);
    }
  }

  async approveRevision(rev: SalaryRevisionRequest): Promise<void> {
    this.actingId.set(rev.id);
    try {
      await this.salaryService.approveRevision(rev.id);
      await this.refresh();
      this.toast.success(`Salary revision approved for ${this.employeeName(rev.employeeId)}.`);
    } catch {
      this.toast.error('Could not approve revision.');
    } finally {
      this.actingId.set(null);
    }
  }

  openRejectRevisionModal(rev: SalaryRevisionRequest): void {
    this.rejectingRevisionId.set(rev.id);
    this.rejectionReason.set('');
    this.showRejectModal.set(true);
  }
  closeRejectModal(): void { this.showRejectModal.set(false); }

  async rejectRevision(): Promise<void> {
    const id = this.rejectingRevisionId();
    if (!id) return;
    this.rejecting.set(true);
    try {
      await this.salaryService.rejectRevision(id, this.rejectionReason().trim());
      this.showRejectModal.set(false);
      await this.refresh();
      this.toast.info('Salary revision rejected.');
    } catch {
      this.toast.error('Could not reject revision.');
    } finally {
      this.rejecting.set(false);
    }
  }

  async approveClaim(claim: ReimbursementClaim): Promise<void> {
    this.actingId.set(claim.id);
    try {
      await this.reimbursementService.approve(claim.id);
      this.reimbursements.update((list) => list.filter((c) => c.id !== claim.id));
      this.toast.success(`Reimbursement claim approved for ${this.employeeName(claim.employeeId)}.`);
    } catch {
      this.toast.error('Could not approve this claim.');
    } finally {
      this.actingId.set(null);
    }
  }

  async rejectClaim(claim: ReimbursementClaim): Promise<void> {
    this.actingId.set(claim.id);
    try {
      await this.reimbursementService.reject(claim.id);
      this.reimbursements.update((list) => list.filter((c) => c.id !== claim.id));
      this.toast.info(`Reimbursement claim rejected for ${this.employeeName(claim.employeeId)}.`);
    } catch {
      this.toast.error('Could not reject this claim.');
    } finally {
      this.actingId.set(null);
    }
  }

  categoryLabel(category: string): string {
    return this.categoryLabels[category] ?? category;
  }
}
