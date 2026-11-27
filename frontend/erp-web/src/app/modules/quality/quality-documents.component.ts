import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';
import { QualityService, QualityDocument, CreateDocumentRequest, UpdateDocumentRequest } from './quality.service';

@Component({
  selector: 'app-quality-documents',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './quality-documents.component.html',
})
export class QualityDocumentsComponent implements OnInit {
  private readonly service = inject(QualityService);
  private readonly toast = inject(ToastService);

  docs = signal<QualityDocument[]>([]);
  loading = signal(true);
  search = signal('');
  typeFilter = signal('');
  statusFilter = signal('');

  showForm = signal(false);
  saving = signal(false);
  editingId = signal<string | null>(null);

  form = signal<CreateDocumentRequest & { status: string }>({
    title: '', docType: 'SOP', revision: '1.0', status: 'Draft',
    effectiveDate: null, reviewDate: null, approvedBy: null, content: null, filePath: null,
  });

  docTypeOptions: SelectOption[] = [
    { value: 'SOP', label: 'SOP' },
    { value: 'ISO', label: 'ISO Procedure' },
    { value: 'WorkInstruction', label: 'Work Instruction' },
    { value: 'Policy', label: 'Policy' },
    { value: 'Form', label: 'Form' },
  ];
  statusOptions: SelectOption[] = [
    { value: 'Draft', label: 'Draft' },
    { value: 'Review', label: 'Under Review' },
    { value: 'Approved', label: 'Approved' },
    { value: 'Obsolete', label: 'Obsolete' },
  ];
  statusFilterOptions: SelectOption[] = [{ value: '', label: 'All Statuses' }, ...this.statusOptions];
  typeFilterOptions: SelectOption[] = [
    { value: '', label: 'All Types' },
    ...this.docTypeOptions,
  ];

  filtered = computed(() => {
    let rows = this.docs();
    const q = this.search().toLowerCase();
    if (q) rows = rows.filter(d => d.title.toLowerCase().includes(q) || d.docNumber.toLowerCase().includes(q));
    if (this.typeFilter()) rows = rows.filter(d => d.docType === this.typeFilter());
    if (this.statusFilter()) rows = rows.filter(d => d.status === this.statusFilter());
    return rows;
  });

  draftCount = computed(() => this.docs().filter(d => d.status === 'Draft').length);
  approvedCount = computed(() => this.docs().filter(d => d.status === 'Approved').length);
  reviewDueCount = computed(() => {
    const now = new Date();
    const soon = new Date(); soon.setDate(soon.getDate() + 30);
    return this.docs().filter(d => d.reviewDate && new Date(d.reviewDate) <= soon && d.status === 'Approved').length;
  });

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    try { this.docs.set(await this.service.getDocuments()); } finally { this.loading.set(false); }
  }

  openCreate() {
    this.editingId.set(null);
    this.form.set({ title: '', docType: 'SOP', revision: '1.0', status: 'Draft', effectiveDate: null, reviewDate: null, approvedBy: null, content: null, filePath: null });
    this.showForm.set(true);
  }

  openEdit(d: QualityDocument) {
    this.editingId.set(d.id);
    this.form.set({ title: d.title, docType: d.docType, revision: d.revision, status: d.status, effectiveDate: d.effectiveDate, reviewDate: d.reviewDate, approvedBy: d.approvedBy, content: d.content, filePath: d.filePath });
    this.showForm.set(true);
  }

  async save() {
    const f = this.form();
    if (!f.title.trim()) { this.toast.error('Title is required'); return; }
    this.saving.set(true);
    try {
      const id = this.editingId();
      if (id) {
        await this.service.updateDocument(id, f as UpdateDocumentRequest);
        this.toast.success('Document updated');
      } else {
        await this.service.createDocument(f as CreateDocumentRequest);
        this.toast.success('Document created');
      }
      this.showForm.set(false);
      await this.load();
    } catch { this.toast.error('Failed to save document'); }
    finally { this.saving.set(false); }
  }

  async changeStatus(d: QualityDocument, status: string) {
    try {
      await this.service.changeDocumentStatus(d.id, status);
      this.toast.success(`Document ${status.toLowerCase()}`);
      await this.load();
    } catch { this.toast.error('Failed to update status'); }
  }

  async deleteDoc(d: QualityDocument) {
    if (!confirm(`Delete document "${d.title}"?`)) return;
    try {
      await this.service.deleteDocument(d.id);
      this.toast.success('Document deleted');
      await this.load();
    } catch { this.toast.error('Failed to delete document'); }
  }

  statusTone(status: string): BadgeTone {
    return status === 'Active' ? 'success' : status === 'Obsolete' ? 'neutral' : 'warning';
  }
}
