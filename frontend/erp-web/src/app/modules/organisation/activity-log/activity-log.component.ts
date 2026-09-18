import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent, IconName } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ActivityLogEntry, ActivityLogService } from './activity-log.service';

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
};

const ACTION_ICONS: Record<string, IconName> = {
  'payroll_run.approved': 'wallet',
  'payroll_run.reversed': 'wallet',
  'payroll_run.discarded': 'wallet',
  'employee.offboarded': 'user-circle',
  'user.invited': 'users',
  'user.password_reset': 'key',
};

const ACTION_TINTS: Record<string, string> = {
  'payroll_run.approved': 'bg-success-bg text-success',
  'payroll_run.reversed': 'bg-warning-bg text-warning',
  'payroll_run.discarded': 'bg-surface-hover text-fg-subtle',
  'employee.offboarded': 'bg-warning-bg text-warning',
  'user.invited': 'bg-primary-bg text-primary',
  'user.password_reset': 'bg-accent-bg text-accent',
};

@Component({
  selector: 'app-activity-log',
  standalone: true,
  imports: [DatePipe, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './activity-log.component.html',
})
export class ActivityLogComponent implements OnInit {
  private readonly activityLogService = inject(ActivityLogService);

  entries = signal<ActivityLogEntry[]>([]);
  loading = signal(true);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.entries.set(await this.activityLogService.getRecent());
    } finally {
      this.loading.set(false);
    }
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
}
