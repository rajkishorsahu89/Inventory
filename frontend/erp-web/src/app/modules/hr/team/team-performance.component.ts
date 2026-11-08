import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { MyTeamService, DirectReport } from './my-team.service';
import { Review } from '../../ess/ess.service';

interface MemberRow {
  member: DirectReport;
  review: Review | undefined;
}

@Component({
  selector: 'app-team-performance',
  standalone: true,
  imports: [DatePipe, BadgeComponent, EmptyStateComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent],
  templateUrl: './team-performance.component.html',
})
export class TeamPerformanceComponent implements OnInit {
  private readonly teamSvc = inject(MyTeamService);

  loading = signal(true);
  rows = signal<MemberRow[]>([]);

  search = signal('');

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.rows().filter(r =>
      `${r.member.firstName} ${r.member.lastName}`.toLowerCase().includes(q) ||
      (r.member.departmentName ?? '').toLowerCase().includes(q)
    );
  });

  reviewed = computed(() => this.rows().filter(r => r.review?.status === 'Submitted').length);

  statusTone(status: string | undefined): BadgeTone {
    if (!status) return 'neutral';
    if (status === 'Submitted') return 'success';
    if (status === 'InProgress') return 'primary';
    return 'neutral';
  }

  ratingLabel(rating: number | null | undefined): string {
    if (rating == null) return '—';
    if (rating >= 4.5) return 'Excellent';
    if (rating >= 3.5) return 'Good';
    if (rating >= 2.5) return 'Average';
    return 'Needs Improvement';
  }

  async ngOnInit(): Promise<void> {
    try {
      const [members, reviews] = await Promise.all([
        this.teamSvc.getDirectReports(),
        this.teamSvc.getTeamReviews(),
      ]);
      this.rows.set(members.map(m => ({
        member: m,
        review: reviews.find(r => r.employeeId === m.id),
      })));
    } finally {
      this.loading.set(false);
    }
  }
}
