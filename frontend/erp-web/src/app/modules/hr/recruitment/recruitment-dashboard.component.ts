import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import {
  ApplicationSourceSummary,
  Candidate,
  JobApplication,
  JobPosting,
  RecruitmentService,
} from './recruitment.service';

const POSTING_STATUS_TONES: Record<string, BadgeTone> = {
  Open: 'success',
  Closed: 'neutral',
};

const STAGE_ORDER = ['Applied', 'Screening', 'Interview', 'Offer', 'Hired'];
const STAGE_COLORS = ['#9498b0', '#4f46e5', '#d97706', '#7c3aed', '#16a34a'];

const SOURCE_PALETTE = ['#4f46e5', '#16a34a', '#d97706', '#7c3aed', '#0ea5e9', '#db2777'];

@Component({
  selector: 'app-recruitment-dashboard',
  standalone: true,
  imports: [
    RouterLink,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, BaseChartDirective,
  ],
  templateUrl: './recruitment-dashboard.component.html',
})
export class RecruitmentDashboardComponent implements OnInit {
  private readonly recruitmentService = inject(RecruitmentService);

  loading = signal(true);
  loadingApplications = signal(false);

  postings = signal<JobPosting[]>([]);
  candidates = signal<Candidate[]>([]);
  sourceSummary = signal<ApplicationSourceSummary[]>([]);
  allApplications = signal<JobApplication[]>([]);

  readonly stageOrder = STAGE_ORDER;
  readonly postingTones = POSTING_STATUS_TONES;

  readonly openPostings = computed(() => this.postings().filter((p) => p.status === 'Open'));
  readonly totalApplicants = computed(() => this.postings().reduce((s, p) => s + p.applicationCount, 0));
  readonly totalHired = computed(() => this.sourceSummary().reduce((s, r) => s + r.hiredCount, 0));
  readonly openPositions = computed(() => this.openPostings().reduce((s, p) => s + p.positionsCount, 0));

  // Hiring funnel — aggregate stage counts across all loaded applications
  readonly funnelCounts = computed(() => {
    const counts = new Map<string, number>(STAGE_ORDER.map((s) => [s, 0]));
    for (const a of this.allApplications()) {
      if (counts.has(a.stage)) counts.set(a.stage, (counts.get(a.stage) ?? 0) + 1);
    }
    return STAGE_ORDER.map((s) => ({ stage: s, count: counts.get(s) ?? 0 }));
  });

  readonly hasFunnelData = computed(() => this.allApplications().length > 0);

  readonly funnelChartData = computed<ChartData<'bar'>>(() => ({
    labels: STAGE_ORDER,
    datasets: [{
      label: 'Candidates',
      data: STAGE_ORDER.map((_, i) => this.funnelCounts()[i].count),
      backgroundColor: STAGE_COLORS,
      borderRadius: 6,
      maxBarThickness: 48,
    }],
  }));

  readonly funnelChartOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false }, tooltip: { callbacks: { label: (ctx) => ` ${ctx.parsed.y} candidates` } } },
    scales: {
      y: { ticks: { stepSize: 1, precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' } },
      x: { grid: { display: false } },
    },
  };

  readonly sourceChartData = computed<ChartData<'doughnut'>>(() => {
    const entries = [...this.sourceSummary()].sort((a, b) => b.totalApplications - a.totalApplications);
    return {
      labels: entries.map((s) => s.source),
      datasets: [{
        data: entries.map((s) => s.totalApplications),
        backgroundColor: entries.map((_, i) => SOURCE_PALETTE[i % SOURCE_PALETTE.length]),
        borderWidth: 0, hoverOffset: 6,
      }],
    };
  });

  readonly sourceChartOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true, maintainAspectRatio: false, cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  };

  readonly hasSourceData = computed(() => this.sourceSummary().length > 0);

  readonly topPostings = computed(() =>
    [...this.openPostings()].sort((a, b) => b.applicationCount - a.applicationCount).slice(0, 8),
  );

  async ngOnInit(): Promise<void> {
    const [postings, candidates, sourceSummary] = await Promise.allSettled([
      this.recruitmentService.getJobPostings(),
      this.recruitmentService.getCandidates(),
      this.recruitmentService.getSourceSummary(),
    ]);

    if (postings.status === 'fulfilled') this.postings.set(postings.value);
    if (candidates.status === 'fulfilled') this.candidates.set(candidates.value);
    if (sourceSummary.status === 'fulfilled') this.sourceSummary.set(sourceSummary.value);
    this.loading.set(false);

    // Load applications for open postings in background to build funnel
    const openIds = this.openPostings().map((p) => p.id);
    if (openIds.length > 0) {
      this.loadingApplications.set(true);
      try {
        const results = await Promise.all(openIds.map((id) => this.recruitmentService.getApplications(id)));
        this.allApplications.set(results.flat());
      } catch { /* silent */ } finally {
        this.loadingApplications.set(false);
      }
    }
  }

  stageTone(stage: string): BadgeTone {
    return POSTING_STATUS_TONES[stage] ?? 'neutral';
  }
}
