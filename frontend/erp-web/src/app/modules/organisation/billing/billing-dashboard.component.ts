import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { BillingService, BillingOverview } from './billing.service';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';

@Component({
  selector: 'app-billing-dashboard',
  standalone: true,
  imports: [DatePipe, RouterLink, BadgeComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './billing-dashboard.component.html',
})
export class BillingDashboardComponent implements OnInit {
  private readonly billing = inject(BillingService);
  readonly orgCurrency = inject(OrgCurrencyService);

  loading = signal(true);
  overview = signal<BillingOverview | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      this.overview.set(await this.billing.getOverview());
    } finally {
      this.loading.set(false);
    }
  }

  formatAmount(v: number): string {
    return this.orgCurrency.symbol() + Math.round(v).toLocaleString();
  }

  statusTone(status: string): 'success' | 'primary' | 'warning' | 'danger' | 'neutral' {
    const tones: Record<string, 'success' | 'primary' | 'warning' | 'danger' | 'neutral'> = {
      Active: 'success', Trial: 'primary', PastDue: 'warning', Expired: 'danger', Cancelled: 'danger',
    };
    return tones[status] ?? 'neutral';
  }

  invoiceStatusTone(status: string): 'success' | 'warning' | 'danger' | 'neutral' {
    const tones: Record<string, 'success' | 'warning' | 'danger' | 'neutral'> = {
      Paid: 'success', Open: 'warning', Void: 'danger',
    };
    return tones[status] ?? 'neutral';
  }
}
