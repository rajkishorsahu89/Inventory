import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AdminService, OrganisationSummary, PlatformStats } from '../../core/admin/admin.service';

export interface DonutSegment {
  label: string;
  count: number;
  color: string;
  bgClass: string;
  textClass: string;
  dashArray: string;
  dashOffset: number;
}

const CIRCUMFERENCE = 2 * Math.PI * 40; // r=40

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [DatePipe, DecimalPipe, RouterLink],
  templateUrl: './dashboard.component.html',
})
export class DashboardComponent implements OnInit {
  private readonly adminService = inject(AdminService);

  readonly today = new Date();
  loading = signal(true);
  error = signal<string | null>(null);
  stats = signal<PlatformStats | null>(null);
  recentOrgs = signal<OrganisationSummary[]>([]);

  readonly donutSegments = computed<DonutSegment[]>(() => {
    const s = this.stats();
    if (!s || s.totalOrgs === 0) return [];

    const segments = [
      { label: 'Trial', count: s.trialCount, color: '#4f46e5', bgClass: 'bg-primary', textClass: 'text-primary' },
      { label: 'Active', count: s.activeCount, color: '#16a34a', bgClass: 'bg-success', textClass: 'text-success' },
      { label: 'Past Due', count: s.pastDueCount, color: '#d97706', bgClass: 'bg-warning', textClass: 'text-warning' },
      { label: 'Expired', count: s.expiredCount, color: '#9a9db0', bgClass: 'bg-[#9a9db0]', textClass: 'text-fg-muted' },
      { label: 'Cancelled', count: s.cancelledCount, color: '#dc2626', bgClass: 'bg-danger', textClass: 'text-danger' },
    ];

    let accumulated = 0;
    return segments.map((seg) => {
      const fraction = seg.count / s.totalOrgs;
      const dashArray = `${fraction * CIRCUMFERENCE} ${CIRCUMFERENCE}`;
      const dashOffset = CIRCUMFERENCE - accumulated * CIRCUMFERENCE;
      accumulated += fraction;
      return { ...seg, dashArray, dashOffset };
    });
  });

  async ngOnInit(): Promise<void> {
    try {
      const [stats, orgs] = await Promise.all([
        this.adminService.getStats(),
        this.adminService.listOrganisations('', 1, 5),
      ]);
      this.stats.set(stats);
      this.recentOrgs.set(orgs.items);
    } catch {
      this.error.set('Could not load dashboard data. Check your session or API connection.');
    } finally {
      this.loading.set(false);
    }
  }
}
