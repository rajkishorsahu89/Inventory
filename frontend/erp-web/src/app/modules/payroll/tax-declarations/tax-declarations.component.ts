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
import { financialYearDisplay } from '../tax-slabs/tax-slab.service';
import { EmployeeTaxDeclaration, TaxDeclarationService } from './tax-declaration.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

type StatusFilter = 'All' | 'Submitted' | 'Verified' | 'Rejected';

const STATUS_TONES: Record<string, BadgeTone> = {
  Submitted: 'warning',
  Verified: 'success',
  Rejected: 'danger',
};

@Component({
  selector: 'app-tax-declarations',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './tax-declarations.component.html',
})
export class TaxDeclarationsComponent implements OnInit {
  private readonly declarationService = inject(TaxDeclarationService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Payroll' }];

  declarations = signal<EmployeeTaxDeclaration[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  statusFilter = signal<StatusFilter>('Submitted');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Submitted', label: 'Pending' },
    { value: 'Verified', label: 'Verified' },
    { value: 'Rejected', label: 'Rejected' },
  ];

  rejectingDeclaration = signal<EmployeeTaxDeclaration | null>(null);
  rejectionReason = signal('');
  rejecting = signal(false);

  filteredDeclarations = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.declarations().filter((d) => {
      if (status !== 'All' && d.status !== status) return false;
      if (!term) return true;
      return this.employeeName(d.employeeId).toLowerCase().includes(term);
    });
  });

  submittedCount = computed(() => this.declarations().filter((d) => d.status === 'Submitted').length);
  verifiedCount = computed(() => this.declarations().filter((d) => d.status === 'Verified').length);
  rejectedCount = computed(() => this.declarations().filter((d) => d.status === 'Rejected').length);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [declarations, employees] = await Promise.all([this.declarationService.getAll(), this.employeeService.getAll()]);
      this.declarations.set(declarations);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
    }
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  financialYearLabel(startYear: number): string {
    return `FY ${financialYearDisplay(startYear)}`;
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  async verify(declaration: EmployeeTaxDeclaration): Promise<void> {
    this.actingId.set(declaration.id);
    try {
      await this.declarationService.verify(declaration.id);
      this.toast.success(`Verified ${this.employeeName(declaration.employeeId)}'s declaration.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not verify this declaration.');
    } finally {
      this.actingId.set(null);
    }
  }

  openRejectModal(declaration: EmployeeTaxDeclaration): void {
    this.rejectionReason.set('');
    this.rejectingDeclaration.set(declaration);
  }

  closeRejectModal(): void {
    this.rejectingDeclaration.set(null);
  }

  async confirmReject(): Promise<void> {
    const declaration = this.rejectingDeclaration();
    if (!declaration) return;

    this.rejecting.set(true);
    try {
      await this.declarationService.reject(declaration.id, this.rejectionReason().trim() || null);
      this.toast.info(`Rejected ${this.employeeName(declaration.employeeId)}'s declaration.`);
      this.closeRejectModal();
      await this.refresh();
    } catch {
      this.toast.error('Could not reject this declaration.');
    } finally {
      this.rejecting.set(false);
    }
  }
}
