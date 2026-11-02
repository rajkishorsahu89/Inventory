import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { SalaryRevisionRequest, SalaryStructureService } from '../salary-structures/salary-structure.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

const REVISION_STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
};

@Component({
  selector: 'app-salary-revisions',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
    TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './salary-revisions.component.html',
})
export class SalaryRevisionsComponent implements OnInit {
  private readonly salaryStructureService = inject(SalaryStructureService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Payroll' }];

  revisions = signal<SalaryRevisionRequest[]>([]);
  allRevisions = signal<SalaryRevisionRequest[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);

  activeTab = signal<'pending' | 'history'>('pending');

  rejectingRevision = signal<SalaryRevisionRequest | null>(null);
  rejectionReason = signal('');
  rejecting = signal(false);

  search = signal('');
  historySearch = signal('');

  filteredRevisions = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.revisions();
    return this.revisions().filter(
      (r) =>
        this.employeeName(r.employeeId).toLowerCase().includes(term) ||
        r.reason.toLowerCase().includes(term),
    );
  });

  historyRevisions = computed(() => {
    const term = this.historySearch().trim().toLowerCase();
    const decided = this.allRevisions().filter((r) => r.status !== 'Pending');
    if (!term) return decided;
    return decided.filter(
      (r) =>
        this.employeeName(r.employeeId).toLowerCase().includes(term) ||
        r.reason.toLowerCase().includes(term),
    );
  });

  totalGrossImpact = computed(() =>
    this.revisions().reduce((sum, r) => sum + (r.proposedGross - r.currentGross), 0),
  );

  avgIncreasePercent = computed(() => {
    if (this.revisions().length === 0) return 0;
    const total = this.revisions().reduce(
      (sum, r) => sum + ((r.proposedGross - r.currentGross) / (r.currentGross || 1)) * 100,
      0,
    );
    return Math.round(total / this.revisions().length);
  });

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [pending, all, employees] = await Promise.all([
        this.salaryStructureService.getPendingRevisions(),
        this.salaryStructureService.getAllRevisions(),
        this.employeeService.getAll(),
      ]);
      this.revisions.set(pending);
      this.allRevisions.set(all);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
    }
  }

  employeeName(employeeId: string): string {
    const emp = this.employees().find((e) => e.id === employeeId);
    return emp ? `${emp.firstName} ${emp.lastName}` : 'Unknown employee';
  }

  statusTone(status: string): BadgeTone {
    return REVISION_STATUS_TONES[status] ?? 'neutral';
  }

  increasePercent(revision: SalaryRevisionRequest): number {
    if (!revision.currentGross) return 0;
    return Math.round(((revision.proposedGross - revision.currentGross) / revision.currentGross) * 100);
  }

  async approve(revision: SalaryRevisionRequest): Promise<void> {
    this.actingId.set(revision.id);
    try {
      await this.salaryStructureService.approveRevision(revision.id);
      this.toast.success(`Approved salary revision for ${this.employeeName(revision.employeeId)}.`);
      const [pending, all] = await Promise.all([
        this.salaryStructureService.getPendingRevisions(),
        this.salaryStructureService.getAllRevisions(),
      ]);
      this.revisions.set(pending);
      this.allRevisions.set(all);
    } catch {
      this.toast.error('Could not approve this revision.');
    } finally {
      this.actingId.set(null);
    }
  }

  openRejectModal(revision: SalaryRevisionRequest): void {
    this.rejectingRevision.set(revision);
    this.rejectionReason.set('');
  }

  closeRejectModal(): void {
    this.rejectingRevision.set(null);
    this.rejectionReason.set('');
  }

  async confirmReject(): Promise<void> {
    const revision = this.rejectingRevision();
    if (!revision) return;
    this.rejecting.set(true);
    try {
      await this.salaryStructureService.rejectRevision(revision.id, this.rejectionReason().trim());
      this.toast.info(`Rejected salary revision for ${this.employeeName(revision.employeeId)}.`);
      const [pending, all] = await Promise.all([
        this.salaryStructureService.getPendingRevisions(),
        this.salaryStructureService.getAllRevisions(),
      ]);
      this.revisions.set(pending);
      this.allRevisions.set(all);
      this.closeRejectModal();
    } catch {
      this.toast.error('Could not reject this revision.');
    } finally {
      this.rejecting.set(false);
    }
  }
}
