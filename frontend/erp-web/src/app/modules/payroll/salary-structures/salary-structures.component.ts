import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { SalaryArrears, SalaryRevisionRequest, SalaryStructure, SalaryStructureService } from './salary-structure.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';

const PAGE_SIZE = 20;

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-salary-structures',
  standalone: true,
  imports: [
    CurrencyPipe,
    DatePipe,
    DecimalPipe,
    FormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    PageHeaderComponent,
    PaginationComponent,
    SelectComponent,
    SkeletonComponent,
    SortableThComponent,
    StatCardComponent,
    TableToolbarComponent,
    OrgCurrencyPipe],
  templateUrl: './salary-structures.component.html',
})
export class SalaryStructuresComponent implements OnInit {
  private readonly salaryStructureService = inject(SalaryStructureService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  structures = signal<SalaryStructure[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);

  avgGross = computed(() => {
    const list = this.structures();
    return list.length > 0 ? Math.round(list.reduce((s, st) => s + st.gross, 0) / list.length) : 0;
  });

  pendingRevisions = signal<SalaryRevisionRequest[]>([]);
  actingRevisionId = signal<string | null>(null);
  rejectingRevisionId = signal<string | null>(null);
  rejectionReasonDraft: Record<string, string> = {};

  search = signal('');

  filteredStructures = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.structures();
    return this.structures().filter((s) => this.employeeName(s.employeeId).toLowerCase().includes(term));
  });

  sort = signal<SortState | null>({ key: 'employee', direction: 'asc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  sortedStructures = computed(() => {
    const state = this.sort();
    const list = [...this.filteredStructures()];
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

  pagedStructures = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedStructures().slice(start, start + this.pageSize);
  });

  // Arrears calculator
  arrearsTarget = signal<SalaryStructure | null>(null);
  arrearsFrom = '';
  arrearsLoading = signal(false);
  arrearsResult = signal<SalaryArrears | null>(null);
  arrearsError = signal('');

  startArrears(structure: SalaryStructure): void {
    this.arrearsTarget.set(structure);
    this.arrearsFrom = new Date().toISOString().slice(0, 7) + '-01';
    this.arrearsResult.set(null);
    this.arrearsError.set('');
  }

  cancelArrears(): void {
    this.arrearsTarget.set(null);
  }

  async calculateArrears(): Promise<void> {
    const structure = this.arrearsTarget();
    if (!structure || !this.arrearsFrom) return;
    this.arrearsLoading.set(true);
    this.arrearsError.set('');
    this.arrearsResult.set(null);
    try {
      const result = await this.salaryStructureService.getArrears(structure.employeeId, this.arrearsFrom);
      this.arrearsResult.set(result);
    } catch {
      this.arrearsError.set('Could not calculate arrears — check the date and try again.');
    } finally {
      this.arrearsLoading.set(false);
    }
  }

  monthLabel(month: number, year: number): string {
    return new Date(year, month - 1, 1).toLocaleString('default', { month: 'short', year: 'numeric' });
  }

  confirmDeleteStructure = signal<SalaryStructure | null>(null);
  deleting = signal(false);

  askDelete(structure: SalaryStructure): void {
    this.confirmDeleteStructure.set(structure);
  }

  cancelDelete(): void {
    this.confirmDeleteStructure.set(null);
  }

  async confirmDelete(): Promise<void> {
    const structure = this.confirmDeleteStructure();
    if (!structure) return;
    this.deleting.set(true);
    try {
      await this.salaryStructureService.delete(structure.id);
      this.toast.success(`Deleted salary structure for ${this.employeeName(structure.employeeId)}.`);
      this.confirmDeleteStructure.set(null);
      await this.refresh();
    } catch {
      this.toast.error('Could not delete this salary structure.');
    } finally {
      this.deleting.set(false);
    }
  }

  // Add modal
  addingStructure = signal(false);
  addForm = { employeeId: '', basic: 0, hra: 0, specialAllowance: 0, effectiveFrom: today() };
  addCtcAnnual = 0;
  addBasicPct = 0;
  addHraPct = 0;
  addSpecialPct = 0;
  addSaving = signal(false);
  addError = signal('');

  addMonthlyGross(): number {
    return (this.addForm.basic || 0) + (this.addForm.hra || 0) + (this.addForm.specialAllowance || 0);
  }

  private syncAddPcts(): void {
    const total = this.addMonthlyGross();
    if (total > 0) {
      this.addBasicPct = Math.round((this.addForm.basic || 0) / total * 100);
      this.addHraPct = Math.round((this.addForm.hra || 0) / total * 100);
      this.addSpecialPct = Math.round((this.addForm.specialAllowance || 0) / total * 100);
    }
  }

  private addPctBase(): number {
    return this.addCtcAnnual > 0 ? Math.round(this.addCtcAnnual / 12) : this.addMonthlyGross();
  }

  onAddCtcChange(): void {
    const monthly = Math.round(this.addCtcAnnual / 12);
    const basic = Math.round(monthly * 0.4);
    const hra = Math.round(basic * 0.5);
    this.addForm.basic = basic;
    this.addForm.hra = hra;
    this.addForm.specialAllowance = monthly - basic - hra;
    this.syncAddPcts();
  }

  onBasicMonthlyChange(val: number): void {
    this.addForm.basic = val;
    this.syncAddPcts();
  }

  onHraMonthlyChange(val: number): void {
    this.addForm.hra = val;
    this.syncAddPcts();
  }

  onSpecialMonthlyChange(val: number): void {
    this.addForm.specialAllowance = val;
    this.syncAddPcts();
  }

  onBasicPctChange(): void {
    this.addForm.basic = Math.round(this.addBasicPct / 100 * this.addPctBase());
  }

  onHraPctChange(): void {
    this.addForm.hra = Math.round(this.addHraPct / 100 * this.addPctBase());
  }

  onSpecialPctChange(): void {
    this.addForm.specialAllowance = Math.round(this.addSpecialPct / 100 * this.addPctBase());
  }

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  constructor() {
    effect(() => {
      this.filteredStructures();
      this.page.set(1);
    });
  }

  private sortValue(structure: SalaryStructure, key: string): string | number {
    switch (key) {
      case 'employee': return this.employeeName(structure.employeeId).toLowerCase();
      case 'basic': return structure.basic;
      case 'hra': return structure.hra;
      case 'allowance': return structure.specialAllowance;
      case 'gross': return structure.gross;
      case 'effectiveFrom': return structure.effectiveFrom;
      default: return '';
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
      const [structures, employees, pendingRevisions] = await Promise.all([
        this.salaryStructureService.getAll(),
        this.employeeService.getAll(),
        this.salaryStructureService.getPendingRevisions(),
      ]);
      this.structures.set(structures);
      this.employees.set(employees);
      this.pendingRevisions.set(pendingRevisions);
    } finally {
      this.loading.set(false);
    }
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  employeeCode(employeeId: string): string | null {
    return this.employees().find((e) => e.id === employeeId)?.employeeCode ?? null;
  }

  startAdd(): void {
    this.addForm = { employeeId: this.employeeOptions()[0]?.value ?? '', basic: 0, hra: 0, specialAllowance: 0, effectiveFrom: today() };
    this.addCtcAnnual = 0;
    this.addBasicPct = 0;
    this.addHraPct = 0;
    this.addSpecialPct = 0;
    this.addError.set('');
    this.addingStructure.set(true);
  }

  cancelAdd(): void {
    this.addingStructure.set(false);
  }

  async confirmAdd(): Promise<void> {
    if (!this.addForm.employeeId) return;
    this.addSaving.set(true);
    this.addError.set('');
    try {
      await this.salaryStructureService.set({
        employeeId: this.addForm.employeeId,
        basic: Number(this.addForm.basic),
        hra: Number(this.addForm.hra),
        specialAllowance: Number(this.addForm.specialAllowance),
        effectiveFrom: this.addForm.effectiveFrom,
        ltaAllowance: 0,
        mobileAllowance: 0,
        petrolAllowance: 0,
        driverAllowance: 0,
        professionalImprovementAllowance: 0,
        internetAllowance: 0,
        mealAllowance: 0,
        employerPfRatePct: 12,
        npsEmployerContributionPct: 0,
      });
      this.toast.success('Salary structure saved.');
      this.addingStructure.set(false);
      await this.refresh();
    } catch {
      this.addError.set('Could not save this salary structure — check the details and try again.');
    } finally {
      this.addSaving.set(false);
    }
  }

  async approveRevision(revision: SalaryRevisionRequest): Promise<void> {
    this.actingRevisionId.set(revision.id);
    try {
      await this.salaryStructureService.approveRevision(revision.id);
      this.toast.success(`Approved ${this.employeeName(revision.employeeId)}'s salary revision.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not approve this revision — a structure may already exist for that effective date.');
    } finally {
      this.actingRevisionId.set(null);
    }
  }

  async rejectRevision(revision: SalaryRevisionRequest): Promise<void> {
    const reason = this.rejectionReasonDraft[revision.id]?.trim();
    if (!reason) {
      this.toast.error('Give a reason before rejecting this request.');
      return;
    }

    this.actingRevisionId.set(revision.id);
    try {
      await this.salaryStructureService.rejectRevision(revision.id, reason);
      this.toast.info(`Rejected ${this.employeeName(revision.employeeId)}'s salary revision.`);
      this.rejectingRevisionId.set(null);
      await this.refresh();
    } catch {
      this.toast.error('Could not reject this revision.');
    } finally {
      this.actingRevisionId.set(null);
    }
  }
}
