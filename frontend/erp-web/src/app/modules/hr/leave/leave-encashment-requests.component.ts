import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { LeaveAdminService, EncashmentRequest } from './leave-admin.service';

const STATUS_TONE: Record<string, BadgeTone> = {
  Pending: 'warning',
  Processed: 'success',
  Rejected: 'danger',
};

@Component({
  selector: 'app-leave-encashment-requests',
  standalone: true,
  imports: [DatePipe, BadgeComponent, ButtonComponent, EmptyStateComponent, PageHeaderComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent],
  templateUrl: './leave-encashment-requests.component.html',
})
export class LeaveEncashmentRequestsComponent implements OnInit {
  private readonly leaveSvc = inject(LeaveAdminService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  requests = signal<EncashmentRequest[]>([]);
  search = signal('');
  actingId = signal<string | null>(null);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.requests().filter(r =>
      r.employeeName.toLowerCase().includes(q) ||
      r.leaveType.toLowerCase().includes(q) ||
      r.status.toLowerCase().includes(q)
    );
  });

  pending = computed(() => this.requests().filter(r => r.status === 'Pending').length);

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  private async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.requests.set(await this.leaveSvc.getAllEncashmentRequests());
    } finally {
      this.loading.set(false);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONE[status] ?? 'neutral';
  }

  async process(id: string): Promise<void> {
    this.actingId.set(id);
    try {
      await this.leaveSvc.processEncashmentRequest(id);
      this.requests.update(list => list.map(r => r.id === id ? { ...r, status: 'Processed' } : r));
      this.toast.success('Encashment request marked as processed.');
    } catch {
      this.toast.error('Could not process this request.');
    } finally {
      this.actingId.set(null);
    }
  }

  async reject(id: string): Promise<void> {
    this.actingId.set(id);
    try {
      await this.leaveSvc.rejectEncashmentRequest(id);
      this.requests.update(list => list.map(r => r.id === id ? { ...r, status: 'Rejected' } : r));
      this.toast.success('Encashment request rejected.');
    } catch {
      this.toast.error('Could not reject this request.');
    } finally {
      this.actingId.set(null);
    }
  }
}
