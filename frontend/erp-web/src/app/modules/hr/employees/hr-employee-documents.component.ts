import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeDocumentEntry, EmployeeService } from './employee.service';

interface EmployeeWithDocs {
  employee: Employee;
  documents: EmployeeDocumentEntry[];
  expanded: boolean;
}

const CATEGORY_OPTIONS: SelectOption[] = [
  { value: '', label: 'All categories' },
  { value: 'Identity', label: 'Identity' },
  { value: 'Contract', label: 'Contract' },
  { value: 'Certificate', label: 'Certificate' },
  { value: 'Other', label: 'Other' },
];

const ICON_MAP: Record<string, { icon: string; badgeClass: string }> = {
  pdf:  { icon: 'file-text', badgeClass: 'bg-danger-bg text-danger' },
  doc:  { icon: 'file-text', badgeClass: 'bg-primary-bg text-primary' },
  docx: { icon: 'file-text', badgeClass: 'bg-primary-bg text-primary' },
  png:  { icon: 'image', badgeClass: 'bg-success-bg text-success' },
  jpg:  { icon: 'image', badgeClass: 'bg-success-bg text-success' },
  jpeg: { icon: 'image', badgeClass: 'bg-success-bg text-success' },
};

@Component({
  selector: 'app-hr-employee-documents',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
    TableToolbarComponent,
  ],
  templateUrl: './hr-employee-documents.component.html',
})
export class HrEmployeeDocumentsComponent implements OnInit {
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  rows = signal<EmployeeWithDocs[]>([]);
  search = signal('');
  categoryFilter = signal('');
  downloadingId = signal<string | null>(null);

  readonly CATEGORY_OPTIONS = CATEGORY_OPTIONS;

  totalDocuments = computed(() => this.rows().reduce((sum, r) => sum + r.documents.length, 0));

  pendingSignatures = computed(() =>
    this.rows().reduce(
      (sum, r) => sum + r.documents.filter((d) => d.requiresSignature && !d.signedAt).length,
      0,
    ),
  );

  employeesWithDocs = computed(() => this.rows().filter((r) => r.documents.length > 0).length);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    const cat = this.categoryFilter();
    return this.rows()
      .map((r) => ({
        ...r,
        documents: r.documents.filter((d) => !cat || d.category === cat),
      }))
      .filter((r) => {
        if (r.documents.length === 0) return false;
        if (!q) return true;
        return (
          `${r.employee.firstName} ${r.employee.lastName}`.toLowerCase().includes(q) ||
          (r.employee.departmentName ?? '').toLowerCase().includes(q)
        );
      });
  });

  async ngOnInit(): Promise<void> {
    try {
      const employees = await this.employeeService.getAll();
      const active = employees.filter((e) => e.status === 'Active');
      const results = await Promise.all(
        active.map(async (emp) => {
          try {
            const docs = await this.employeeService.getDocuments(emp.id);
            return { employee: emp, documents: docs, expanded: false };
          } catch {
            return { employee: emp, documents: [], expanded: false };
          }
        }),
      );
      this.rows.set(results);
    } finally {
      this.loading.set(false);
    }
  }

  toggle(row: EmployeeWithDocs): void {
    this.rows.update((list) =>
      list.map((r) =>
        r.employee.id === row.employee.id ? { ...r, expanded: !r.expanded } : r,
      ),
    );
  }

  fileIcon(fileName: string): { icon: string; badgeClass: string } {
    const ext = fileName.split('.').pop()?.toLowerCase() ?? '';
    return ICON_MAP[ext] ?? { icon: 'paperclip', badgeClass: 'bg-surface-hover text-fg-muted' };
  }

  formatSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  async download(emp: Employee, doc: EmployeeDocumentEntry): Promise<void> {
    this.downloadingId.set(doc.id);
    try {
      await this.employeeService.downloadDocument(emp.id, doc);
    } catch {
      this.toast.error('Could not download this document.');
    } finally {
      this.downloadingId.set(null);
    }
  }
}
