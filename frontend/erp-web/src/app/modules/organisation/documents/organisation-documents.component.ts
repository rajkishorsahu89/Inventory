import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { OrganisationDocument, OrganisationDocumentService } from '../../../core/documents/organisation-document.service';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';

const CATEGORY_OPTIONS: { value: string; label: string }[] = [
  { value: 'Policy', label: 'Policy' },
  { value: 'Template', label: 'Template' },
  { value: 'Contract', label: 'Contract' },
  { value: 'Other', label: 'Other' },
];

@Component({
  selector: 'app-organisation-documents',
  standalone: true,
  imports: [DatePipe, FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
  templateUrl: './organisation-documents.component.html',
})
export class OrganisationDocumentsComponent implements OnInit {
  private readonly documentService = inject(OrganisationDocumentService);
  private readonly toast = inject(ToastService);

  readonly categoryOptions = CATEGORY_OPTIONS;

  documents = signal<OrganisationDocument[]>([]);
  loading = signal(true);

  policyCount = computed(() => this.documents().filter((d) => d.category === 'Policy').length);
  templateDocCount = computed(() => this.documents().filter((d) => d.category === 'Template').length);

  uploadCategory = 'Policy';
  uploading = signal(false);
  uploadError = signal('');

  downloadingId = signal<string | null>(null);
  deletingId = signal<string | null>(null);
  replacingRootId = signal<string | null>(null);

  expandedRootId = signal<string | null>(null);
  versionsByRoot = signal<Record<string, OrganisationDocument[]>>({});
  loadingVersionsRootId = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.documents.set(await this.documentService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  async onFileSelected(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.uploadError.set('');
    this.uploading.set(true);
    try {
      await this.documentService.upload(file, this.uploadCategory);
      await this.refresh();
      this.toast.success('Document uploaded.');
    } catch {
      this.uploadError.set('Could not upload that file — check it is a PDF, image, or Word document under 10 MB.');
    } finally {
      this.uploading.set(false);
      input.value = '';
    }
  }

  async onReplaceFileSelected(event: Event, document: OrganisationDocument): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.uploadError.set('');
    this.replacingRootId.set(document.rootDocumentId);
    try {
      await this.documentService.upload(file, document.category, document.id);
      await this.refresh();
      this.versionsByRoot.update((byRoot) => {
        const { [document.rootDocumentId]: _removed, ...rest } = byRoot;
        return rest;
      });
      this.toast.success('New version uploaded.');
    } catch {
      this.toast.error('Could not upload the new version — check it is a PDF, image, or Word document under 10 MB.');
    } finally {
      this.replacingRootId.set(null);
      input.value = '';
    }
  }

  versionsFor(document: OrganisationDocument): OrganisationDocument[] {
    return this.versionsByRoot()[document.rootDocumentId] ?? [];
  }

  async toggleHistory(document: OrganisationDocument): Promise<void> {
    if (this.expandedRootId() === document.rootDocumentId) {
      this.expandedRootId.set(null);
      return;
    }

    this.expandedRootId.set(document.rootDocumentId);
    if (!this.versionsByRoot()[document.rootDocumentId]) {
      this.loadingVersionsRootId.set(document.rootDocumentId);
      try {
        const versions = await this.documentService.getVersions(document.rootDocumentId);
        this.versionsByRoot.update((byRoot) => ({ ...byRoot, [document.rootDocumentId]: versions }));
      } catch {
        this.toast.error('Could not load version history for this document.');
      } finally {
        this.loadingVersionsRootId.set(null);
      }
    }
  }

  async download(document: OrganisationDocument): Promise<void> {
    this.downloadingId.set(document.id);
    try {
      await this.documentService.download(document);
    } catch {
      this.toast.error('Could not download this document.');
    } finally {
      this.downloadingId.set(null);
    }
  }

  async remove(document: OrganisationDocument): Promise<void> {
    this.deletingId.set(document.id);
    try {
      await this.documentService.delete(document.id);
      this.documents.update((list) => list.filter((d) => d.id !== document.id));
      this.toast.success('Document deleted.');
    } catch {
      this.toast.error('Could not delete this document.');
    } finally {
      this.deletingId.set(null);
    }
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }
}
