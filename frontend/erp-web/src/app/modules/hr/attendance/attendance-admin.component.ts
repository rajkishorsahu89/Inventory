import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { exportToCsv } from '../../../shared/utils/csv-export';
import { AttendanceAdminService, AttendanceRecordAdmin, AttendanceSession } from './attendance-admin.service';

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

@Component({
  selector: 'app-attendance-admin',
  standalone: true,
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    BadgeComponent,
    ButtonComponent,
    CardComponent,
    EmptyStateComponent,
    IconComponent,
    PageHeaderComponent,
    SkeletonComponent,
    StatCardComponent,
  ],
  templateUrl: './attendance-admin.component.html',
})
export class AttendanceAdminComponent implements OnInit {
  private readonly attendanceAdminService = inject(AttendanceAdminService);

  date = today();
  records = signal<AttendanceRecordAdmin[]>([]);
  loading = signal(true);

  checkedInCount = computed(() => this.records().length);
  checkedOutCount = computed(() => this.records().filter((r) => r.checkOutAt).length);
  stillInCount = computed(() => this.records().filter((r) => !r.checkOutAt).length);
  lateCount = computed(() => this.records().filter((r) => r.lateByMinutes !== null).length);

  expandedRecordId = signal<string | null>(null);
  sessions = signal<AttendanceSession[]>([]);
  sessionsLoading = signal(false);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async onDateChange(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.records.set(await this.attendanceAdminService.getForDate(this.date));
    } finally {
      this.loading.set(false);
    }
  }

  // Lazily fetches the session breakdown only when a multi-session row is
  // expanded — a normal single-session day never needs this call.
  async toggleSessions(record: AttendanceRecordAdmin): Promise<void> {
    if (this.expandedRecordId() === record.id) {
      this.expandedRecordId.set(null);
      return;
    }

    this.expandedRecordId.set(record.id);
    this.sessionsLoading.set(true);
    try {
      this.sessions.set(await this.attendanceAdminService.getSessions(record.id));
    } finally {
      this.sessionsLoading.set(false);
    }
  }

  exportCsv(): void {
    const rows = this.records().map((r) => ({
      Employee: r.employeeName,
      Date: r.date,
      'Check in': r.checkInAt,
      'Check out': r.checkOutAt ?? '',
      Source: r.source,
      Sessions: r.sessionCount,
      'Late (min)': r.lateByMinutes ?? '',
    }));
    exportToCsv(`attendance-${this.date}.csv`, rows);
  }
}
