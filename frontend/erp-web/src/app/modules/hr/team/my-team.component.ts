import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { HumanizeStatusPipe } from '../../../shared/pipes/humanize-status.pipe';
import { ToastService } from '../../../core/toast/toast.service';
import { Goal, Review } from '../../ess/ess.service';
import { SalaryRevisionRequest } from '../../payroll/salary-structures/salary-structure.service';
import { DirectReport, MyTeamService, TeamAttendanceRecord, TeamLeaveRequest } from './my-team.service';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

function todayIsoDate(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-my-team',
  standalone: true,
  imports: [
    CurrencyPipe,
    DatePipe,
    FormsModule,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    HumanizeStatusPipe,
    IconComponent,
    InputComponent,
    PageHeaderComponent,
    SelectComponent,
    SkeletonComponent,
    StatCardComponent,
  ],
  templateUrl: './my-team.component.html',
})
export class MyTeamComponent implements OnInit {
  private readonly myTeamService = inject(MyTeamService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  directReports = signal<DirectReport[]>([]);
  pendingLeave = signal<TeamLeaveRequest[]>([]);
  attendance = signal<TeamAttendanceRecord[]>([]);
  actingId = signal<string | null>(null);

  goals = signal<Goal[]>([]);
  reviews = signal<Review[]>([]);

  addingReview = signal(false);
  savingReview = signal(false);
  reviewForm = { employeeId: '', periodStart: '', periodEnd: '' };

  submittingReviewId = signal<string | null>(null);
  ratingDraft: Record<string, number> = {};
  commentsDraft: Record<string, string> = {};

  salaryRevisionsAvailable = signal(true);
  salaryRevisions = signal<SalaryRevisionRequest[]>([]);
  addingSalaryRevision = signal(false);
  savingSalaryRevision = signal(false);
  revisionForm = { employeeId: '', proposedBasic: 0, proposedHra: 0, proposedSpecialAllowance: 0, effectiveFrom: todayIsoDate(), reason: '' };

  checkedInTodayCount = computed(() => this.attendance().length);
  directReportOptions = computed(() =>
    this.directReports().map((r) => ({ value: r.id, label: `${r.firstName} ${r.lastName}` }))
  );

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [reports, pending, attendance, goals, reviews] = await Promise.all([
        this.myTeamService.getDirectReports(),
        this.myTeamService.getPendingLeave(),
        this.myTeamService.getAttendance(todayIsoDate()),
        this.myTeamService.getTeamGoals(),
        this.myTeamService.getTeamReviews(),
      ]);
      this.directReports.set(reports);
      this.pendingLeave.set(pending);
      this.attendance.set(attendance);
      this.goals.set(goals);
      this.reviews.set(reviews);
    } catch {
      this.toast.error('Could not load your team — you may not have any direct reports set up yet.');
    } finally {
      this.loading.set(false);
    }

    // Separate from the Promise.all above — an org without the Payroll module
    // active would otherwise fail the whole team load, not just this one card.
    try {
      this.salaryRevisions.set(await this.myTeamService.getMySalaryRevisions());
    } catch {
      this.salaryRevisionsAvailable.set(false);
    }
  }

  async approve(request: TeamLeaveRequest): Promise<void> {
    this.actingId.set(request.id);
    try {
      await this.myTeamService.approveLeave(request.id);
      this.toast.success(`Approved ${request.employeeName}'s ${request.leaveType.toLowerCase()} leave.`);
      this.pendingLeave.update((list) => list.filter((r) => r.id !== request.id));
    } catch {
      this.toast.error('Could not approve this request.');
    } finally {
      this.actingId.set(null);
    }
  }

  async reject(request: TeamLeaveRequest): Promise<void> {
    this.actingId.set(request.id);
    try {
      await this.myTeamService.rejectLeave(request.id);
      this.toast.info(`Rejected ${request.employeeName}'s ${request.leaveType.toLowerCase()} leave.`);
      this.pendingLeave.update((list) => list.filter((r) => r.id !== request.id));
    } catch {
      this.toast.error('Could not reject this request.');
    } finally {
      this.actingId.set(null);
    }
  }

  hasCheckedOut(record: TeamAttendanceRecord): boolean {
    return record.checkOutAt !== null;
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }

  goalStatusTone(status: string): BadgeTone {
    return status === 'Completed' ? 'success' : status === 'Cancelled' ? 'neutral' : 'warning';
  }

  async addReview(): Promise<void> {
    if (!this.reviewForm.employeeId || !this.reviewForm.periodStart || !this.reviewForm.periodEnd) return;

    this.savingReview.set(true);
    try {
      await this.myTeamService.createReview({
        employeeId: this.reviewForm.employeeId,
        periodStart: this.reviewForm.periodStart,
        periodEnd: this.reviewForm.periodEnd,
      });
      this.reviewForm = { employeeId: '', periodStart: '', periodEnd: '' };
      this.addingReview.set(false);
      this.reviews.set(await this.myTeamService.getTeamReviews());
      this.toast.success('Review created as a draft — fill in a rating and comments, then submit it.');
    } catch {
      this.toast.error('Could not create that review.');
    } finally {
      this.savingReview.set(false);
    }
  }

  async submitReview(review: Review): Promise<void> {
    const rating = this.ratingDraft[review.id];
    const comments = this.commentsDraft[review.id]?.trim();
    if (!rating || !comments) {
      this.toast.error('Give an overall rating and manager comments before submitting.');
      return;
    }

    this.submittingReviewId.set(review.id);
    try {
      await this.myTeamService.submitReview(review.id, { overallRating: rating, managerComments: comments });
      this.reviews.set(await this.myTeamService.getTeamReviews());
      this.toast.success(`Review for ${review.employeeName} submitted.`);
    } catch {
      this.toast.error('Could not submit this review.');
    } finally {
      this.submittingReviewId.set(null);
    }
  }

  reviewStatusTone(status: string): BadgeTone {
    return status === 'Acknowledged' ? 'success' : status === 'Submitted' ? 'warning' : 'neutral';
  }

  async addSalaryRevision(): Promise<void> {
    if (!this.revisionForm.employeeId || !this.revisionForm.reason.trim()) return;

    this.savingSalaryRevision.set(true);
    try {
      await this.myTeamService.requestSalaryRevision({
        employeeId: this.revisionForm.employeeId,
        proposedBasic: Number(this.revisionForm.proposedBasic),
        proposedHra: Number(this.revisionForm.proposedHra),
        proposedSpecialAllowance: Number(this.revisionForm.proposedSpecialAllowance),
        effectiveFrom: this.revisionForm.effectiveFrom,
        reason: this.revisionForm.reason.trim(),
      });
      this.revisionForm = { employeeId: '', proposedBasic: 0, proposedHra: 0, proposedSpecialAllowance: 0, effectiveFrom: todayIsoDate(), reason: '' };
      this.addingSalaryRevision.set(false);
      this.salaryRevisions.set(await this.myTeamService.getMySalaryRevisions());
      this.toast.success('Salary revision requested — an admin will review it.');
    } catch {
      this.toast.error('Could not submit this request — make sure the employee already has a salary structure set.');
    } finally {
      this.savingSalaryRevision.set(false);
    }
  }

  revisionStatusTone(status: string): BadgeTone {
    return status === 'Approved' ? 'success' : status === 'Rejected' ? 'danger' : 'warning';
  }
}
