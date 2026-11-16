import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ConversationService, InboxAnalyticsDto } from './conversation.service';

@Component({
  selector: 'app-crm-inbox-reports',
  standalone: true,
  imports: [DatePipe, DecimalPipe, RouterLink, IconComponent, SkeletonComponent],
  templateUrl: './crm-inbox-reports.component.html',
})
export class CrmInboxReportsComponent implements OnInit {
  private readonly service = inject(ConversationService);

  readonly loading = signal(true);
  readonly data = signal<InboxAnalyticsDto | null>(null);
  readonly days = signal(30);

  readonly daysOptions = [1, 7, 14, 30, 60, 90];

  readonly maxDailyCount = computed(() => {
    const d = this.data();
    if (!d || d.dailyTrend.length === 0) return 1;
    return Math.max(...d.dailyTrend.map(x => x.count), 1);
  });

  readonly maxHourlyCount = computed(() => {
    const d = this.data();
    if (!d || d.hourlyHeatmap.length === 0) return 1;
    return Math.max(...d.hourlyHeatmap.map(x => x.count), 1);
  });

  readonly pendingConversations = computed(() => {
    const d = this.data();
    if (!d) return 0;
    return Math.max(0, d.totalConversations - d.openConversations - d.closedConversations);
  });

  readonly donutGradient = computed(() => {
    const d = this.data();
    if (!d || d.totalConversations === 0) return 'conic-gradient(#e2e8f0 0% 100%)';
    const total = d.totalConversations;
    const pending = Math.max(0, total - d.openConversations - d.closedConversations);
    const op = (d.openConversations / total) * 100;
    const pe = (pending / total) * 100;
    return `conic-gradient(#f59e0b 0% ${op}%, #6366f1 ${op}% ${op + pe}%, #22c55e ${op + pe}% 100%)`;
  });

  readonly peakHour = computed(() => {
    const d = this.data();
    if (!d || d.hourlyHeatmap.length === 0) return null;
    return d.hourlyHeatmap.reduce((best, h) => h.count > best.count ? h : best);
  });

  readonly peakDay = computed(() => {
    const d = this.data();
    if (!d || d.dailyTrend.length === 0) return null;
    return d.dailyTrend.reduce((best, p) => p.count > best.count ? p : best);
  });

  readonly topChannel = computed(() => {
    const d = this.data();
    if (!d || d.byChannel.length === 0) return null;
    return d.byChannel.reduce((best, c) => c.count > best.count ? c : best);
  });

  readonly avgPerDay = computed(() => {
    const d = this.data();
    if (!d || d.dailyTrend.length === 0) return 0;
    return d.dailyTrend.reduce((s, x) => s + x.count, 0) / d.dailyTrend.length;
  });

  readonly dayOfWeekData = computed(() => {
    const d = this.data();
    const names = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
    const counts = new Array(7).fill(0);
    if (d) {
      for (const point of d.dailyTrend) {
        counts[new Date(point.date).getDay()] += point.count;
      }
    }
    return names.map((name, i) => ({ name, count: counts[i] }));
  });

  readonly maxDayOfWeekCount = computed(() =>
    Math.max(...this.dayOfWeekData().map(d => d.count), 1),
  );

  ngOnInit(): void {
    this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      const result = await this.service.getAnalytics(this.days());
      this.data.set(result);
    } finally {
      this.loading.set(false);
    }
  }

  async changeDays(d: number): Promise<void> {
    this.days.set(d);
    await this.load();
  }

  barHeight(count: number, max: number): string {
    if (max === 0) return '0%';
    return `${Math.round((count / max) * 100)}%`;
  }

  hourLabel(h: number): string {
    if (h === 0) return '12a';
    if (h < 12) return `${h}a`;
    if (h === 12) return '12p';
    return `${h - 12}p`;
  }

  readonly Math = Math;

  channelColor(channel: string): string {
    switch (channel) {
      case 'WhatsApp': return '#25D366';
      case 'Instagram': return '#E1306C';
      default: return 'var(--color-primary)';
    }
  }
}
