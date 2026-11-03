import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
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
import { EmployeeTaxDeclaration, ProofSubmissionStatus, TaxDeclarationService, TaxProofDocument } from './tax-declaration.service';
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
  private readonly sanitizer = inject(DomSanitizer);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Payroll' }];

  declarations = signal<EmployeeTaxDeclaration[]>([]);
  employees = signal<Employee[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');
  statusFilter = signal<StatusFilter>('All');

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Submitted', label: 'Pending' },
    { value: 'Verified', label: 'Verified' },
    { value: 'Rejected', label: 'Rejected' },
  ];

  verifyingDeclaration = signal<EmployeeTaxDeclaration | null>(null);
  verifying = signal(false);

  rejectingDeclaration = signal<EmployeeTaxDeclaration | null>(null);
  rejectionReason = signal('');
  rejecting = signal(false);

  expandedProofsId = signal<string | null>(null);
  proofsByDeclaration = signal<Record<string, TaxProofDocument[]>>({});
  proofSubmissionByDeclaration = signal<Record<string, ProofSubmissionStatus | null>>({});
  loadingProofs = signal(false);

  approvingProofDeclaration = signal<EmployeeTaxDeclaration | null>(null);
  approvingProof = signal(false);

  resubmissionDeclaration = signal<EmployeeTaxDeclaration | null>(null);
  resubmissionNotes = signal('');
  requestingResubmission = signal(false);

  // Per-document preview
  previewDoc = signal<{ declarationId: string; doc: TaxProofDocument } | null>(null);
  previewBlobUrl = signal<string | null>(null);
  previewLoading = signal(false);
  previewSafeUrl = computed<SafeResourceUrl | null>(() => {
    const url = this.previewBlobUrl();
    return url ? this.sanitizer.bypassSecurityTrustResourceUrl(url) : null;
  });

  // Per-document reject modal
  rejectingDoc = signal<{ declarationId: string; doc: TaxProofDocument } | null>(null);
  rejectDocNote = signal('');
  rejectingDocInProgress = signal(false);

  // Per-document request-resubmit modal
  resubmitDoc = signal<{ declarationId: string; doc: TaxProofDocument } | null>(null);
  resubmitDocNote = signal('');
  resubmitDocInProgress = signal(false);

  // Per-document accept modal
  acceptingDoc = signal<{ declarationId: string; doc: TaxProofDocument } | null>(null);
  acceptDocInProgress = signal(false);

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

  employeeCode(employeeId: string): string | null {
    return this.employees().find((e) => e.id === employeeId)?.employeeCode ?? null;
  }

  financialYearLabel(startYear: number): string {
    return `FY ${financialYearDisplay(startYear)}`;
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  openVerifyModal(declaration: EmployeeTaxDeclaration): void {
    this.verifyingDeclaration.set(declaration);
  }

  closeVerifyModal(): void {
    this.verifyingDeclaration.set(null);
  }

  async confirmVerify(): Promise<void> {
    const declaration = this.verifyingDeclaration();
    if (!declaration) return;
    this.verifying.set(true);
    try {
      await this.declarationService.verify(declaration.id);
      this.toast.success(`Verified ${this.employeeName(declaration.employeeId)}'s declaration.`);
      this.closeVerifyModal();
      await this.refresh();
    } catch {
      this.toast.error('Could not verify this declaration.');
    } finally {
      this.verifying.set(false);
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

  async toggleProofs(declaration: EmployeeTaxDeclaration): Promise<void> {
    if (this.expandedProofsId() === declaration.id) {
      this.expandedProofsId.set(null);
      return;
    }
    this.expandedProofsId.set(declaration.id);
    if (this.proofsByDeclaration()[declaration.id]) return;
    this.loadingProofs.set(true);
    try {
      const [docs, submission] = await Promise.all([
        this.declarationService.getProofDocuments(declaration.id),
        this.declarationService.getProofSubmission(declaration.id),
      ]);
      this.proofsByDeclaration.update(m => ({ ...m, [declaration.id]: docs }));
      this.proofSubmissionByDeclaration.update(m => ({ ...m, [declaration.id]: submission }));
    } catch {
      this.toast.error('Could not load proof documents.');
    } finally {
      this.loadingProofs.set(false);
    }
  }

  proofsFor(declarationId: string): TaxProofDocument[] {
    return this.proofsByDeclaration()[declarationId] ?? [];
  }

  proofSubmissionFor(declarationId: string): ProofSubmissionStatus | null {
    return this.proofSubmissionByDeclaration()[declarationId] ?? null;
  }

  proofSubmissionTone(status: string): BadgeTone {
    const map: Record<string, BadgeTone> = {
      Draft: 'neutral', Submitted: 'warning', Approved: 'success', ResubmissionRequired: 'danger',
    };
    return map[status] ?? 'neutral';
  }

  proofSubmissionLabel(status: string): string {
    const map: Record<string, string> = {
      Draft: 'Draft', Submitted: 'Awaiting review', Approved: 'Approved', ResubmissionRequired: 'Resubmission required',
    };
    return map[status] ?? status;
  }

  downloadProof(declarationId: string, doc: TaxProofDocument): void {
    this.declarationService.downloadProofDocument(declarationId, doc.id, doc.fileName);
  }

  proofCategoryLabel(category: string): string {
    return category.replace(/_/g, ' ').replace(/\b\w/g, c => c.toUpperCase());
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  openApproveProofModal(declaration: EmployeeTaxDeclaration): void {
    this.approvingProofDeclaration.set(declaration);
  }

  closeApproveProofModal(): void {
    this.approvingProofDeclaration.set(null);
  }

  async confirmApproveProof(): Promise<void> {
    const declaration = this.approvingProofDeclaration();
    if (!declaration) return;
    this.approvingProof.set(true);
    try {
      await this.declarationService.approveProofSubmission(declaration.id);
      this.proofSubmissionByDeclaration.update(m => ({
        ...m,
        [declaration.id]: { ...m[declaration.id]!, status: 'Approved', reviewedAt: new Date().toISOString(), reviewNotes: null },
      }));
      this.toast.success(`Approved proof documents for ${this.employeeName(declaration.employeeId)}.`);
      this.closeApproveProofModal();
    } catch {
      this.toast.error('Could not approve proof submission.');
    } finally {
      this.approvingProof.set(false);
    }
  }

  openResubmissionModal(declaration: EmployeeTaxDeclaration): void {
    this.resubmissionNotes.set('');
    this.resubmissionDeclaration.set(declaration);
  }

  closeResubmissionModal(): void {
    this.resubmissionDeclaration.set(null);
  }

  async confirmRequestResubmission(): Promise<void> {
    const declaration = this.resubmissionDeclaration();
    if (!declaration) return;
    this.requestingResubmission.set(true);
    try {
      await this.declarationService.requestProofResubmission(declaration.id, this.resubmissionNotes().trim() || null);
      this.proofSubmissionByDeclaration.update(m => ({
        ...m,
        [declaration.id]: { ...m[declaration.id]!, status: 'ResubmissionRequired', reviewedAt: new Date().toISOString(), reviewNotes: this.resubmissionNotes().trim() || null },
      }));
      this.toast.info(`Requested resubmission from ${this.employeeName(declaration.employeeId)}.`);
      this.closeResubmissionModal();
    } catch {
      this.toast.error('Could not request resubmission.');
    } finally {
      this.requestingResubmission.set(false);
    }
  }

  // ── Per-document preview ────────────────────────────────────────────────────

  async openPreview(declarationId: string, doc: TaxProofDocument): Promise<void> {
    this.previewDoc.set({ declarationId, doc });
    this.previewLoading.set(true);
    this.previewBlobUrl.set(null);
    try {
      const url = await this.declarationService.getProofDocumentBlobUrl(declarationId, doc.id);
      this.previewBlobUrl.set(url);
    } catch {
      this.toast.error('Could not load document preview.');
      this.previewDoc.set(null);
    } finally {
      this.previewLoading.set(false);
    }
  }

  closePreview(): void {
    const url = this.previewBlobUrl();
    if (url) URL.revokeObjectURL(url);
    this.previewDoc.set(null);
    this.previewBlobUrl.set(null);
  }

  previewIsImage(): boolean {
    const doc = this.previewDoc()?.doc;
    return !!doc && doc.contentType.startsWith('image/');
  }

  // ── Per-document accept/reject ──────────────────────────────────────────────

  openAcceptDocModal(declarationId: string, doc: TaxProofDocument): void {
    this.acceptingDoc.set({ declarationId, doc });
  }

  closeAcceptDocModal(): void {
    this.acceptingDoc.set(null);
  }

  async confirmAcceptDoc(): Promise<void> {
    const target = this.acceptingDoc();
    if (!target) return;
    this.acceptDocInProgress.set(true);
    try {
      await this.declarationService.reviewProofDocument(target.declarationId, target.doc.id, 'Accept', null);
      this.proofsByDeclaration.update(m => ({
        ...m,
        [target.declarationId]: m[target.declarationId].map(d =>
          d.id === target.doc.id ? { ...d, reviewStatus: 'Accepted' as const, reviewedAt: new Date().toISOString(), rejectionNote: null } : d
        ),
      }));
      this.toast.success(`Accepted ${this.proofCategoryLabel(target.doc.category)}.`);
      this.closeAcceptDocModal();
    } catch {
      this.toast.error('Could not accept this document.');
    } finally {
      this.acceptDocInProgress.set(false);
    }
  }

  openRejectDocModal(declarationId: string, doc: TaxProofDocument): void {
    this.rejectDocNote.set('');
    this.rejectingDoc.set({ declarationId, doc });
  }

  closeRejectDocModal(): void {
    this.rejectingDoc.set(null);
  }

  async confirmRejectDoc(): Promise<void> {
    const target = this.rejectingDoc();
    if (!target) return;
    this.rejectingDocInProgress.set(true);
    try {
      await this.declarationService.reviewProofDocument(target.declarationId, target.doc.id, 'Reject', this.rejectDocNote().trim() || null);
      this.proofsByDeclaration.update(m => ({
        ...m,
        [target.declarationId]: m[target.declarationId].map(d =>
          d.id === target.doc.id ? { ...d, reviewStatus: 'Rejected' as const, reviewedAt: new Date().toISOString(), rejectionNote: this.rejectDocNote().trim() || null } : d
        ),
      }));
      this.toast.info(`Rejected ${this.proofCategoryLabel(target.doc.category)}.`);
      this.closeRejectDocModal();
    } catch {
      this.toast.error('Could not reject this document.');
    } finally {
      this.rejectingDocInProgress.set(false);
    }
  }

  docReviewTone(status: string): BadgeTone {
    if (status === 'Accepted') return 'success';
    if (status === 'Rejected') return 'danger';
    if (status === 'ResubmissionRequired') return 'warning';
    return 'neutral';
  }

  docReviewLabel(status: string): string {
    if (status === 'Accepted') return 'Accepted';
    if (status === 'Rejected') return 'Rejected';
    if (status === 'ResubmissionRequired') return 'Resubmit required';
    return 'Pending';
  }

  openResubmitDocModal(declarationId: string, doc: TaxProofDocument): void {
    this.resubmitDocNote.set('');
    this.resubmitDoc.set({ declarationId, doc });
  }

  closeResubmitDocModal(): void {
    this.resubmitDoc.set(null);
  }

  openDetail(declaration: EmployeeTaxDeclaration): void {
    this.router.navigate(['/payroll/tax-declarations', declaration.id]);
  }

  async confirmResubmitDoc(): Promise<void> {
    const target = this.resubmitDoc();
    if (!target) return;
    this.resubmitDocInProgress.set(true);
    try {
      await this.declarationService.reviewProofDocument(target.declarationId, target.doc.id, 'RequestResubmit', this.resubmitDocNote().trim() || null);
      this.proofsByDeclaration.update(m => ({
        ...m,
        [target.declarationId]: m[target.declarationId].map(d =>
          d.id === target.doc.id ? { ...d, reviewStatus: 'ResubmissionRequired' as const, reviewedAt: new Date().toISOString(), rejectionNote: this.resubmitDocNote().trim() || null } : d
        ),
      }));
      this.toast.info(`Requested resubmission for ${this.proofCategoryLabel(target.doc.category)}.`);
      this.closeResubmitDocModal();
    } catch {
      this.toast.error('Could not request resubmission for this document.');
    } finally {
      this.resubmitDocInProgress.set(false);
    }
  }
}
