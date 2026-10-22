import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '../../core/toast/toast.service';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Employee } from '../hr/employees/employee.service';
import { EssService, ReimbursementClaim, ReimbursementReceipt } from './ess.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Paid: 'neutral',
};

const CATEGORY_OPTIONS: SelectOption[] = [
  { value: 'Travel', label: 'Travel' },
  { value: 'Medical', label: 'Medical' },
  { value: 'Food', label: 'Food' },
  { value: 'Internet', label: 'Internet' },
  { value: 'MobileBill', label: 'Mobile Bill' },
  { value: 'Other', label: 'Other' },
];

const CATEGORY_LABELS: Record<string, string> = Object.fromEntries(CATEGORY_OPTIONS.map((o) => [o.value, o.label]));

// Local calendar date, not toISOString().slice(0, 10) — that round-trips
// through UTC and can shift the date back a day in a positive UTC-offset
// timezone (see attendance-admin.component.ts's toIso for the full writeup).
function todayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

const MAX_FILE_SIZE_BYTES = 10 * 1024 * 1024;
const ACCEPTED_FILE_TYPES = ['application/pdf', 'image/jpeg', 'image/png'];

@Component({
  selector: 'app-my-reimbursements',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent, OrgCurrencyPipe],
  templateUrl: './my-reimbursements.component.html',
})
export class MyReimbursementsComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  readonly categoryOptions = CATEGORY_OPTIONS;

  loading = signal(true);
  profile = signal<Employee | null>(null);
  claimsAvailable = signal(true);
  claims = signal<ReimbursementClaim[]>([]);

  readonly pendingCount = computed(() => this.claims().filter((c) => c.status === 'Pending').length);
  readonly approvedCount = computed(() => this.claims().filter((c) => c.status === 'Approved').length);
  readonly paidCount = computed(() => this.claims().filter((c) => c.status === 'Paid').length);
  readonly pendingAmount = computed(() =>
    this.claims().filter((c) => c.status === 'Pending').reduce((sum, c) => sum + c.amount, 0),
  );

  showAddModal = signal(false);
  submitting = signal(false);
  formError = signal('');
  form = { category: 'Travel', amount: 0, claimDate: todayIso(), description: '', invoiceNumber: '', billDate: todayIso() };

  pendingFiles = signal<File[]>([]);
  pendingFilesError = signal('');

  expandedClaimId = signal<string | null>(null);
  receiptsByClaim = signal<Record<string, ReimbursementReceipt[]>>({});
  uploadingReceiptFor = signal<string | null>(null);
  downloadingReceiptId = signal<string | null>(null);
  deletingReceiptId = signal<string | null>(null);
  receiptError = signal('');

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
    } catch {
      this.profile.set(null);
    }

    if (this.profile()) {
      try {
        this.claims.set(await this.ess.getMyClaims());
      } catch {
        this.claimsAvailable.set(false);
      }
    }

    this.loading.set(false);
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') return err.error.error;
    return null;
  }

  openAddModal(): void {
    this.form = { category: 'Travel', amount: 0, claimDate: todayIso(), description: '', invoiceNumber: '', billDate: todayIso() };
    this.pendingFiles.set([]);
    this.pendingFilesError.set('');
    this.formError.set('');
    this.showAddModal.set(true);
  }

  closeAddModal(): void {
    this.showAddModal.set(false);
  }

  onPendingFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;

    if (!ACCEPTED_FILE_TYPES.includes(file.type)) {
      this.pendingFilesError.set('Only PDF, JPG, and PNG files are supported.');
      return;
    }
    if (file.size > MAX_FILE_SIZE_BYTES) {
      this.pendingFilesError.set('Each file must be under 10 MB.');
      return;
    }

    this.pendingFilesError.set('');
    this.pendingFiles.update((files) => [...files, file]);
  }

  removePendingFile(file: File): void {
    this.pendingFiles.update((files) => files.filter((f) => f !== file));
  }

  async submit(): Promise<void> {
    this.formError.set('');
    if (!this.form.amount || !this.form.claimDate || !this.form.description.trim()) {
      this.formError.set('Fill in the amount, claim date, and a description.');
      return;
    }

    this.submitting.set(true);
    try {
      const claimId = await this.ess.submitClaim({
        category: this.form.category,
        amount: this.form.amount,
        claimDate: this.form.claimDate,
        description: this.form.description.trim(),
        invoiceNumber: this.form.invoiceNumber.trim() || undefined,
        billDate: this.form.billDate || undefined,
      });

      let failedUploads = 0;
      for (const file of this.pendingFiles()) {
        try {
          await this.ess.uploadClaimReceipt(claimId, file);
        } catch {
          failedUploads += 1;
        }
      }

      this.showAddModal.set(false);
      this.claims.set(await this.ess.getMyClaims());

      if (failedUploads > 0) {
        this.toast.error(`Claim submitted, but ${failedUploads} attachment${failedUploads > 1 ? 's' : ''} failed to upload.`);
      } else {
        this.toast.success('Claim submitted.');
      }
    } catch (err) {
      this.formError.set(this.extractErrorMessage(err) ?? 'Could not submit this claim.');
    } finally {
      this.submitting.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  categoryLabel(category: string): string {
    return CATEGORY_LABELS[category] ?? category;
  }

  receiptsFor(claim: ReimbursementClaim): ReimbursementReceipt[] {
    return this.receiptsByClaim()[claim.id] ?? [];
  }

  async toggleReceipts(claim: ReimbursementClaim): Promise<void> {
    if (this.expandedClaimId() === claim.id) {
      this.expandedClaimId.set(null);
      return;
    }

    this.expandedClaimId.set(claim.id);
    if (!this.receiptsByClaim()[claim.id]) {
      try {
        const receipts = await this.ess.getClaimReceipts(claim.id);
        this.receiptsByClaim.update((byClaim) => ({ ...byClaim, [claim.id]: receipts }));
      } catch {
        this.toast.error('Could not load receipts for this claim.');
      }
    }
  }

  async onReceiptFileSelected(event: Event, claim: ReimbursementClaim): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.receiptError.set('');
    this.uploadingReceiptFor.set(claim.id);
    try {
      await this.ess.uploadClaimReceipt(claim.id, file);
      const receipts = await this.ess.getClaimReceipts(claim.id);
      this.receiptsByClaim.update((byClaim) => ({ ...byClaim, [claim.id]: receipts }));
      this.toast.success('Receipt uploaded.');
    } catch {
      this.receiptError.set('Could not upload that receipt — check it is a PDF or image under 10 MB.');
    } finally {
      this.uploadingReceiptFor.set(null);
      input.value = '';
    }
  }

  async downloadReceipt(claim: ReimbursementClaim, receipt: ReimbursementReceipt): Promise<void> {
    this.downloadingReceiptId.set(receipt.id);
    try {
      await this.ess.downloadClaimReceipt(claim.id, receipt);
    } catch {
      this.toast.error('Could not download this receipt.');
    } finally {
      this.downloadingReceiptId.set(null);
    }
  }

  async deleteReceipt(claim: ReimbursementClaim, receipt: ReimbursementReceipt): Promise<void> {
    this.deletingReceiptId.set(receipt.id);
    try {
      await this.ess.deleteClaimReceipt(claim.id, receipt.id);
      this.receiptsByClaim.update((byClaim) => ({
        ...byClaim,
        [claim.id]: (byClaim[claim.id] ?? []).filter((r) => r.id !== receipt.id),
      }));
      this.toast.success('Receipt removed.');
    } catch {
      this.toast.error('Could not remove this receipt.');
    } finally {
      this.deletingReceiptId.set(null);
    }
  }

  formatFileSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }
}
