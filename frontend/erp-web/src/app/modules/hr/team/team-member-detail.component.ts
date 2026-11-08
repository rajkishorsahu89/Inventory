import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AvatarComponent } from '../../../shared/components/avatar.component';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { TabItem, TabsComponent } from '../../../shared/components/tabs.component';
import { ToastService } from '../../../core/toast/toast.service';
import { TeamMemberDetail, TeamMemberGoal, TeamMemberReview, MyTeamService } from './my-team.service';

const LEAVE_TONES: Record<string, BadgeTone> = {
  Pending: 'warning', Approved: 'success', Rejected: 'danger', Cancelled: 'neutral',
};
const GOAL_TONES: Record<string, BadgeTone> = {
  Completed: 'success', InProgress: 'primary', NotStarted: 'neutral', Cancelled: 'neutral',
};
const REVIEW_TONES: Record<string, BadgeTone> = {
  Acknowledged: 'success', Submitted: 'warning', Draft: 'neutral',
};
const RATING_LABELS: Record<number, string> = {
  1: 'Needs improvement', 2: 'Below expectations', 3: 'Meets expectations',
  4: 'Exceeds expectations', 5: 'Outstanding',
};

const TABS: TabItem[] = [
  { id: 'overview', label: 'Overview', icon: 'home' },
  { id: 'leave', label: 'Leave', icon: 'calendar' },
  { id: 'attendance', label: 'Attendance', icon: 'clock' },
  { id: 'goals', label: 'Goals', icon: 'target' },
  { id: 'reviews', label: 'Reviews', icon: 'clipboard-list' },
];

@Component({
  selector: 'app-team-member-detail',
  standalone: true,
  imports: [
    DatePipe,
    RouterLink,
    AvatarComponent,
    BadgeComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    PageHeaderComponent,
    SkeletonComponent,
    TabsComponent,
  ],
  templateUrl: './team-member-detail.component.html',
})
export class TeamMemberDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly myTeamService = inject(MyTeamService);
  private readonly toast = inject(ToastService);

  readonly tabs = TABS;
  readonly ratingLabels = RATING_LABELS;

  loading = signal(true);
  detail = signal<TeamMemberDetail | null>(null);
  activeTab = signal('overview');

  get profile() { return this.detail()?.profile ?? null; }
  get fullName() {
    const p = this.profile;
    return p ? `${p.firstName} ${p.lastName}` : '';
  }

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id')!;
    try {
      this.detail.set(await this.myTeamService.getDirectReportDetail(id));
    } catch {
      this.toast.error('Could not load team member details.');
    } finally {
      this.loading.set(false);
    }
  }

  leaveTone(status: string): BadgeTone { return LEAVE_TONES[status] ?? 'neutral'; }
  goalTone(status: string): BadgeTone { return GOAL_TONES[status] ?? 'neutral'; }
  reviewTone(status: string): BadgeTone { return REVIEW_TONES[status] ?? 'neutral'; }
  goalLabel(status: string): string {
    return status === 'InProgress' ? 'In Progress' : status === 'NotStarted' ? 'Not Started' : status;
  }
  ratingLabel(r: number | null): string { return r ? (RATING_LABELS[r] ?? `${r}/5`) : '—'; }

  attendanceDays(month: number, year: number): number[] {
    return Array.from({ length: new Date(year, month, 0).getDate() }, (_, i) => i + 1);
  }

  checkedInDays(): Set<number> {
    const d = this.detail();
    if (!d) return new Set();
    const now = new Date();
    return new Set(
      d.recentAttendance
        .filter(a => { const dt = new Date(a.date); return dt.getMonth() === now.getMonth() && dt.getFullYear() === now.getFullYear(); })
        .map(a => new Date(a.date).getDate())
    );
  }

  pendingLeaveCount(): number {
    return this.detail()?.recentLeave.filter(l => l.status === 'Pending').length ?? 0;
  }
  approvedLeaveCount(): number {
    return this.detail()?.recentLeave.filter(l => l.status === 'Approved').length ?? 0;
  }
  activeGoalsCount(): number {
    return this.detail()?.goals.filter(g => g.status === 'InProgress').length ?? 0;
  }
  completedGoalsCount(): number {
    return this.detail()?.goals.filter(g => g.status === 'Completed').length ?? 0;
  }
}
