import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '../../core/toast/toast.service';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { Employee } from '../hr/employees/employee.service';
import { EmployeeCase, EssService } from './ess.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Open: 'warning',
  Resolved: 'success',
  Dismissed: 'neutral',
};

@Component({
  selector: 'app-my-cases',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, BadgeComponent, ButtonComponent, CardComponent,
    EmptyStateComponent, InputComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './my-cases.component.html',
})
export class MyCasesComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  profile = signal<Employee | null>(null);
  casesAvailable = signal(true);
  cases = signal<EmployeeCase[]>([]);

  showForm = signal(false);
  submitting = signal(false);
  formError = signal('');
  form = { description: '', relatedParty: '' };

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
    } catch {
      this.profile.set(null);
    }

    if (this.profile()) {
      try {
        this.cases.set(await this.ess.getMyCases());
      } catch {
        this.casesAvailable.set(false);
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
    if (!this.form.description.trim()) {
      this.formError.set('Describe what happened.');
      return;
    }

    this.submitting.set(true);
    try {
      await this.ess.raiseCase({
        description: this.form.description.trim(),
        relatedParty: this.form.relatedParty.trim() || null,
      });
      this.form = { description: '', relatedParty: '' };
      this.showForm.set(false);
      this.cases.set(await this.ess.getMyCases());
      this.toast.success('Your concern has been raised with HR.');
    } catch (err) {
      this.formError.set(this.extractErrorMessage(err) ?? 'Could not raise this concern.');
    } finally {
      this.submitting.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
