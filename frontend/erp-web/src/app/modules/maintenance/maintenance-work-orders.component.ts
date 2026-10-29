import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { exportToCsv } from '../../shared/utils/csv-export';
import { MaintenanceService, MaintenanceWorkOrder, CreateWorkOrderRequest } from './maintenance.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';

@Component({
  selector: 'app-maintenance-work-orders',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent],
  templateUrl: './maintenance-work-orders.component.html',
})
export class MaintenanceWorkOrdersComponent implements OnInit {
  private svc = inject(MaintenanceService);
  workOrders = signal<MaintenanceWorkOrder[]>([]);
  loading = signal(true);
  statusFilter = '';
  showModal = false;
  saving = signal(false);
  form: CreateWorkOrderRequest = { scheduleId: null, title: '', description: null, priority: 'Normal', assignedTo: null, dueDate: '' };

  async ngOnInit() { await this.load(); }
  async load() {
    this.loading.set(true);
    try { this.workOrders.set(await this.svc.getWorkOrders(this.statusFilter || undefined)); }
    finally { this.loading.set(false); }
  }
  openNew() {
    this.form = { scheduleId: null, title: '', description: null, priority: 'Normal', assignedTo: null, dueDate: new Date().toISOString().slice(0, 10) };
    this.showModal = true;
  }
  async save() {
    this.saving.set(true);
    try { await this.svc.createWorkOrder(this.form); this.showModal = false; await this.load(); }
    finally { this.saving.set(false); }
  }
  async updateStatus(id: string, status: string) { await this.svc.updateStatus(id, status); await this.load(); }
  priorityClass(p: string) { return p === 'Critical' ? 'text-danger' : p === 'High' ? 'text-warning' : 'text-fg-muted'; }
  statusClass(s: string) { return s === 'Completed' ? 'text-success' : s === 'InProgress' ? 'text-primary' : s === 'Cancelled' ? 'text-fg-subtle' : 'text-fg-muted'; }

  exportCsv(): void {
    exportToCsv('work-orders.csv', this.workOrders().map(w => ({
      'Work Order #': w.workOrderNumber,
      Title: w.title,
      Status: w.status,
      Priority: w.priority,
      'Assigned To': w.assignedTo ?? '',
      'Due Date': w.dueDate ? w.dueDate.slice(0, 10) : '',
    })));
  }
}
