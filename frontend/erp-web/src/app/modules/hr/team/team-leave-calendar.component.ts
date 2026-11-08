import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { MyTeamService, TeamLeaveRequest } from './my-team.service';

const STATUS_TONE: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

@Component({
  selector: 'app-team-leave-calendar',
  standalone: true,
  imports: [DatePipe, BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent],
  templateUrl: './team-leave-calendar.component.html',
})
export class TeamLeaveCalendarComponent implements OnInit {
  private readonly teamSvc = inject(MyTeamService);

  loading = signal(true);
  leaves = signal<TeamLeaveRequest[]>([]);
  search = signal('');
  filter = signal<'all' | 'approved' | 'pending'>('all');

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    const f = this.filter();
    return this.leaves()
      .filter(l => {
        if (f === 'approved') return l.status === 'Approved';
        if (f === 'pending') return l.status === 'Pending';
        return true;
      })
      .filter(l =>
        l.employeeName.toLowerCase().includes(q) ||
        l.leaveType.toLowerCase().includes(q)
      )
      .sort((a, b) => a.startDate.localeCompare(b.startDate));
  });

  onLeaveToday = computed(() => {
    const today = new Date().toISOString().slice(0, 10);
    return this.leaves().filter(l =>
      l.status === 'Approved' && l.startDate <= today && l.endDate >= today
    ).length;
  });

  pendingCount = computed(() => this.leaves().filter(l => l.status === 'Pending').length);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.leaves.set(await this.teamSvc.getAllTeamLeave());
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(s: string): BadgeTone {
    return STATUS_TONE[s] ?? 'neutral';
  }

  days(start: string, end: string): number {
    const ms = new Date(end).getTime() - new Date(start).getTime();
    return Math.round(ms / 86400000) + 1;
  }

  setFilter(f: 'all' | 'approved' | 'pending'): void {
    this.filter.set(f);
  }
}
