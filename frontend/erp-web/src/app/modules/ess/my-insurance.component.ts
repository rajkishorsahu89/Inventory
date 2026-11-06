import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { ToastService } from '../../core/toast/toast.service';
import { Employee } from '../hr/employees/employee.service';
import { EssService, InsuranceEnrollment, InsurancePlan } from './ess.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';

const STATUS_TONES: Record<string, BadgeTone> = {
  Active: 'success',
  Cancelled: 'neutral',
};

// Mirrors InsurancePlanType in ERP.Modules.Benefits.Domain — Health/Life/Accident
// are the only values the backend accepts, so this is a closed mapping, not a
// default fallback for arbitrary strings.
const TYPE_ICONS: Record<string, IconName> = {
  Health: 'shield-check',
  Life: 'shield',
  Accident: 'alert-circle',
};

const TYPE_ICON_CLASSES: Record<string, string> = {
  Health: 'bg-success-bg text-success',
  Life: 'bg-primary-bg text-primary',
  Accident: 'bg-warning-bg text-warning',
};

@Component({
  selector: 'app-my-insurance',
  standalone: true,
  imports: [
    CurrencyPipe, DatePipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent,
    OrgCurrencyPipe],
  templateUrl: './my-insurance.component.html',
})
export class MyInsuranceComponent implements OnInit {
  private readonly ess = inject(EssService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  profile = signal<Employee | null>(null);
  insuranceAvailable = signal(true);
  plans = signal<InsurancePlan[]>([]);
  enrollments = signal<InsuranceEnrollment[]>([]);
  actingPlanId = signal<string | null>(null);
  actingEnrollmentId = signal<string | null>(null);
  cancelTarget = signal<InsuranceEnrollment | null>(null);

  // A plan already actively enrolled in shouldn't also show an "Enrol" button —
  // the enrollments list below is where you'd cancel it instead.
  enrolledPlanIds = computed(() => new Set(this.enrollments().filter((e) => e.status === 'Active').map((e) => e.planId)));

  activeEnrollments = computed(() => this.enrollments().filter((e) => e.status === 'Active'));
  monthlyPremiumTotal = computed(() => this.activeEnrollments().reduce((sum, e) => sum + e.monthlyPremium, 0));

  // Enrollments don't carry coverageAmount themselves — only the plan does —
  // so this looks each active enrollment's plan up by id. A plan that's since
  // been deactivated/removed just contributes 0 rather than breaking the total.
  private readonly coverageByPlanId = computed(() => new Map(this.plans().map((p) => [p.id, p.coverageAmount])));
  totalCoverage = computed(() =>
    this.activeEnrollments().reduce((sum, e) => sum + (this.coverageByPlanId().get(e.planId) ?? 0), 0),
  );

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.profile.set(await this.ess.getMyProfile());
    } catch {
      this.profile.set(null);
    }

    if (this.profile()) {
      try {
        const [plans, enrollments] = await Promise.all([this.ess.getInsurancePlans(), this.ess.getMyInsuranceEnrollments()]);
        this.plans.set(plans);
        this.enrollments.set(enrollments);
      } catch {
        this.insuranceAvailable.set(false);
      }
    }

    this.loading.set(false);
  }

  async enrol(plan: InsurancePlan): Promise<void> {
    this.actingPlanId.set(plan.id);
    try {
      await this.ess.enrolInInsurance(plan.id);
      this.enrollments.set(await this.ess.getMyInsuranceEnrollments());
      this.toast.success(`Enrolled in ${plan.name}.`);
    } catch {
      this.toast.error('Could not enrol in this plan.');
    } finally {
      this.actingPlanId.set(null);
    }
  }

  confirmCancel(enrollment: InsuranceEnrollment): void {
    this.cancelTarget.set(enrollment);
  }

  dismissCancel(): void {
    this.cancelTarget.set(null);
  }

  async cancel(): Promise<void> {
    const enrollment = this.cancelTarget();
    if (!enrollment) return;
    this.cancelTarget.set(null);
    this.actingEnrollmentId.set(enrollment.id);
    try {
      await this.ess.cancelInsuranceEnrollment(enrollment.id);
      this.enrollments.set(await this.ess.getMyInsuranceEnrollments());
      this.toast.info(`Cancelled your ${enrollment.planName} enrollment.`);
    } catch {
      this.toast.error('Could not cancel this enrollment.');
    } finally {
      this.actingEnrollmentId.set(null);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  typeIcon(type: string): IconName {
    return TYPE_ICONS[type] ?? 'shield';
  }

  typeIconClasses(type: string): string {
    return `flex size-10 shrink-0 items-center justify-center rounded-xl ${TYPE_ICON_CLASSES[type] ?? 'bg-primary-bg text-primary'}`;
  }
}
