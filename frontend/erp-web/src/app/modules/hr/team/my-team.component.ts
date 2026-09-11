import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ToastService } from '../../../core/toast/toast.service';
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
  imports: [DatePipe, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent],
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

  checkedInTodayCount = computed(() => this.attendance().length);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [reports, pending, attendance] = await Promise.all([
        this.myTeamService.getDirectReports(),
        this.myTeamService.getPendingLeave(),
        this.myTeamService.getAttendance(todayIsoDate()),
      ]);
      this.directReports.set(reports);
      this.pendingLeave.set(pending);
      this.attendance.set(attendance);
    } catch {
      this.toast.error('Could not load your team — you may not have any direct reports set up yet.');
    } finally {
      this.loading.set(false);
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
}
