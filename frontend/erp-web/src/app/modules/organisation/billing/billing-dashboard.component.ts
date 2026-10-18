import { DatePipe, CurrencyPipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { BillingService, BillingOverview } from './billing.service';

@Component({
  selector: 'app-billing-dashboard',
  standalone: true,
  imports: [DatePipe, CurrencyPipe, RouterLink, BadgeComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './billing-dashboard.component.html',
})
export class BillingDashboardComponent implements OnInit {
  private readonly billing = inject(BillingService);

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
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(v);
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
