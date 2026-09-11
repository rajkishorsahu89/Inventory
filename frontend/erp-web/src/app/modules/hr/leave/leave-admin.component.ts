import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { LeaveAdminService, LeaveRequestAdmin } from './leave-admin.service';

type LeaveFilter = 'pending' | 'all';

const STATUS_TONES: Record<string, BadgeTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
  Cancelled: 'neutral',
};

@Component({
  selector: 'app-leave-admin',
  standalone: true,
  imports: [BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './leave-admin.component.html',
})
export class LeaveAdminComponent implements OnInit {
  private readonly leaveAdminService = inject(LeaveAdminService);
  private readonly toast = inject(ToastService);

  requests = signal<LeaveRequestAdmin[]>([]);
  loading = signal(true);
  filter = signal<LeaveFilter>('pending');
  actingId = signal<string | null>(null);

  pendingCount = computed(() => this.requests().filter((r) => r.status === 'Pending').length);

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async setFilter(filter: LeaveFilter): Promise<void> {
    this.filter.set(filter);
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.requests.set(
        this.filter() === 'pending' ? await this.leaveAdminService.getPending() : await this.leaveAdminService.getAll()
      );
    } finally {
      this.loading.set(false);
    }
  }

  async approve(request: LeaveRequestAdmin): Promise<void> {
    this.actingId.set(request.id);
    try {
      await this.leaveAdminService.approve(request.id);
      this.toast.success(`Approved ${request.employeeName}'s ${request.leaveType.toLowerCase()} leave.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not approve this request.');
    } finally {
      this.actingId.set(null);
    }
  }

  async reject(request: LeaveRequestAdmin): Promise<void> {
    this.actingId.set(request.id);
    try {
      await this.leaveAdminService.reject(request.id);
      this.toast.info(`Rejected ${request.employeeName}'s ${request.leaveType.toLowerCase()} leave.`);
      await this.refresh();
    } catch {
      this.toast.error('Could not reject this request.');
    } finally {
      this.actingId.set(null);
    }
  }

  statusTone(status: string): BadgeTone {
    return STATUS_TONES[status] ?? 'neutral';
  }
}
