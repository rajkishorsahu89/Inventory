import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ToastService } from '../../core/toast/toast.service';
import { Employee } from '../hr/employees/employee.service';
import { EmployeeDocument, EssService } from './ess.service';

export type DocumentStatusFilter = 'all' | 'pending' | 'signed';

const STATUS_FILTER_OPTIONS: { value: DocumentStatusFilter; label: string }[] = [
  { value: 'all', label: 'All' },
  { value: 'pending', label: 'Needs signature' },
  { value: 'signed', label: 'Signed' },
];

@Component({
  selector: 'app-my-documents',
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
    InputComponent,
    PageHeaderComponent,
    SkeletonComponent,
    StatCardComponent,
    TableToolbarComponent,
  ],
  templateUrl: './my-documents.component.html',
})
export class MyDocumentsComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  readonly statusFilterOptions = STATUS_FILTER_OPTIONS;

  loading = signal(true);
  profile = signal<Employee | null>(null);
  documents = signal<EmployeeDocument[]>([]);
  downloadingId = signal<string | null>(null);
  signingId = signal<string | null>(null);
  signatureDraft: Record<string, string> = {};

  search = signal('');
  statusFilter = signal<DocumentStatusFilter>('all');

  selectedDocument = signal<EmployeeDocument | null>(null);

  pendingSignatureCount = computed(() => this.documents().filter((d) => d.requiresSignature && !d.signedAt).length);
  signedCount = computed(() => this.documents().filter((d) => d.requiresSignature && d.signedAt).length);

  filteredDocuments = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.documents()
      .filter((d) => {
        if (status === 'pending') return d.requiresSignature && !d.signedAt;
        if (status === 'signed') return d.requiresSignature && !!d.signedAt;
        return true;
      })
      .filter((d) => !term || d.fileName.toLowerCase().includes(term) || d.category.toLowerCase().includes(term));
  });

  setSearch(term: string): void {
    this.search.set(term);
  }

  setStatusFilter(status: DocumentStatusFilter): void {
    this.statusFilter.set(status);
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
    } catch {
      this.profile.set(null);
    }

    if (this.profile()) {
      this.documents.set(await this.ess.getMyDocuments());
    }

    this.loading.set(false);
  }

  async download(document: EmployeeDocument): Promise<void> {
    this.downloadingId.set(document.id);
    try {
      await this.ess.downloadMyDocument(document);
    } catch {
      this.toast.error('Could not download this document.');
    } finally {
      this.downloadingId.set(null);
    }
  }

  openSignModal(document: EmployeeDocument): void {
    this.selectedDocument.set(document);
  }

  closeSignModal(): void {
    this.selectedDocument.set(null);
  }

  async sign(document: EmployeeDocument): Promise<void> {
    const signatureName = (this.signatureDraft[document.id] ?? '').trim();
    if (!signatureName) return;

    this.signingId.set(document.id);
    try {
      await this.ess.signDocument(document.id, signatureName);
      this.documents.set(await this.ess.getMyDocuments());
      this.toast.success(`Signed ${document.fileName}.`);
      this.closeSignModal();
    } catch {
      this.toast.error('Could not sign this document.');
    } finally {
      this.signingId.set(null);
    }
  }
}
