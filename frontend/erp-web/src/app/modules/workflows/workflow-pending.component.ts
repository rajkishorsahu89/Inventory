import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { WorkflowsService, WorkflowInstance } from './workflows.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';

@Component({
  selector: 'app-workflow-pending',
  standalone: true,
  imports: [CommonModule, RouterModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent],
  templateUrl: './workflow-pending.component.html',
})
export class WorkflowPendingComponent implements OnInit {
  private svc = inject(WorkflowsService);
  instances = signal<WorkflowInstance[]>([]);
  loading = signal(true);
  deciding = signal<string | null>(null);

  async ngOnInit() { await this.load(); }
  async load() {
    this.loading.set(true);
    try { this.instances.set(await this.svc.getPending('current')); }
    finally { this.loading.set(false); }
  }
  async decide(instanceId: string, decision: 'Approved' | 'Rejected', comments = '') {
    this.deciding.set(instanceId);
    try { await this.svc.decide(instanceId, 'current', decision, comments || null); await this.load(); }
    finally { this.deciding.set(null); }
  }
  statusClass(s: string) { return s === 'Approved' ? 'text-success' : s === 'Rejected' ? 'text-danger' : s === 'InProgress' ? 'text-primary' : 'text-fg-muted'; }
}
