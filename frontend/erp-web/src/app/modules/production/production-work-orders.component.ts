import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';
import { ProductionService, WorkOrder, Bom } from './production.service';

@Component({
  selector: 'app-production-work-orders',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './production-work-orders.component.html',
})
export class ProductionWorkOrdersComponent implements OnInit {
  private readonly service = inject(ProductionService);
  private readonly toast = inject(ToastService);

  workOrders = signal<WorkOrder[]>([]);
  boms = signal<Bom[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  search = signal('');
  statusFilter = signal('');

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  confirmStart = signal<WorkOrder | null>(null);
  confirmCancel = signal<WorkOrder | null>(null);

  showCompleteModal = signal(false);
  completingId = signal<string | null>(null);
  completingActualQty = 0;

  form = { bomId: '', plannedQty: 1, plannedStartDate: '', plannedEndDate: '', notes: '', priority: 'Normal' };

  bomOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select BOM —' },
    ...this.boms().filter(b => b.isActive).map(b => ({ value: b.id, label: `${b.bomNumber} — ${b.productName}` })),
  ]);

  statusOptions: SelectOption[] = [
    { value: '', label: 'All Statuses' },
    { value: 'Draft', label: 'Draft' },
    { value: 'InProgress', label: 'In Progress' },
    { value: 'OnHold', label: 'On Hold' },
    { value: 'Completed', label: 'Completed' },
    { value: 'Cancelled', label: 'Cancelled' },
  ];

  priorityOptions: SelectOption[] = [
    { value: 'Low', label: 'Low' },
    { value: 'Normal', label: 'Normal' },
    { value: 'High', label: 'High' },
    { value: 'Urgent', label: 'Urgent' },
  ];

  confirmHold = signal<WorkOrder | null>(null);
  confirmResume = signal<WorkOrder | null>(null);

  totalDraft = computed(() => this.workOrders().filter(w => w.status === 'Draft').length);
  totalInProgress = computed(() => this.workOrders().filter(w => w.status === 'InProgress' || w.status === 'OnHold').length);
  totalCompleted = computed(() => this.workOrders().filter(w => w.status === 'Completed').length);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    const s = this.statusFilter();
    return this.workOrders().filter(w => {
      const matchesSearch = !q || w.productName.toLowerCase().includes(q) || w.woNumber.toLowerCase().includes(q);
      const matchesStatus = !s || w.status === s;
      return matchesSearch && matchesStatus;
    });
  });

  async ngOnInit() {
    const [workOrders, boms] = await Promise.all([
      this.service.getWorkOrders(),
      this.service.getBoms(),
    ]);
    this.workOrders.set(workOrders);
    this.boms.set(boms);
    this.loading.set(false);
  }

  openCreate() {
    this.form = { bomId: '', plannedQty: 1, plannedStartDate: '', plannedEndDate: '', notes: '', priority: 'Normal' };
    this.modalError.set('');
    this.showModal.set(true);
  }

  async saveCreate() {
    if (!this.form.bomId) { this.modalError.set('Select a BOM.'); return; }
    if (!this.form.plannedStartDate || !this.form.plannedEndDate) { this.modalError.set('Start and end dates are required.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.createWorkOrder({
        bomId: this.form.bomId,
        plannedQty: this.form.plannedQty,
        plannedStartDate: this.form.plannedStartDate,
        plannedEndDate: this.form.plannedEndDate,
        notes: this.form.notes || null,
        priority: this.form.priority,
      });
      this.workOrders.set(await this.service.getWorkOrders());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create work order.'); }
    this.saving.set(false);
  }

  async confirmAndStart() {
    const wo = this.confirmStart();
    if (!wo) return;
    this.confirmStart.set(null);
    this.actingId.set(wo.id);
    try { await this.service.startWorkOrder(wo.id); this.workOrders.set(await this.service.getWorkOrders()); }
    catch { this.toast.error('Failed to start work order.'); }
    this.actingId.set(null);
  }

  openComplete(wo: WorkOrder) {
    this.completingId.set(wo.id);
    this.completingActualQty = wo.plannedQty;
    this.showCompleteModal.set(true);
  }

  async saveComplete() {
    const id = this.completingId();
    if (!id) return;
    this.saving.set(true);
    try {
      await this.service.completeWorkOrder(id, this.completingActualQty);
      this.workOrders.set(await this.service.getWorkOrders());
      this.showCompleteModal.set(false);
      this.completingId.set(null);
    } catch { this.toast.error('Failed to complete work order.'); }
    this.saving.set(false);
  }

  async confirmAndHold() {
    const wo = this.confirmHold();
    if (!wo) return;
    this.confirmHold.set(null);
    this.actingId.set(wo.id);
    try { await this.service.holdWorkOrder(wo.id); this.workOrders.set(await this.service.getWorkOrders()); }
    catch { this.toast.error('Failed to hold work order.'); }
    this.actingId.set(null);
  }

  async confirmAndResume() {
    const wo = this.confirmResume();
    if (!wo) return;
    this.confirmResume.set(null);
    this.actingId.set(wo.id);
    try { await this.service.resumeWorkOrder(wo.id); this.workOrders.set(await this.service.getWorkOrders()); }
    catch { this.toast.error('Failed to resume work order.'); }
    this.actingId.set(null);
  }

  async confirmAndCancel() {
    const wo = this.confirmCancel();
    if (!wo) return;
    this.confirmCancel.set(null);
    this.actingId.set(wo.id);
    try { await this.service.cancelWorkOrder(wo.id); this.workOrders.set(await this.service.getWorkOrders()); }
    catch { this.toast.error('Failed to cancel work order.'); }
    this.actingId.set(null);
  }

  toggleExpand(id: string) {
    this.expandedId.set(this.expandedId() === id ? null : id);
  }

  exportCsv(): void {
    const rows = this.filtered();
    const header = ['WO Number', 'Product', 'Status', 'Planned Qty', 'Actual Qty', 'Start Date', 'End Date'];
    const lines = rows.map(w => [
      w.woNumber, w.productName, this.statusLabel(w.status),
      w.plannedQty.toString(), (w.actualQty ?? '').toString(),
      w.plannedStartDate ?? '', w.plannedEndDate ?? '',
    ].map(v => `"${String(v).replace(/"/g, '""')}"`).join(','));
    const csv = [header.join(','), ...lines].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = 'work-orders.csv'; a.click();
    URL.revokeObjectURL(url);
  }

  tone(status: string): BadgeTone {
    if (status === 'Completed') return 'success';
    if (status === 'InProgress') return 'primary';
    if (status === 'OnHold') return 'warning';
    if (status === 'Cancelled') return 'danger';
    return 'neutral';
  }

  statusLabel(status: string): string {
    if (status === 'InProgress') return 'In Progress';
    if (status === 'OnHold') return 'On Hold';
    return status;
  }

  priorityTone(priority: string): BadgeTone {
    if (priority === 'Urgent') return 'danger';
    if (priority === 'High') return 'warning';
    if (priority === 'Normal') return 'primary';
    return 'neutral';
  }
}
