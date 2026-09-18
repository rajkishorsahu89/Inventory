import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { Employee } from '../hr/employees/employee.service';
import { EssService, InsuranceEnrollment, InsurancePlan } from './ess.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Active: 'success',
  Cancelled: 'neutral',
};

@Component({
  selector: 'app-my-insurance',
  standalone: true,
  imports: [CurrencyPipe, RouterLink, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, PageHeaderComponent, SkeletonComponent],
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

  // A plan already actively enrolled in shouldn't also show an "Enrol" button —
  // the enrollments list below is where you'd cancel it instead.
  enrolledPlanIds = computed(() => new Set(this.enrollments().filter((e) => e.status === 'Active').map((e) => e.planId)));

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

  async cancel(enrollment: InsuranceEnrollment): Promise<void> {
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
}
