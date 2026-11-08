import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ScheduledReportsService, ScheduledReport, CreateScheduledReportRequest } from './scheduled-reports.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';

type ConfirmAction =
  | { type: 'pause';    id: string; name: string }
  | { type: 'activate'; id: string; name: string }
  | { type: 'delete';   id: string; name: string };

@Component({
  selector: 'app-scheduled-reports',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent],
  templateUrl: './scheduled-reports.component.html',
})
export class ScheduledReportsComponent implements OnInit {
  private svc = inject(ScheduledReportsService);
  reports = signal<ScheduledReport[]>([]);
  loading = signal(true);
  showModal = false;
  saving = signal(false);
  confirming = signal(false);
  editId: string | null = null;
  form: CreateScheduledReportRequest = { name: '', reportType: 'SalesReport', frequency: 'Daily', sendHourUtc: 8, recipients: '', dayOfWeek: null, dayOfMonth: null };

  // Pending confirmation
  confirmAction = signal<ConfirmAction | null>(null);

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    try { this.reports.set(await this.svc.getAll()); }
    finally { this.loading.set(false); }
  }

  openNew() {
    this.editId = null;
    this.form = { name: '', reportType: 'SalesReport', frequency: 'Daily', sendHourUtc: 8, recipients: '', dayOfWeek: null, dayOfMonth: null };
    this.showModal = true;
  }

  openEdit(r: ScheduledReport) {
    this.editId = r.id;
    this.form = { name: r.name, reportType: r.reportType, frequency: r.frequency, sendHourUtc: r.sendHourUtc, recipients: r.recipients, dayOfWeek: r.dayOfWeek, dayOfMonth: r.dayOfMonth };
    this.showModal = true;
  }

  async save() {
    this.saving.set(true);
    try {
      if (this.editId) await this.svc.update(this.editId, this.form);
      else await this.svc.create(this.form);
      this.showModal = false;
      await this.load();
    } finally { this.saving.set(false); }
  }

  // Request confirmation instead of acting immediately
  requestToggle(r: ScheduledReport): void {
    this.confirmAction.set({ type: r.isActive ? 'pause' : 'activate', id: r.id, name: r.name });
  }

  requestDelete(r: ScheduledReport): void {
    this.confirmAction.set({ type: 'delete', id: r.id, name: r.name });
  }

  async executeConfirmed(): Promise<void> {
    const action = this.confirmAction();
    if (!action) return;
    this.confirming.set(true);
    try {
      if (action.type === 'delete') await this.svc.delete(action.id);
      else await this.svc.toggle(action.id);
      this.confirmAction.set(null);
      await this.load();
    } finally { this.confirming.set(false); }
  }

  cancelConfirm(): void { this.confirmAction.set(null); }
}
