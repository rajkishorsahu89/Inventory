import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '../../../core/toast/toast.service';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { LaunchReviewCycleResult, ReviewCycleService } from './review-cycle.service';

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-review-cycles',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, ButtonComponent, CardComponent, IconComponent, InputComponent,
    PageHeaderComponent, StatCardComponent,
  ],
  templateUrl: './review-cycles.component.html',
})
export class ReviewCyclesComponent {
  private readonly reviewCycleService = inject(ReviewCycleService);
  private readonly toast = inject(ToastService);

  form = { periodStart: todayIso(), periodEnd: todayIso() };
  launching = signal(false);
  lastResult = signal<LaunchReviewCycleResult | null>(null);

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') return err.error.error;
    return null;
  }

  async launch(): Promise<void> {
    if (!this.form.periodStart || !this.form.periodEnd) return;

    this.launching.set(true);
    this.lastResult.set(null);
    try {
      const result = await this.reviewCycleService.launch(this.form);
      this.lastResult.set(result);
      this.toast.success(`Created ${result.created} review${result.created === 1 ? '' : 's'} for this cycle.`);
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not launch this review cycle.');
    } finally {
      this.launching.set(false);
    }
  }
}
