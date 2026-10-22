import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { Employee } from '../hr/employees/employee.service';
import { IconName } from '../../shared/components/icon.component';
import { EssService, Loan } from './ess.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Active: 'success',
  Closed: 'neutral',
  Rejected: 'danger',
};

const STATUS_ICONS: Record<string, IconName> = {
  Pending: 'clock',
  Active: 'banknote',
  Closed: 'check-circle',
  Rejected: 'x-circle',
};

@Component({
  selector: 'app-my-loans',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, FormsModule, RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
    OrgCurrencyPipe],
  templateUrl: './my-loans.component.html',
})
export class MyLoansComponent implements OnInit {
  private readonly ess = inject(EssService);

  loading = signal(true);
  profile = signal<Employee | null>(null);
  loansAvailable = signal(true);
  loans = signal<Loan[]>([]);

  showModal = signal(false);
  submitting = signal(false);
  formError = signal('');
  form = { principalAmount: 0, monthlyEmi: 0, purpose: '' };

  activeLoans = computed(() => this.loans().filter((l) => l.status === 'Active'));
  totalOutstanding = computed(() => this.activeLoans().reduce((s, l) => s + l.outstandingBalance, 0));
  monthlyEmiBurden = computed(() => this.activeLoans().reduce((s, l) => s + l.monthlyEmi, 0));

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

  openModal(): void {
    this.form = { principalAmount: 0, monthlyEmi: 0, purpose: '' };
    this.formError.set('');
    this.showModal.set(true);
  }

  closeModal(): void {
    this.showModal.set(false);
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
      this.closeModal();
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

  statusIcon(status: string): IconName {
    return STATUS_ICONS[status] ?? 'banknote';
  }

  repaidPct(loan: Loan): number {
    if (!loan.principalAmount) return 0;
    const repaid = loan.principalAmount - loan.outstandingBalance;
    return Math.min(100, Math.max(0, (repaid / loan.principalAmount) * 100));
  }
}
