import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { EntitledModulesStore } from '../../../core/modules/entitled-modules.store';
import { MODULE_TONE_TINT_CLASSES } from '../../../core/modules/module-registry';
import { Subscription, SubscriptionService } from '../../../core/organisation/subscription.service';

// Same tone-per-status convention as the Admin Portal's own subscription card
// (organisation-detail.component in erp-admin) — kept in sync deliberately so
// a status doesn't read as a different severity depending on which app shows it.
const STATUS_TONES: Record<string, BadgeTone> = {
  Active: 'success',
  Trial: 'primary',
  PastDue: 'warning',
  Expired: 'danger',
  Cancelled: 'danger',
};

// Only one plan exists in PlanCatalog today (see ERP.Platform/Subscriptions/PlanCatalog.cs),
// but this org-facing page shouldn't break or show a raw code if a second one is
// ever added and this mapping isn't updated — falls back to the code itself.
const PLAN_DISPLAY_NAMES: Record<string, string> = {
  HRMS_ENTERPRISE: 'HRMS Enterprise',
};

const MS_PER_DAY = 24 * 60 * 60 * 1000;

@Component({
  selector: 'app-plan',
  standalone: true,
  imports: [DatePipe, BadgeComponent, CardComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './plan.component.html',
})
export class PlanComponent implements OnInit {
  private readonly subscriptionService = inject(SubscriptionService);
  protected readonly entitledModules = inject(EntitledModulesStore);

  readonly breadcrumbs = [{ label: 'Organization' }];
  readonly tintClasses = MODULE_TONE_TINT_CLASSES;

  loading = signal(true);
  subscription = signal<Subscription | null>(null);

  planName = computed(() => {
    const code = this.subscription()?.planCode;
    return code ? (PLAN_DISPLAY_NAMES[code] ?? code) : '—';
  });

  trialDaysRemaining = computed(() => {
    const sub = this.subscription();
    if (!sub?.trialEndsAt) return 0;
    return Math.max(0, Math.ceil((new Date(sub.trialEndsAt).getTime() - Date.now()) / MS_PER_DAY));
  });

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [subscription] = await Promise.all([this.subscriptionService.getSubscription(), this.entitledModules.ensureLoaded()]);
      this.subscription.set(subscription);
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
