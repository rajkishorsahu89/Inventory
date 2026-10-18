import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { BillingService, BillingInvoice } from './billing.service';

@Component({
  selector: 'app-billing-invoices',
  standalone: true,
  imports: [DatePipe, BadgeComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './billing-invoices.component.html',
})
export class BillingInvoicesComponent implements OnInit {
  private readonly billing = inject(BillingService);

  loading = signal(true);
  invoices = signal<BillingInvoice[]>([]);

  async ngOnInit(): Promise<void> {
    try {
      this.invoices.set(await this.billing.getInvoices());
    } finally {
      this.loading.set(false);
    }
  }

  formatAmount(v: number): string {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(v);
  }

  statusTone(status: string): 'success' | 'warning' | 'danger' | 'neutral' {
    const tones: Record<string, 'success' | 'warning' | 'danger' | 'neutral'> = {
      Paid: 'success', Open: 'warning', Void: 'danger',
    };
    return tones[status] ?? 'neutral';
  }
}
