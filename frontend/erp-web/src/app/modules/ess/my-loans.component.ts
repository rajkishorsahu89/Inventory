import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { Employee } from '../hr/employees/employee.service';
import { EssService, Loan } from './ess.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Active: 'success',
  Closed: 'neutral',
  Rejected: 'danger',
};

@Component({
  selector: 'app-my-loans',
  standalone: true,
  imports: [CurrencyPipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './my-loans.component.html',
})
export class MyLoansComponent implements OnInit {
  private readonly ess = inject(EssService);

  loading = signal(true);
  profile = signal<Employee | null>(null);
  loansAvailable = signal(true);
  loans = signal<Loan[]>([]);

  showForm = signal(false);
  submitting = signal(false);
  formError = signal('');
  form = { principalAmount: 0, monthlyEmi: 0, purpose: '' };

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
    } catch {
      this.profile.set(null);
    }

    if (this.profile()) {
      try {
        this.loans.set(await this.ess.getMyLoans());
      } catch {
        this.loansAvailable.set(false);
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
    if (!this.form.principalAmount || !this.form.monthlyEmi || !this.form.purpose.trim()) {
      this.formError.set('Fill in the principal amount, monthly EMI, and a purpose.');
      return;
    }

    this.submitting.set(true);
    try {
      await this.ess.requestLoan({
        principalAmount: this.form.principalAmount,
        monthlyEmi: this.form.monthlyEmi,
        purpose: this.form.purpose.trim(),
      });
      this.form = { principalAmount: 0, monthlyEmi: 0, purpose: '' };
      this.showForm.set(false);
      this.loans.set(await this.ess.getMyLoans());
    } catch (err) {
      this.formError.set(this.extractErrorMessage(err) ?? 'Could not submit this loan request.');
    } finally {
      this.submitting.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
