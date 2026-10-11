import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ChartConfiguration, ChartData } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { AiInsightBarComponent } from '../../../shared/components/ai-insight-bar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Contact, ContactService } from '../contacts/contact.service';
import { Lead, LeadService } from '../leads/lead.service';
import { Opportunity, OpportunityService } from '../opportunities/opportunity.service';
import { CrmActivity, CrmActivityService } from './crm-activity.service';

const TYPE_CHART_COLORS: Record<string, string> = {
  Call: '#0ea5e9',
  Email: '#4f46e5',
  Meeting: '#16a34a',
  Note: '#d97706',
};

function toLocalDateTimeInputValue(date: Date): string {
  const pad = (n: number) => n.toString().padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

const ACTIVITY_TYPE_OPTIONS: SelectOption[] = [
  { value: 'Call', label: 'Call' },
  { value: 'Email', label: 'Email' },
  { value: 'Meeting', label: 'Meeting' },
  { value: 'Note', label: 'Note' },
];

const ENTITY_TYPE_OPTIONS: SelectOption[] = [
  { value: 'lead', label: 'Lead' },
  { value: 'opportunity', label: 'Opportunity' },
  { value: 'contact', label: 'Contact' },
];

@Component({
  selector: 'app-activities',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, BaseChartDirective,
    AiInsightBarComponent, BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    ModalComponent, PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './activities.component.html',
})
export class ActivitiesComponent implements OnInit {
  private readonly leadService = inject(LeadService);
  private readonly opportunityService = inject(OpportunityService);
  private readonly contactService = inject(ContactService);
  private readonly crmActivityService = inject(CrmActivityService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  logging = signal(false);
  showLogModal = signal(false);

  viewMode = signal<'list' | 'calendar'>('list');
  calYear = signal(new Date().getFullYear());
  calMonth = signal(new Date().getMonth()); // 0-indexed

  readonly calMonthLabel = computed(() => {
    return new Date(this.calYear(), this.calMonth(), 1).toLocaleDateString('default', { month: 'long', year: 'numeric' });
  });

  readonly calDays = computed(() => {
    const year = this.calYear();
    const month = this.calMonth();
    const firstDow = new Date(year, month, 1).getDay(); // 0=Sun
    const daysInMonth = new Date(year, month + 1, 0).getDate();
    const acts = this.activities();
    const days: { date: Date; inMonth: boolean; activities: CrmActivity[] }[] = [];
    for (let i = 0; i < firstDow; i++) {
      const d = new Date(year, month, -(firstDow - 1 - i));
      days.push({ date: d, inMonth: false, activities: [] });
    }
    for (let d = 1; d <= daysInMonth; d++) {
      const date = new Date(year, month, d);
      const key = date.toDateString();
      days.push({ date, inMonth: true, activities: acts.filter(a => new Date(a.occurredAt).toDateString() === key) });
    }
    while (days.length % 7 !== 0) {
      const last = days[days.length - 1].date;
      const next = new Date(last);
      next.setDate(next.getDate() + 1);
      days.push({ date: next, inMonth: false, activities: [] });
    }
    return days;
  });

  prevMonth(): void {
    if (this.calMonth() === 0) { this.calMonth.set(11); this.calYear.update(y => y - 1); }
    else this.calMonth.update(m => m - 1);
  }

  nextMonth(): void {
    if (this.calMonth() === 11) { this.calMonth.set(0); this.calYear.update(y => y + 1); }
    else this.calMonth.update(m => m + 1);
  }

  readonly today = new Date();

  leads = signal<Lead[]>([]);
  opportunities = signal<Opportunity[]>([]);
  contacts = signal<Contact[]>([]);
  activities = signal<CrmActivity[]>([]);

  typeFilter = signal('All');

  readonly TYPES = ['All', 'Call', 'Email', 'Meeting', 'Note'];

  readonly activityTypeOptions = ACTIVITY_TYPE_OPTIONS;
  readonly entityTypeOptions = ENTITY_TYPE_OPTIONS;

  readonly filteredActivities = computed(() => {
    const type = this.typeFilter();
    if (type === 'All') return this.activities();
    return this.activities().filter((a) => a.type === type);
  });

  readonly thisWeekCount = computed(() => {
    const start = new Date();
    start.setDate(start.getDate() - start.getDay());
    start.setHours(0, 0, 0, 0);
    return this.activities().filter((a) => new Date(a.occurredAt) >= start).length;
  });

  readonly todayCount = computed(() => {
    const start = new Date();
    start.setHours(0, 0, 0, 0);
    return this.activities().filter((a) => new Date(a.occurredAt) >= start).length;
  });

  readonly callCount = computed(() => this.activities().filter((a) => a.type === 'Call').length);
  readonly emailCount = computed(() => this.activities().filter((a) => a.type === 'Email').length);
  readonly meetingCount = computed(() => this.activities().filter((a) => a.type === 'Meeting').length);
  readonly noteCount = computed(() => this.activities().filter((a) => a.type === 'Note').length);

  countForType(type: string): number {
    if (type === 'All') return this.activities().length;
    return this.activities().filter((a) => a.type === type).length;
  }

  readonly hasChartData = computed(() => this.activities().length > 0);

  readonly typeBreakdown = computed(() => {
    const total = this.activities().length || 1;
    return ['Call', 'Email', 'Meeting', 'Note'].map((t) => ({
      type: t,
      count: this.activities().filter((a) => a.type === t).length,
      pct: Math.round((this.activities().filter((a) => a.type === t).length / total) * 100),
    }));
  });

  readonly typeDonutChartData = computed<ChartData<'doughnut'>>(() => {
    const rows = this.typeBreakdown().filter((b) => b.count > 0);
    return {
      labels: rows.map((b) => b.type),
      datasets: [{
        data: rows.map((b) => b.count),
        backgroundColor: rows.map((b) => TYPE_CHART_COLORS[b.type] ?? '#9498b0'),
        borderWidth: 0,
        hoverOffset: 6,
      }],
    };
  });

  readonly dailyTrendChartData = computed<ChartData<'bar'>>(() => {
    const labels: string[] = [];
    const values: number[] = [];
    for (let i = 6; i >= 0; i--) {
      const d = new Date();
      d.setDate(d.getDate() - i);
      d.setHours(0, 0, 0, 0);
      const next = new Date(d);
      next.setDate(next.getDate() + 1);
      labels.push(d.toLocaleDateString('default', { weekday: 'short' }));
      values.push(this.activities().filter((a) => {
        const t = new Date(a.occurredAt);
        return t >= d && t < next;
      }).length);
    }
    return {
      labels,
      datasets: [{
        label: 'Activities',
        data: values,
        backgroundColor: '#4f46e5',
        borderRadius: 6,
        maxBarThickness: 32,
      }],
    };
  });

  readonly donutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: { legend: { position: 'right', labels: { boxWidth: 10, padding: 12, font: { size: 12 } } } },
  };

  readonly barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: {
      y: { ticks: { precision: 0 }, grid: { color: 'rgba(148,152,176,0.15)' } },
      x: { grid: { display: false } },
    },
  };

  readonly insightTitle = computed(() =>
    `Activity Overview · ${this.activities().length} total interaction${this.activities().length !== 1 ? 's' : ''}`
  );

  readonly insightBody = computed(() => {
    const c = this.callCount(), e = this.emailCount(), m = this.meetingCount(), n = this.noteCount();
    const today = this.todayCount(), week = this.thisWeekCount();
    return `${c} call${c !== 1 ? 's' : ''} · ${e} email${e !== 1 ? 's' : ''} · ${m} meeting${m !== 1 ? 's' : ''} · ${n} note${n !== 1 ? 's' : ''} — ${today} logged today, ${week} this week`;
  });

  readonly insightChips = computed(() => [
    `${this.callCount()} calls`,
    `${this.emailCount()} emails`,
    `${this.meetingCount()} meetings`,
    `${this.thisWeekCount()} this week`,
  ]);

  readonly typeBarClasses: Record<string, string> = {
    Call: 'bg-sky-500',
    Email: 'bg-primary',
    Meeting: 'bg-emerald-500',
    Note: 'bg-amber-500',
  };

  readonly leadOptions = computed(() =>
    this.leads().map((l) => ({ value: l.id, label: `${l.firstName} ${l.lastName} — ${l.company}` })),
  );
  readonly opportunityOptions = computed(() =>
    this.opportunities().map((o) => ({ value: o.id, label: o.title })),
  );
  readonly contactOptions = computed(() =>
    this.contacts().map((c) => ({ value: c.id, label: `${c.firstName} ${c.lastName} — ${c.companyName}` })),
  );

  logForm = {
    entityType: 'lead' as 'lead' | 'opportunity' | 'contact',
    entityId: '',
    type: 'Call',
    notes: '',
    occurredAt: toLocalDateTimeInputValue(new Date()),
  };
  logError = signal('');

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const [leads, opps, contacts] = await Promise.all([
        this.leadService.getAll(),
        this.opportunityService.getAll(),
        this.contactService.getAll(),
      ]);
      this.leads.set(leads);
      this.opportunities.set(opps);
      this.contacts.set(contacts);
      const acts = await this.crmActivityService.getAll(leads, opps, contacts);
      this.activities.set(acts);
    } finally {
      this.loading.set(false);
    }
  }

  openLogModal(): void {
    this.logForm = { entityType: 'lead', entityId: '', type: 'Call', notes: '', occurredAt: toLocalDateTimeInputValue(new Date()) };
    this.logError.set('');
    this.showLogModal.set(true);
  }

  onEntityTypeChange(): void {
    this.logForm.entityId = '';
  }

  async logActivity(): Promise<void> {
    if (!this.logForm.entityId || !this.logForm.notes.trim()) return;
    this.logging.set(true);
    this.logError.set('');
    try {
      const req = { type: this.logForm.type, notes: this.logForm.notes, occurredAt: this.logForm.occurredAt };
      if (this.logForm.entityType === 'lead') {
        await this.crmActivityService.logForLead(this.logForm.entityId, req);
      } else if (this.logForm.entityType === 'contact') {
        await this.crmActivityService.logForContact(this.logForm.entityId, req);
      } else {
        await this.crmActivityService.logForOpportunity(this.logForm.entityId, req);
      }
      this.toast.success('Activity logged.');
      this.showLogModal.set(false);
      await this.refresh();
    } catch {
      this.logError.set('Could not log this activity — please try again.');
    } finally {
      this.logging.set(false);
    }
  }

  activityIcon(type: string): IconName {
    switch (type) {
      case 'Call': return 'device-mobile';
      case 'Email': return 'inbox';
      case 'Meeting': return 'calendar';
      default: return 'clipboard-list';
    }
  }

  activityIconClasses(type: string): string {
    switch (type) {
      case 'Call': return 'bg-sky-500/10 text-sky-600 dark:text-sky-400';
      case 'Email': return 'bg-primary/10 text-primary';
      case 'Meeting': return 'bg-emerald-500/10 text-emerald-700 dark:text-emerald-400';
      default: return 'bg-amber-500/10 text-amber-600 dark:text-amber-400';
    }
  }

  entityRoute(activity: CrmActivity): string[] {
    if (activity.entityType === 'lead') return ['/crm/leads', activity.entityId];
    if (activity.entityType === 'contact') return ['/crm/contacts', activity.entityId];
    return ['/crm/opportunities', activity.entityId];
  }

  entityIcon(activity: CrmActivity): IconName {
    if (activity.entityType === 'lead') return 'user-circle';
    if (activity.entityType === 'contact') return 'users';
    return 'banknote';
  }
}
