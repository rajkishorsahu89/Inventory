import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Employee, EmployeeService } from '../../hr/employees/employee.service';
import { financialYearDisplay } from '../tax-slabs/tax-slab.service';
import { DeclarationTaxComputation, EmployeeTaxDeclaration, ProofSubmissionStatus, TaxDeclarationService, TaxProofDocument } from './tax-declaration.service';
import { OrgCurrencyPipe } from '../../../shared/pipes/org-currency.pipe';
import { InputComponent } from '../../../shared/components/input.component';

const STATUS_TONES: Record<string, BadgeTone> = {
  Submitted: 'warning',
  Verified: 'success',
  Rejected: 'danger',
};

@Component({
  selector: 'app-tax-declaration-detail',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, OrgCurrencyPipe, InputComponent,
  ],
  templateUrl: './tax-declaration-detail.component.html',
})
export class TaxDeclarationDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly declarationService = inject(TaxDeclarationService);
  private readonly employeeService = inject(EmployeeService);
  private readonly toast = inject(ToastService);
  private readonly sanitizer = inject(DomSanitizer);

  readonly breadcrumbs = [{ label: 'Payroll' }, { label: 'Tax Declarations', url: '/payroll/tax-declarations' }];

  declaration = signal<EmployeeTaxDeclaration | null>(null);
  employee = signal<Employee | null>(null);
  loading = signal(true);

  proofDocuments = signal<TaxProofDocument[]>([]);
  proofSubmission = signal<ProofSubmissionStatus | null>(null);
  loadingProofs = signal(false);

  taxComputation = signal<DeclarationTaxComputation | null>(null);
  loadingTax = signal(false);

  // Verify modal
  verifyingDeclaration = signal(false);
  verifying = signal(false);

  // Reject modal
  rejectingDeclaration = signal(false);
  rejectionReason = signal('');
  rejecting = signal(false);

  // Approve proof modal
  approvingProof = signal(false);
  approvingProofInProgress = signal(false);

  // Request resubmission modal
  requestingResubmission = signal(false);
  resubmissionNotes = signal('');
  requestingResubmissionInProgress = signal(false);

  // Per-document preview
  previewDoc = signal<TaxProofDocument | null>(null);
  previewBlobUrl = signal<string | null>(null);
  previewLoading = signal(false);
  previewSafeUrl = computed<SafeResourceUrl | null>(() => {
    const url = this.previewBlobUrl();
    return url ? this.sanitizer.bypassSecurityTrustResourceUrl(url) : null;
  });

  // Per-document accept
  acceptingDoc = signal<TaxProofDocument | null>(null);
  acceptDocInProgress = signal(false);

  // Per-document reject
  rejectingDoc = signal<TaxProofDocument | null>(null);
  rejectDocNote = signal('');
  rejectingDocInProgress = signal(false);

  // Per-document resubmit
  resubmitDoc = signal<TaxProofDocument | null>(null);
  resubmitDocNote = signal('');
  resubmitDocInProgress = signal(false);

  employeeName = computed(() => {
    const e = this.employee();
    return e ? `${e.firstName} ${e.lastName}` : 'Unknown employee';
  });

  employeeCode = computed(() => this.employee()?.employeeCode ?? null);

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.loading.set(true);
    try {
      const [declaration, employees] = await Promise.all([
        this.declarationService.getById(id),
        this.employeeService.getAll(),
      ]);
      if (!declaration) {
        this.toast.error('Declaration not found.');
        this.router.navigate(['/payroll/tax-declarations']);
        return;
      }
      this.declaration.set(declaration);
      this.employee.set(employees.find(e => e.id === declaration.employeeId) ?? null);
    } finally {
      this.loading.set(false);
    }
    await this.loadProofs();
  }

  private async loadProofs(): Promise<void> {
    const decl = this.declaration();
    if (!decl) return;
    this.loadingProofs.set(true);
    this.loadingTax.set(true);
    try {
      const [docs, submission, taxComp] = await Promise.all([
        this.declarationService.getProofDocuments(decl.id),
        this.declarationService.getProofSubmission(decl.id),
        this.declarationService.getTaxComputation(decl.id),
      ]);
      this.proofDocuments.set(docs);
      this.proofSubmission.set(submission);
      this.taxComputation.set(taxComp);
    } finally {
      this.loadingProofs.set(false);
      this.loadingTax.set(false);
    }
  }

  financialYearLabel(startYear: number): string {
    return `FY ${financialYearDisplay(startYear)}`;
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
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

  proofCategoryLabel(category: string): string {
    return category.replace(/_/g, ' ').replace(/\b\w/g, c => c.toUpperCase());
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  downloadProof(doc: TaxProofDocument): void {
    const decl = this.declaration();
    if (decl) this.declarationService.downloadProofDocument(decl.id, doc.id, doc.fileName);
  }

  // ── Verify / Reject ────────────────────────────────────────────────────────

  async confirmVerify(): Promise<void> {
    const decl = this.declaration();
    if (!decl) return;
    this.verifying.set(true);
    try {
      await this.declarationService.verify(decl.id);
      this.declaration.update(d => d ? { ...d, status: 'Verified' } : d);
      this.toast.success(`Verified ${this.employeeName()}'s declaration.`);
      this.verifyingDeclaration.set(false);
    } catch {
      this.toast.error('Could not verify this declaration.');
    } finally {
      this.verifying.set(false);
    }
  }

  async confirmReject(): Promise<void> {
    const decl = this.declaration();
    if (!decl) return;
    this.rejecting.set(true);
    try {
      await this.declarationService.reject(decl.id, this.rejectionReason().trim() || null);
      this.declaration.update(d => d ? { ...d, status: 'Rejected', rejectionReason: this.rejectionReason().trim() || null } : d);
      this.toast.info(`Rejected ${this.employeeName()}'s declaration.`);
      this.rejectingDeclaration.set(false);
    } catch {
      this.toast.error('Could not reject this declaration.');
    } finally {
      this.rejecting.set(false);
    }
  }

  // ── Proof submission ───────────────────────────────────────────────────────

  async confirmApproveProof(): Promise<void> {
    const decl = this.declaration();
    if (!decl) return;
    this.approvingProofInProgress.set(true);
    try {
      await this.declarationService.approveProofSubmission(decl.id);
      this.proofSubmission.update(s => s ? { ...s, status: 'Approved', reviewedAt: new Date().toISOString(), reviewNotes: null } : s);
      this.toast.success(`Approved proof documents for ${this.employeeName()}.`);
      this.approvingProof.set(false);
    } catch {
      this.toast.error('Could not approve proof submission.');
    } finally {
      this.approvingProofInProgress.set(false);
    }
  }

  async confirmRequestResubmission(): Promise<void> {
    const decl = this.declaration();
    if (!decl) return;
    this.requestingResubmissionInProgress.set(true);
    try {
      await this.declarationService.requestProofResubmission(decl.id, this.resubmissionNotes().trim() || null);
      this.proofSubmission.update(s => s ? { ...s, status: 'ResubmissionRequired', reviewedAt: new Date().toISOString(), reviewNotes: this.resubmissionNotes().trim() || null } : s);
      this.toast.info(`Requested resubmission from ${this.employeeName()}.`);
      this.requestingResubmission.set(false);
    } catch {
      this.toast.error('Could not request resubmission.');
    } finally {
      this.requestingResubmissionInProgress.set(false);
    }
  }

  // ── Per-document preview ───────────────────────────────────────────────────

  async openPreview(doc: TaxProofDocument): Promise<void> {
    const decl = this.declaration();
    if (!decl) return;
    this.previewDoc.set(doc);
    this.previewBlobUrl.set(null);
    this.previewLoading.set(true);
    try {
      const url = await this.declarationService.getProofDocumentBlobUrl(decl.id, doc.id);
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
    return !!this.previewDoc()?.contentType.startsWith('image/');
  }

  // ── Per-document accept / reject / resubmit ────────────────────────────────

  async confirmAcceptDoc(): Promise<void> {
    const decl = this.declaration();
    const doc = this.acceptingDoc();
    if (!decl || !doc) return;
    this.acceptDocInProgress.set(true);
    try {
      await this.declarationService.reviewProofDocument(decl.id, doc.id, 'Accept', null);
      this.proofDocuments.update(docs => docs.map(d =>
        d.id === doc.id ? { ...d, reviewStatus: 'Accepted' as const, reviewedAt: new Date().toISOString(), rejectionNote: null } : d
      ));
      this.toast.success(`Accepted ${this.proofCategoryLabel(doc.category)}.`);
      this.acceptingDoc.set(null);
    } catch {
      this.toast.error('Could not accept this document.');
    } finally {
      this.acceptDocInProgress.set(false);
    }
  }

  async confirmRejectDoc(): Promise<void> {
    const decl = this.declaration();
    const doc = this.rejectingDoc();
    if (!decl || !doc) return;
    this.rejectingDocInProgress.set(true);
    try {
      await this.declarationService.reviewProofDocument(decl.id, doc.id, 'Reject', this.rejectDocNote().trim() || null);
      this.proofDocuments.update(docs => docs.map(d =>
        d.id === doc.id ? { ...d, reviewStatus: 'Rejected' as const, reviewedAt: new Date().toISOString(), rejectionNote: this.rejectDocNote().trim() || null } : d
      ));
      this.toast.info(`Rejected ${this.proofCategoryLabel(doc.category)}.`);
      this.rejectingDoc.set(null);
    } catch {
      this.toast.error('Could not reject this document.');
    } finally {
      this.rejectingDocInProgress.set(false);
    }
  }

  async confirmResubmitDoc(): Promise<void> {
    const decl = this.declaration();
    const doc = this.resubmitDoc();
    if (!decl || !doc) return;
    this.resubmitDocInProgress.set(true);
    try {
      await this.declarationService.reviewProofDocument(decl.id, doc.id, 'RequestResubmit', this.resubmitDocNote().trim() || null);
      this.proofDocuments.update(docs => docs.map(d =>
        d.id === doc.id ? { ...d, reviewStatus: 'ResubmissionRequired' as const, reviewedAt: new Date().toISOString(), rejectionNote: this.resubmitDocNote().trim() || null } : d
      ));
      this.toast.info(`Requested resubmission for ${this.proofCategoryLabel(doc.category)}.`);
      this.resubmitDoc.set(null);
    } catch {
      this.toast.error('Could not request resubmission for this document.');
    } finally {
      this.resubmitDocInProgress.set(false);
    }
  }
}
