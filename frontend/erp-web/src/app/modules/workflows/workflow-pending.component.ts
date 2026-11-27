import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { WorkflowsService, WorkflowInstance } from './workflows.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { InputComponent } from '../../shared/components/input.component';

@Component({
  selector: 'app-workflow-pending',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, DatePipe, PageHeaderComponent, ButtonComponent,
    CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, BadgeComponent, ModalComponent, InputComponent],
  templateUrl: './workflow-pending.component.html',
})
export class WorkflowPendingComponent implements OnInit {
  private svc = inject(WorkflowsService);
  instances = signal<WorkflowInstance[]>([]);
  loading = signal(true);
  deciding = signal<string | null>(null);
  expandedId = signal<string | null>(null);

  toggleExpand(id: string) { this.expandedId.set(this.expandedId() === id ? null : id); }

  rejectInstanceId = signal<string | null>(null);
  rejectNotes = '';

  async ngOnInit() { await this.load(); }
  async load() {
    this.loading.set(true);
    try { this.instances.set(await this.svc.getPending()); }
    finally { this.loading.set(false); }
  }

  async approve(instanceId: string) {
    this.deciding.set(instanceId);
    try { await this.svc.decide(instanceId, 'Approved', null); await this.load(); }
    finally { this.deciding.set(null); }
  }

  openReject(instanceId: string) {
    this.rejectNotes = '';
    this.rejectInstanceId.set(instanceId);
  }

  async confirmReject() {
    const id = this.rejectInstanceId();
    if (!id) return;
    this.deciding.set(id);
    try {
      await this.svc.decide(id, 'Rejected', this.rejectNotes || null);
      this.rejectInstanceId.set(null);
      await this.load();
    } finally { this.deciding.set(null); }
  }

  isOverdue(inst: WorkflowInstance): boolean {
    if (!inst.stepDeadline) return false;
    return new Date(inst.stepDeadline) < new Date();
  }

  daysUntilDeadline(inst: WorkflowInstance): number | null {
    if (!inst.stepDeadline) return null;
    const diff = new Date(inst.stepDeadline).getTime() - Date.now();
    return Math.ceil(diff / 86400000);
  }

  statusTone(s: string) {
    if (s === 'Approved') return 'success';
    if (s === 'Rejected') return 'danger';
    return 'warning';
  }

  entityLink(inst: WorkflowInstance): string | null {
    const id = inst.entityId;
    switch (inst.entityType) {
      case 'SalesOrder':     return `/sales/orders/${id}`;
      case 'PurchaseOrder':  return `/purchasing/orders/${id}`;
      case 'Contract':       return `/sales/contracts`;
      case 'HrLeaveRequest': return `/hr/leave`;
      case 'HrExpenseClaim': return `/hr/expenses`;
      default:               return null;
    }
  }
}
