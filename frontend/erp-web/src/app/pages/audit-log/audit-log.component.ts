import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuditLogEntry, AuditLogService } from '../../core/audit/audit-log.service';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';

@Component({
  selector: 'app-audit-log',
  standalone: true,
  imports: [
    DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, EmptyStateComponent, IconComponent,
    InputComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './audit-log.component.html',
})
export class AuditLogComponent implements OnInit {
  private readonly auditSvc = inject(AuditLogService);

  readonly breadcrumbs = [
    { label: 'Organisation', routerLink: '/organisation' },
    { label: 'Audit Log' },
  ];

  loading = signal(true);
  entries = signal<AuditLogEntry[]>([]);
  search = signal('');
  entityTypeFilter = signal('');
  expandedId = signal<string | null>(null);

  searchVal = '';
  entityTypeVal = '';

  readonly entityTypes = computed(() =>
    [...new Set(this.entries().map((e) => e.entityType))].sort(),
  );

  readonly filtered = computed(() => {
    const q = this.search().trim().toLowerCase();
    const et = this.entityTypeFilter();
    return this.entries().filter((e) => {
      if (et && e.entityType !== et) return false;
      if (!q) return true;
      return (
        e.performedBy.toLowerCase().includes(q) ||
        (e.entityLabel ?? '').toLowerCase().includes(q) ||
        e.entityType.toLowerCase().includes(q) ||
        e.action.toLowerCase().includes(q)
      );
    });
  });

  actionTone(action: string): BadgeTone {
    switch (action) {
      case 'Created': return 'success';
      case 'Deleted': return 'danger';
      case 'Approved': return 'success';
      case 'Rejected': return 'danger';
      case 'StatusChanged': return 'warning';
      default: return 'neutral';
    }
  }

  toggleExpand(id: string): void {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }

  formatOldNew(val: string | null): string {
    return val == null || val === '' ? '—' : val;
  }

  onSearch(val: string): void {
    this.search.set(val);
  }

  onEntityTypeChange(val: string): void {
    this.entityTypeFilter.set(val);
  }

  async ngOnInit(): Promise<void> {
    try {
      this.entries.set(await this.auditSvc.getAll({ take: 200 }));
    } catch {
      // silently handle 404/403 if audit endpoint not yet live
    } finally {
      this.loading.set(false);
    }
  }
}
