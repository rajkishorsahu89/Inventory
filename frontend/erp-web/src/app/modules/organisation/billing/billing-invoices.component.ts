import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { BillingService, BillingInvoice } from './billing.service';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';

@Component({
  selector: 'app-billing-invoices',
  standalone: true,
  imports: [DatePipe, BadgeComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './billing-invoices.component.html',
})
export class BillingInvoicesComponent implements OnInit {
  private readonly billing = inject(BillingService);
  readonly orgCurrency = inject(OrgCurrencyService);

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
    return this.orgCurrency.symbol() + Math.round(v).toLocaleString();
  }

  statusTone(status: string): 'success' | 'warning' | 'danger' | 'neutral' {
    const tones: Record<string, 'success' | 'warning' | 'danger' | 'neutral'> = {
      Paid: 'success', Open: 'warning', Void: 'danger',
    };
    return tones[status] ?? 'neutral';
  }
}
