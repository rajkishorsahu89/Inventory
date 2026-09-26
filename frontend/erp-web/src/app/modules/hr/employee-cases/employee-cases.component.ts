import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { HumanizeStatusPipe } from '../../../shared/pipes/humanize-status.pipe';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../employees/employee.service';
import { EmployeeCase, EmployeeCaseService } from './employee-case.service';

export const CASE_TYPE_OPTIONS: SelectOption[] = [
  { value: 'VerbalWarning', label: 'Verbal warning' },
  { value: 'WrittenWarning', label: 'Written warning' },
  { value: 'PerformanceImprovementPlan', label: 'Performance improvement plan' },
  { value: 'Suspension', label: 'Suspension' },
  { value: 'Grievance', label: 'Grievance' },
  { value: 'Other', label: 'Other' },
];

const STATUS_TONES: Record<string, BadgeTone> = {
  Open: 'warning',
  Resolved: 'success',
  Dismissed: 'neutral',
};

// One icon + tone per case type, same treatment as Assets' category icons.
const TYPE_VISUALS: Record<string, { icon: IconName; badgeClass: string }> = {
  VerbalWarning: { icon: 'alert-circle', badgeClass: 'bg-warning-bg text-warning' },
  WrittenWarning: { icon: 'file-text', badgeClass: 'bg-warning-bg text-warning' },
  PerformanceImprovementPlan: { icon: 'clipboard-list', badgeClass: 'bg-accent-bg text-accent' },
  Suspension: { icon: 'x-circle', badgeClass: 'bg-danger-bg text-danger' },
  Grievance: { icon: 'shield', badgeClass: 'bg-primary-bg text-primary' },
  Other: { icon: 'briefcase', badgeClass: 'bg-surface-hover text-fg-muted' },
};
const DEFAULT_TYPE_VISUAL = TYPE_VISUALS['Other'];

type StatusFilter = 'All' | 'Open' | 'Resolved' | 'Dismissed';

const STATUS_FILTER_OPTIONS: { value: StatusFilter; label: string }[] = [
  { value: 'All', label: 'All' },
  { value: 'Open', label: 'Open' },
  { value: 'Resolved', label: 'Resolved' },
  { value: 'Dismissed', label: 'Dismissed' },
];

@Component({
  selector: 'app-employee-cases',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    HumanizeStatusPipe,
    IconComponent,
    InputComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
    TableToolbarComponent,
  ],
  templateUrl: './employee-cases.component.html',
})
export class EmployeeCasesComponent implements OnInit {
  private readonly caseService = inject(EmployeeCaseService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly typeOptions = CASE_TYPE_OPTIONS;
  readonly statusFilterOptions = STATUS_FILTER_OPTIONS;

  cases = signal<EmployeeCase[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  totalCount = computed(() => this.cases().length);
  openCount = computed(() => this.cases().filter((c) => c.status === 'Open').length);
  resolvedCount = computed(() => this.cases().filter((c) => c.status === 'Resolved').length);
  dismissedCount = computed(() => this.cases().filter((c) => c.status === 'Dismissed').length);

  filteredCases = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.cases().filter((c) => {
      if (status !== 'All' && c.status !== status) return false;
      if (!term) return true;
      const haystack = `${this.employeeName(c.employeeId)} ${c.type} ${c.description} ${c.relatedParty ?? ''}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  showAddModal = signal(false);
  savingCase = signal(false);
  caseForm = { employeeId: '', type: 'VerbalWarning', description: '', relatedParty: '' };

  closingCaseId = signal<string | null>(null);
  closingAction = signal<'resolve' | 'dismiss' | null>(null);
  actingId = signal<string | null>(null);
  resolutionNotesDraft: Record<string, string> = {};

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` }))
  );

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [cases, employees] = await Promise.all([this.caseService.getAll(), this.employeeService.getAll()]);
      this.cases.set(cases);
      this.employees.set(employees);
    } finally {
      this.loading.set(false);
    }
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  typeVisual(type: string): { icon: IconName; badgeClass: string } {
    return TYPE_VISUALS[type] ?? DEFAULT_TYPE_VISUAL;
  }

  employeeName(employeeId: string): string {
    const employee = this.employees().find((e) => e.id === employeeId);
    return employee ? `${employee.firstName} ${employee.lastName}` : 'Unknown employee';
  }

  openAddModal(): void {
    this.caseForm = { employeeId: this.employeeOptions()[0]?.value ?? '', type: 'VerbalWarning', description: '', relatedParty: '' };
    this.showAddModal.set(true);
  }

  closeAddModal(): void {
    this.showAddModal.set(false);
  }

  async addCase(): Promise<void> {
    if (!this.caseForm.employeeId || !this.caseForm.description.trim()) return;

    this.savingCase.set(true);
    try {
      await this.caseService.create({
        employeeId: this.caseForm.employeeId,
        type: this.caseForm.type,
        description: this.caseForm.description.trim(),
        relatedParty: this.caseForm.relatedParty.trim() || null,
      });
      this.showAddModal.set(false);
      await this.refresh();
      this.toast.success('Case recorded.');
    } catch {
      this.toast.error('Could not record this case.');
    } finally {
      this.savingCase.set(false);
    }
  }

  startClose(employeeCase: EmployeeCase, action: 'resolve' | 'dismiss'): void {
    this.closingCaseId.set(employeeCase.id);
    this.closingAction.set(action);
  }

  cancelClose(): void {
    this.closingCaseId.set(null);
    this.closingAction.set(null);
  }

  async confirmClose(employeeCase: EmployeeCase): Promise<void> {
    const notes = this.resolutionNotesDraft[employeeCase.id]?.trim();
    if (!notes) return;

    this.actingId.set(employeeCase.id);
    try {
      if (this.closingAction() === 'resolve') {
        await this.caseService.resolve(employeeCase.id, notes);
        this.toast.success('Case resolved.');
      } else {
        await this.caseService.dismiss(employeeCase.id, notes);
        this.toast.info('Case dismissed.');
      }
      this.cancelClose();
      await this.refresh();
    } catch {
      this.toast.error('Could not close this case.');
    } finally {
      this.actingId.set(null);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
