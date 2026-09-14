import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { PayrollRunService, PayrollRunSummary } from './payroll-run.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Draft: 'warning',
  Completed: 'success',
  Reversed: 'danger',
};

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

@Component({
  selector: 'app-payroll-runs',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './payroll-runs.component.html',
})
export class PayrollRunsComponent implements OnInit {
  private readonly payrollRunService = inject(PayrollRunService);

  runs = signal<PayrollRunSummary[]>([]);
  loading = signal(true);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.runs.set(await this.payrollRunService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  monthName(month: number): string {
    return MONTH_NAMES[month - 1] ?? String(month);
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
