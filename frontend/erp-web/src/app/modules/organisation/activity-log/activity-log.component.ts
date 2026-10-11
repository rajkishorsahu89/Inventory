import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { OrgUser, UsersService } from '../../team/users.service';
import { ActivityLogEntry, ActivityLogFilters, ActivityLogService } from './activity-log.service';

// Friendly labels/icons for the actions ActivityLogController's callers record
// today (see ITenantActivityLogger.Record call sites in ERP.Api). Coverage is
// deliberately not exhaustive — new call sites can be added incrementally without
// touching this file; unmapped actions still render with a sensible fallback.
const ACTION_LABELS: Record<string, string> = {
  'payroll_run.approved': 'Approved a payroll run',
  'payroll_run.reversed': 'Reversed a payroll run',
  'payroll_run.discarded': 'Discarded a payroll run',
  'employee.offboarded': 'Offboarded an employee',
  'user.invited': 'Invited a teammate',
  'user.password_reset': "Reset a teammate's password",
  'user.deactivated': 'Deactivated a teammate',
  'user.reactivated': 'Reactivated a teammate',
  'lead.qualified': 'Qualified a lead',
  'lead.disqualified': 'Disqualified a lead',
  'lead.converted': 'Converted a lead',
  'opportunity.won': 'Marked an opportunity won',
  'opportunity.lost': 'Marked an opportunity lost',
  'contact.activated': 'Activated a contact',
  'contact.deactivated': 'Deactivated a contact',
};

const ACTION_ICONS: Record<string, IconName> = {
  'payroll_run.approved': 'wallet',
  'payroll_run.reversed': 'wallet',
  'payroll_run.discarded': 'wallet',
  'employee.offboarded': 'user-circle',
  'user.invited': 'users',
  'user.password_reset': 'key',
  'user.deactivated': 'users',
  'user.reactivated': 'users',
  'lead.qualified': 'user-circle',
  'lead.disqualified': 'user-circle',
  'lead.converted': 'user-circle',
  'opportunity.won': 'banknote',
  'opportunity.lost': 'banknote',
  'contact.activated': 'users',
  'contact.deactivated': 'users',
};

const ACTION_TINTS: Record<string, string> = {
  'payroll_run.approved': 'bg-success-bg text-success',
  'payroll_run.reversed': 'bg-warning-bg text-warning',
  'payroll_run.discarded': 'bg-surface-hover text-fg-subtle',
  'employee.offboarded': 'bg-warning-bg text-warning',
  'user.invited': 'bg-primary-bg text-primary',
  'user.password_reset': 'bg-accent-bg text-accent',
  'user.deactivated': 'bg-danger-bg text-danger',
  'user.reactivated': 'bg-success-bg text-success',
  'lead.qualified': 'bg-success-bg text-success',
  'lead.disqualified': 'bg-surface-hover text-fg-subtle',
  'lead.converted': 'bg-success-bg text-success',
  'opportunity.won': 'bg-success-bg text-success',
  'opportunity.lost': 'bg-surface-hover text-fg-subtle',
  'contact.activated': 'bg-success-bg text-success',
  'contact.deactivated': 'bg-surface-hover text-fg-subtle',
};

@Component({
  selector: 'app-activity-log',
  standalone: true,
  imports: [
    DatePipe, FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent, StatCardComponent,
  ],
  templateUrl: './activity-log.component.html',
})
export class ActivityLogComponent implements OnInit {
  private readonly activityLogService = inject(ActivityLogService);
  private readonly usersService = inject(UsersService);

  entries = signal<ActivityLogEntry[]>([]);
  loading = signal(true);
  exporting = signal(false);

  actionOptions = signal<SelectOption[]>([{ value: '', label: 'All actions' }]);
  actorOptions = signal<SelectOption[]>([{ value: '', label: 'All teammates' }]);

  filters = { from: '', to: '', action: '', actorUserId: '' };

  readonly stats = computed(() => {
    const e = this.entries();
    return {
      total: e.length,
      payroll: e.filter(x => x.action.startsWith('payroll')).length,
      people: e.filter(x => x.action.startsWith('user') || x.action.startsWith('employee')).length,
      crm: e.filter(x => x.action.startsWith('lead') || x.action.startsWith('opportunity') || x.action.startsWith('contact')).length,
    };
  });

  readonly groupedEntries = computed(() => {
    const today = new Date(); today.setHours(0, 0, 0, 0);
    const yesterday = new Date(today); yesterday.setDate(yesterday.getDate() - 1);
    const map = new Map<string, ActivityLogEntry[]>();
    for (const e of this.entries()) {
      const d = new Date(e.occurredAt); d.setHours(0, 0, 0, 0);
      const key = d.toISOString();
      const arr = map.get(key) ?? []; arr.push(e); map.set(key, arr);
    }
    return [...map.entries()].map(([key, items]) => {
      const d = new Date(key);
      const label = d.getTime() === today.getTime() ? 'Today'
        : d.getTime() === yesterday.getTime() ? 'Yesterday'
        : d.toLocaleDateString('en-US', { weekday: 'long', month: 'long', day: 'numeric' });
      return { date: key, label, entries: items };
    });
  });

  async ngOnInit(): Promise<void> {
    const [actions, users] = await Promise.all([
      this.activityLogService.getDistinctActions().catch(() => [] as string[]),
      this.usersService.getAll().catch(() => [] as OrgUser[]),
    ]);
    this.actionOptions.set([
      { value: '', label: 'All actions' },
      ...actions.map((a) => ({ value: a, label: this.actionLabelFor(a) })),
    ]);
    this.actorOptions.set([
      { value: '', label: 'All teammates' },
      ...users.map((u) => ({ value: u.id, label: `${u.firstName} ${u.lastName}` })),
    ]);

    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.entries.set(await this.activityLogService.getRecent(this.activeFilters()));
    } finally {
      this.loading.set(false);
    }
  }

  async clearFilters(): Promise<void> {
    this.filters = { from: '', to: '', action: '', actorUserId: '' };
    await this.refresh();
  }

  async exportCsv(): Promise<void> {
    this.exporting.set(true);
    try {
      await this.activityLogService.downloadCsv(this.activeFilters());
    } finally {
      this.exporting.set(false);
    }
  }

  hasActiveFilters(): boolean {
    return !!(this.filters.from || this.filters.to || this.filters.action || this.filters.actorUserId);
  }

  private activeFilters(): ActivityLogFilters {
    return {
      from: this.filters.from || undefined,
      to: this.filters.to || undefined,
      action: this.filters.action || undefined,
      actorUserId: this.filters.actorUserId || undefined,
    };
  }

  private actionLabelFor(action: string): string {
    return ACTION_LABELS[action] ?? action;
  }

  actionLabel(entry: ActivityLogEntry): string {
    return ACTION_LABELS[entry.action] ?? entry.action;
  }

  actionIcon(entry: ActivityLogEntry): IconName {
    return ACTION_ICONS[entry.action] ?? 'clock';
  }

  actionTint(entry: ActivityLogEntry): string {
    return ACTION_TINTS[entry.action] ?? 'bg-surface-hover text-fg-subtle';
  }

  relativeTime(dateStr: string): string {
    const diff = Date.now() - new Date(dateStr).getTime();
    const mins = Math.floor(diff / 60_000);
    if (mins < 1) return 'just now';
    if (mins < 60) return `${mins}m ago`;
    const hrs = Math.floor(mins / 60);
    if (hrs < 24) return `${hrs}h ago`;
    return new Date(dateStr).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  }

  actorInitials(name: string): string {
    return name.split(' ').map(w => w[0] ?? '').join('').slice(0, 2).toUpperCase();
  }
}
