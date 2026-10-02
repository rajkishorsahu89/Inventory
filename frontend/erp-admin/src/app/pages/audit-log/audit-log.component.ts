import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AdminService, AuditLogEntry } from '../../core/admin/admin.service';

interface ActionMeta {
  label: string;
  color: 'green' | 'red' | 'amber' | 'blue' | 'violet' | 'gray';
  icon: string;
}

const ACTION_META: Record<string, ActionMeta> = {
  'Subscription.Activate':    { label: 'Activated',     color: 'green',  icon: 'M9 12.75L11.25 15 15 9.75M21 12a9 9 0 11-18 0 9 9 0 0118 0z' },
  'Subscription.Reactivate':  { label: 'Reactivated',   color: 'green',  icon: 'M16.023 9.348h4.992v-.001M2.985 19.644v-4.992m0 0h4.992m-4.993 0l3.181 3.183a8.25 8.25 0 0013.803-3.7M4.031 9.865a8.25 8.25 0 0113.803-3.7l3.181 3.182m0-4.991v4.99' },
  'Module.Activate':          { label: 'Module On',     color: 'violet', icon: 'M3.75 13.5l10.5-11.25L12 10.5h8.25L9.75 21.75 12 13.5H3.75z' },
  'Subscription.ExtendTrial': { label: 'Trial Extended', color: 'blue',  icon: 'M12 6v6h4.5m4.5 0a9 9 0 11-18 0 9 9 0 0118 0z' },
  'Subscription.Suspend':     { label: 'Suspended',     color: 'amber',  icon: 'M14.25 9v6m-4.5 0V9M21 12a9 9 0 11-18 0 9 9 0 0118 0z' },
  'Subscription.Cancel':      { label: 'Cancelled',     color: 'red',    icon: 'M9.75 9.75l4.5 4.5m0-4.5l-4.5 4.5M21 12a9 9 0 11-18 0 9 9 0 0118 0z' },
  'Module.Deactivate':        { label: 'Module Off',    color: 'red',    icon: 'M3.75 13.5l10.5-11.25L12 10.5h8.25L9.75 21.75 12 13.5H3.75z' },
};

const COLOR_CLASSES: Record<string, { badge: string; dot: string; icon: string }> = {
  green:  { badge: 'bg-emerald-500/10 text-emerald-600 dark:text-emerald-400',  dot: 'bg-emerald-500',  icon: 'text-emerald-500' },
  red:    { badge: 'bg-red-500/10 text-red-600 dark:text-red-400',              dot: 'bg-red-500',      icon: 'text-red-500' },
  amber:  { badge: 'bg-amber-500/10 text-amber-600 dark:text-amber-400',        dot: 'bg-amber-500',    icon: 'text-amber-500' },
  blue:   { badge: 'bg-blue-500/10 text-blue-600 dark:text-blue-400',           dot: 'bg-blue-500',     icon: 'text-blue-500' },
  violet: { badge: 'bg-violet-500/10 text-violet-600 dark:text-violet-400',     dot: 'bg-violet-500',   icon: 'text-violet-500' },
  gray:   { badge: 'bg-fg/8 text-fg-muted',                                     dot: 'bg-fg-subtle',    icon: 'text-fg-muted' },
};

@Component({
  selector: 'app-audit-log',
  standalone: true,
  imports: [DatePipe, FormsModule],
  templateUrl: './audit-log.component.html',
})
export class AuditLogComponent implements OnInit {
  private readonly adminService = inject(AdminService);

  loading = signal(true);
  entries = signal<AuditLogEntry[]>([]);
  filter = signal('');

  filtered = computed(() => {
    const q = this.filter().toLowerCase().trim();
    if (!q) return this.entries();
    return this.entries().filter(e =>
      e.action.toLowerCase().includes(q) ||
      (e.targetOrganisationName ?? '').toLowerCase().includes(q) ||
      e.details.toLowerCase().includes(q)
    );
  });

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.entries.set(await this.adminService.getAuditLog(200));
    } finally {
      this.loading.set(false);
    }
  }

  meta(action: string): ActionMeta {
    return ACTION_META[action] ?? { label: action, color: 'gray', icon: 'M9 12h3.75M9 15h3.75M9 18h3.75m3 .75H18a2.25 2.25 0 002.25-2.25V6.108c0-1.135-.845-2.098-1.976-2.192a48.424 48.424 0 00-1.123-.08m-5.801 0c-.065.21-.1.433-.1.664 0 .414.336.75.75.75h4.5a.75.75 0 00.75-.75 2.25 2.25 0 00-.1-.664m-5.8 0A2.251 2.251 0 0113.5 2.25H15c1.012 0 1.867.668 2.15 1.586m-5.8 0c-.376.023-.75.05-1.124.08C9.095 4.01 8.25 4.973 8.25 6.108V8.25m0 0H4.875c-.621 0-1.125.504-1.125 1.125v11.25c0 .621.504 1.125 1.125 1.125h9.75c.621 0 1.125-.504 1.125-1.125V9.375c0-.621-.504-1.125-1.125-1.125H8.25zM6.75 12h.008v.008H6.75V12zm0 3h.008v.008H6.75V15zm0 3h.008v.008H6.75V18z' };
  }

  colors(action: string) {
    const m = this.meta(action);
    return COLOR_CLASSES[m.color];
  }
}
