import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { SalaryRevisionRequest, SalaryStructure, SalaryStructureService } from './salary-structure.service';

@Component({
  selector: 'app-salary-structures',
  standalone: true,
  imports: [
    CurrencyPipe,
    DatePipe,
    FormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    InputComponent,
    SkeletonComponent,
  ],
  templateUrl: './salary-structures.component.html',
})
export class SalaryStructuresComponent implements OnInit {
  private readonly salaryStructureService = inject(SalaryStructureService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  structures = signal<SalaryStructure[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);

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
