import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { Employee } from '../hr/employees/employee.service';
import { EssService, ReimbursementClaim } from './ess.service';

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
  { value: 'Other', label: 'Other' },
];

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-my-reimbursements',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent],
  templateUrl: './my-reimbursements.component.html',
})
export class MyReimbursementsComponent implements OnInit {
  private readonly ess = inject(EssService);

  readonly categoryOptions = CATEGORY_OPTIONS;

  loading = signal(true);
  profile = signal<Employee | null>(null);
  claimsAvailable = signal(true);
  claims = signal<ReimbursementClaim[]>([]);

  showForm = signal(false);
  submitting = signal(false);
  formError = signal('');
  form = { category: 'Travel', amount: 0, claimDate: todayIso(), description: '' };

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

  async submit(): Promise<void> {
    this.formError.set('');
    if (!this.form.amount || !this.form.claimDate || !this.form.description.trim()) {
      this.formError.set('Fill in the amount, claim date, and a description.');
      return;
    }

    this.submitting.set(true);
    try {
      await this.ess.submitClaim({
        category: this.form.category,
        amount: this.form.amount,
        claimDate: this.form.claimDate,
        description: this.form.description.trim(),
      });
      this.form = { category: 'Travel', amount: 0, claimDate: todayIso(), description: '' };
      this.showForm.set(false);
      this.claims.set(await this.ess.getMyClaims());
    } catch (err) {
      this.formError.set(this.extractErrorMessage(err) ?? 'Could not submit this claim.');
    } finally {
      this.submitting.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
