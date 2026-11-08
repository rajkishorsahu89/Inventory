import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { LopEntry, LopGenerationResult, LopService } from './lop.service';

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

@Component({
  selector: 'app-lop-management',
  standalone: true,
  imports: [
    FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent,
    StatCardComponent, TableToolbarComponent],
  templateUrl: './lop-management.component.html',
})
export class LopManagementComponent implements OnInit {
  private readonly lopService = inject(LopService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Payroll' }];

  entries = signal<LopEntry[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);

  // Period filter
  private readonly now = new Date();
  filterMonth = signal(this.now.getMonth() + 1);
  filterYear = signal(this.now.getFullYear());

  search = signal('');

  filteredEntries = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.entries();
    return this.entries().filter(
      (e) => this.employeeName(e.employeeId).toLowerCase().includes(term) ||
        (e.reason ?? '').toLowerCase().includes(term),
    );
  });

  totalLopDays = computed(() => this.entries().reduce((s, e) => s + e.lopDays, 0));
  affectedEmployees = computed(() => new Set(this.entries().map((e) => e.employeeId)).size);

  employeeOptions = computed<SelectOption[]>(() =>
    this.employees().map((e) => ({ value: e.id, label: `${e.firstName} ${e.lastName}` })),
  );

  readonly monthOptions: SelectOption[] = MONTH_NAMES.map((name, i) => ({ value: String(i + 1), label: name }));
  readonly yearOptions: SelectOption[] = [this.now.getFullYear() - 1, this.now.getFullYear(), this.now.getFullYear() + 1]
    .map((y) => ({ value: String(y), label: String(y) }));

  // Add/edit form
  showForm = signal(false);
  editingEntry = signal<LopEntry | null>(null);
  form = { employeeId: '', month: this.now.getMonth() + 1, year: this.now.getFullYear(), lopDays: 0, reason: '' };
  saving = signal(false);
  formError = signal('');

  // Delete confirmation
  confirmDelete = signal<LopEntry | null>(null);
  deleting = signal(false);

  // Auto-generate
  autoGenerating = signal(false);
  autoGenResult = signal<LopGenerationResult[] | null>(null);

  get filterMonthStr(): string { return String(this.filterMonth()); }
  get filterYearStr(): string { return String(this.filterYear()); }
  get formMonthStr(): string { return String(this.form.month); }
  get formYearStr(): string { return String(this.form.year); }

  async ngOnInit(): Promise<void> {
    const employees = await this.employeeService.getAll();
    this.employees.set(employees);
    await this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.entries.set(await this.lopService.getAll(this.filterMonth(), this.filterYear()));
    } finally {
      this.loading.set(false);
    }
  }

  async applyFilter(): Promise<void> {
    this.autoGenResult.set(null);
    await this.load();
  }

  async runAutoGenerate(): Promise<void> {
    this.autoGenerating.set(true);
    this.autoGenResult.set(null);
    try {
      const results = await this.lopService.autoGenerate(this.filterMonth(), this.filterYear());
      this.autoGenResult.set(results);
      await this.load();
      const created = results.filter(r => r.lopCreated).length;
      this.toast.success(`Auto-generate complete — ${created} LOP entr${created === 1 ? 'y' : 'ies'} created or updated.`);
    } catch {
      this.toast.error('Auto-generate failed. Check attendance data and try again.');
    } finally {
      this.autoGenerating.set(false);
    }
  }

  employeeName(employeeId: string): string {
    const emp = this.employees().find((e) => e.id === employeeId);
    return emp ? `${emp.firstName} ${emp.lastName}` : 'Unknown employee';
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  openAdd(): void {
    this.editingEntry.set(null);
    this.form = {
      employeeId: this.employeeOptions()[0]?.value ?? '',
      month: this.filterMonth(),
      year: this.filterYear(),
      lopDays: 0,
      reason: '',
    };
    this.formError.set('');
    this.showForm.set(true);
  }

  openEdit(entry: LopEntry): void {
    this.editingEntry.set(entry);
    this.form = {
      employeeId: entry.employeeId,
      month: entry.month,
      year: entry.year,
      lopDays: entry.lopDays,
      reason: entry.reason ?? '',
    };
    this.formError.set('');
    this.showForm.set(true);
  }

  cancelForm(): void {
    this.showForm.set(false);
  }

  async submitForm(): Promise<void> {
    if (!this.form.employeeId || this.form.lopDays <= 0) {
      this.formError.set('Select an employee and enter at least 1 LOP day.');
      return;
    }
    this.saving.set(true);
    this.formError.set('');
    try {
      const editing = this.editingEntry();
      if (editing) {
        await this.lopService.update(editing.id, Number(this.form.lopDays), this.form.reason.trim() || null);
        this.toast.success('LOP entry updated.');
      } else {
        await this.lopService.create({
          employeeId: this.form.employeeId,
          month: Number(this.form.month),
          year: Number(this.form.year),
          lopDays: Number(this.form.lopDays),
          reason: this.form.reason.trim() || null,
        });
        this.toast.success('LOP entry added.');
      }
      this.showForm.set(false);
      await this.load();
    } catch {
      this.formError.set('Could not save this LOP entry — check the details and try again.');
    } finally {
      this.saving.set(false);
    }
  }

  askDelete(entry: LopEntry): void {
    this.confirmDelete.set(entry);
  }

  cancelDeleteEntry(): void {
    this.confirmDelete.set(null);
  }

  async doDelete(): Promise<void> {
    const entry = this.confirmDelete();
    if (!entry) return;
    this.deleting.set(true);
    try {
      await this.lopService.delete(entry.id);
      this.toast.success('LOP entry removed.');
      this.confirmDelete.set(null);
      await this.load();
    } catch {
      this.toast.error('Could not remove this LOP entry.');
    } finally {
      this.deleting.set(false);
    }
  }
}
