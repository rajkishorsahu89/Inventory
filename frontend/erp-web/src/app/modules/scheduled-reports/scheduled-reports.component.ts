import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { FormsModule } from '@angular/forms';
import { REPORT_TYPES, ReportParamDef, ScheduledReport, ScheduledReportRun, ScheduledReportsService } from './scheduled-reports.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ToastService } from '../../core/toast/toast.service';

type ConfirmAction =
  | { type: 'pause';    id: string; name: string }
  | { type: 'activate'; id: string; name: string }
  | { type: 'delete';   id: string; name: string };

@Component({
  selector: 'app-scheduled-reports',
  standalone: true,
  imports: [
    CommonModule, DatePipe, FormsModule,
    PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent,
    EmptyStateComponent, IconComponent, InputComponent, ModalComponent, BadgeComponent,
  ],
  templateUrl: './scheduled-reports.component.html',
})
export class ScheduledReportsComponent implements OnInit {
  private svc = inject(ScheduledReportsService);
  private sanitizer = inject(DomSanitizer);
  private toast = inject(ToastService);

  readonly reportTypes = REPORT_TYPES;

  reports = signal<ScheduledReport[]>([]);
  loading = signal(true);
  saving = signal(false);
  confirming = signal(false);

  showModal = false;
  editId: string | null = null;
  form = this.blankForm();

  // Parameters: key-value pairs derived from selected report type
  paramValues = signal<Record<string, string>>({});

  // Preview
  showPreview = signal(false);
  previewLoading = signal(false);
  previewHtml = signal<SafeHtml | null>(null);

  // Run history drawer
  historyReport = signal<ScheduledReport | null>(null);
  historyRuns = signal<ScheduledReportRun[]>([]);
  historyLoading = signal(false);

  confirmAction = signal<ConfirmAction | null>(null);

  get currentTypeParams(): ReportParamDef[] {
    return this.reportTypes.find(t => t.value === this.form.reportType)?.params ?? [];
  }

  get currentTypeLabel(): string {
    return this.reportTypes.find(t => t.value === this.form.reportType)?.label ?? this.form.reportType;
  }

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    try { this.reports.set(await this.svc.getAll()); }
    finally { this.loading.set(false); }
  }

  private blankForm() {
    return { name: '', reportType: 'SalesReport', frequency: 'Daily', sendHourUtc: 8,
             recipients: '', deliveryChannel: 'Email', dayOfWeek: null as number | null, dayOfMonth: null as number | null };
  }

  openNew() {
    this.editId = null;
    this.form = this.blankForm();
    this.paramValues.set({});
    this.showModal = true;
  }

  openEdit(r: ScheduledReport) {
    this.editId = r.id;
    this.form = { name: r.name, reportType: r.reportType, frequency: r.frequency, sendHourUtc: r.sendHourUtc,
                  recipients: r.recipients, deliveryChannel: r.deliveryChannel ?? 'Email',
                  dayOfWeek: r.dayOfWeek, dayOfMonth: r.dayOfMonth };
    this.paramValues.set(r.parameters ? JSON.parse(r.parameters) : {});
    this.showModal = true;
  }

  onReportTypeChange() {
    this.paramValues.set({});
    this.previewHtml.set(null);
  }

  setParam(key: string, value: string) {
    this.paramValues.update(p => ({ ...p, [key]: value }));
  }

  getParam(key: string): string { return this.paramValues()[key] ?? ''; }

  private buildParametersJson(): string | null {
    const params = this.paramValues();
    const filled = Object.fromEntries(Object.entries(params).filter(([, v]) => v.trim() !== ''));
    return Object.keys(filled).length ? JSON.stringify(filled) : null;
  }

  async save() {
    this.saving.set(true);
    try {
      const req = { ...this.form, parameters: this.buildParametersJson() };
      if (this.editId) await this.svc.update(this.editId, req);
      else await this.svc.create(req);
      this.showModal = false;
      await this.load();
    } catch {
      this.toast.error('Failed to save schedule.');
    } finally { this.saving.set(false); }
  }

  async loadPreview() {
    this.previewLoading.set(true);
    this.showPreview.set(false);
    try {
      const result = await this.svc.preview(this.form.reportType, this.buildParametersJson());
      this.previewHtml.set(this.sanitizer.bypassSecurityTrustHtml(result.html));
      this.showPreview.set(true);
    } catch {
      this.toast.error('Could not load preview.');
    } finally { this.previewLoading.set(false); }
  }

  async openHistory(r: ScheduledReport) {
    this.historyReport.set(r);
    this.historyRuns.set([]);
    this.historyLoading.set(true);
    try { this.historyRuns.set(await this.svc.getRunHistory(r.id)); }
    finally { this.historyLoading.set(false); }
  }

  closeHistory() { this.historyReport.set(null); }

  runStatusTone(status: string): BadgeTone {
    if (status === 'Success') return 'success';
    if (status === 'Failed') return 'danger';
    return 'neutral';
  }

  reportTypeLabel(type: string): string {
    return REPORT_TYPES.find(t => t.value === type)?.label ?? type;
  }

  channelLabel(ch: string): string {
    if (ch === 'InApp') return 'In-App';
    if (ch === 'Both') return 'Email + In-App';
    return 'Email';
  }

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
