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
import { ProductionService, WorkOrder, WorkOrderLine, WorkOrderOperation, WorkCenter, Bom, RecordScrapRequest } from './production.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { OrgCurrencyPipe } from '../../shared/pipes/org-currency.pipe';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
@Component({
  selector: 'app-production-work-orders',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent, OrgCurrencyPipe],
  templateUrl: './production-work-orders.component.html',
})
export class ProductionWorkOrdersComponent implements OnInit {
  private readonly service = inject(ProductionService);
  private readonly inventoryService = inject(InventoryService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  workOrders = signal<WorkOrder[]>([]);
  boms = signal<Bom[]>([]);
  products = signal<Product[]>([]);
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

  form = { bomId: '', plannedQty: 1, plannedStartDate: '', plannedEndDate: '', notes: '', priority: 'Normal', isSubcontracted: false, subcontractorName: '', subcontractPORef: '' };

  // Work Centers (for operation form)
  workCenters = signal<WorkCenter[]>([]);

  // Progress update
  progressWo = signal<WorkOrder | null>(null);
  progressValue = 0;
  showProgressModal = signal(false);

  // Operations
  showOpsModal = signal(false);
  opsWo = signal<WorkOrder | null>(null);
  opForm = { workCenterId: '', operationName: '', plannedDurationHrs: 1, sequence: 1 };
  savingOp = signal(false);
  deletingOpId = signal<string | null>(null);

  // Scrap / Rework
  showScrapModal = signal(false);
  scrapWo = signal<WorkOrder | null>(null);
  scrapForm: RecordScrapRequest = { productId: '', productName: '', qty: 1, reason: '', isRework: false };
  savingScrap = signal(false);

  workCenterOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Select work center' },
    ...this.workCenters().filter(w => w.isActive).map(w => ({ value: w.id, label: w.name })),
  ]);

  bomOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Select BOM' },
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

  // Gantt view
  ganttView = signal(false);

  readonly legendItems = [
    { label: 'Draft',       color: '#94a3b8' },
    { label: 'In Progress', color: '#4f46e5' },
    { label: 'On Hold',     color: '#f59e0b' },
    { label: 'Completed',   color: '#10b981' },
    { label: 'Cancelled',   color: '#ef4444' },
  ];

  ganttBarColor(status: string): string {
    if (status === 'InProgress') return '#4f46e5';
    if (status === 'OnHold') return '#f59e0b';
    if (status === 'Completed') return '#10b981';
    if (status === 'Cancelled') return '#ef4444';
    return '#94a3b8';
  }

  ganttRows = computed(() => {
    const wos = this.filtered().filter(w => w.plannedStartDate && w.plannedEndDate);
    if (wos.length === 0) return { weeks: [], rows: [] };
    const dates = wos.flatMap(w => [new Date(w.plannedStartDate!), new Date(w.plannedEndDate!)]);
    const minT = Math.min(...dates.map(d => d.getTime()));
    const maxT = Math.max(...dates.map(d => d.getTime()));
    const spanMs = maxT - minT || 1;
    const weeks: { label: string; leftPct: number }[] = [];
    const cur = new Date(minT);
    cur.setDate(cur.getDate() - cur.getDay());
    while (cur.getTime() <= maxT) {
      weeks.push({ label: cur.toLocaleDateString('en-IN', { month: 'short', day: 'numeric' }), leftPct: ((cur.getTime() - minT) / spanMs) * 100 });
      cur.setDate(cur.getDate() + 7);
    }
    const rows = wos.map(wo => ({
      wo,
      leftPct: ((new Date(wo.plannedStartDate!).getTime() - minT) / spanMs) * 100,
      widthPct: Math.max(1, ((new Date(wo.plannedEndDate!).getTime() - new Date(wo.plannedStartDate!).getTime()) / spanMs) * 100),
    }));
    return { weeks, rows };
  });

  // Material issuance
  issuingLineId = signal<string | null>(null);
  private issueQtyMap: Record<string, number> = {};

  getIssueQty(lineId: string, remaining: number): number {
    return this.issueQtyMap[lineId] ?? Math.max(remaining, 0);
  }

  setIssueQty(lineId: string, qty: number): void {
    this.issueQtyMap[lineId] = qty;
  }

  async issueLine(wo: WorkOrder, line: WorkOrderLine): Promise<void> {
    const qty = this.getIssueQty(line.id, line.requiredQty - line.issuedQty);
    if (!qty || qty <= 0) return;
    this.issuingLineId.set(line.id);
    try {
      await this.service.issueWorkOrderMaterials(wo.id, line.id, line.componentProductId, qty);
      this.workOrders.set(await this.service.getWorkOrders());
      delete this.issueQtyMap[line.id];
      this.toast.success(`Issued ${qty} of ${line.componentName}.`);
    } catch {
      this.toast.error('Failed to issue materials.');
    } finally {
      this.issuingLineId.set(null);
    }
  }

  // Costs modal
  showCostsModal = signal(false);
  costsWo = signal<WorkOrder | null>(null);
  costsForm = { labourCost: 0, materialCost: 0 };

  openCosts(wo: WorkOrder): void {
    this.costsWo.set(wo);
    this.costsForm = { labourCost: wo.labourCost ?? 0, materialCost: wo.materialCost ?? 0 };
    this.showCostsModal.set(true);
  }

  async saveCosts(): Promise<void> {
    const wo = this.costsWo();
    if (!wo) return;
    this.saving.set(true);
    try {
      await this.service.updateWorkOrderCosts(wo.id, { labourCost: this.costsForm.labourCost, materialCost: this.costsForm.materialCost });
      this.workOrders.set(await this.service.getWorkOrders());
      this.showCostsModal.set(false);
      this.toast.success('Costs updated.');
    } catch {
      this.toast.error('Failed to update costs.');
    } finally {
      this.saving.set(false);
    }
  }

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

  stockFor(productId: string): number {
    return this.products().find(p => p.id === productId)?.currentStock ?? 0;
  }

  stockTone(productId: string, requiredQty: number): BadgeTone {
    const stock = this.stockFor(productId);
    if (stock >= requiredQty) return 'success';
    if (stock > 0) return 'warning';
    return 'danger';
  }

  stockLabel(productId: string, requiredQty: number): string {
    const stock = this.stockFor(productId);
    if (stock >= requiredQty) return 'In stock';
    if (stock > 0) return `Low (${stock})`;
    return 'No stock';
  }

  async ngOnInit() {
    const [workOrders, boms, products, wcs] = await Promise.all([
      this.service.getWorkOrders(),
      this.service.getBoms(),
      this.inventoryService.getAll(),
      this.service.getWorkCenters().catch(() => [] as WorkCenter[]),
    ]);
    this.workOrders.set(workOrders);
    this.boms.set(boms);
    this.products.set(products);
    this.workCenters.set(wcs);
    this.loading.set(false);
  }

  openCreate() {
    this.form = { bomId: '', plannedQty: 1, plannedStartDate: '', plannedEndDate: '', notes: '', priority: 'Normal', isSubcontracted: false, subcontractorName: '', subcontractPORef: '' };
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
        isSubcontracted: this.form.isSubcontracted,
        subcontractorName: this.form.isSubcontracted ? (this.form.subcontractorName || null) : null,
        subcontractPORef: this.form.isSubcontracted ? (this.form.subcontractPORef || null) : null,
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

  // Progress
  openProgress(wo: WorkOrder) {
    this.progressWo.set(wo);
    this.progressValue = wo.progressPct ?? 0;
    this.showProgressModal.set(true);
  }

  async saveProgress() {
    const wo = this.progressWo();
    if (!wo) return;
    this.saving.set(true);
    try {
      await this.service.updateWorkOrderProgress(wo.id, this.progressValue);
      this.workOrders.set(await this.service.getWorkOrders());
      this.showProgressModal.set(false);
      this.toast.success('Progress updated.');
    } catch { this.toast.error('Failed to update progress.'); }
    finally { this.saving.set(false); }
  }

  // Operations
  openOps(wo: WorkOrder) {
    this.opsWo.set(wo);
    this.opForm = { workCenterId: '', operationName: '', plannedDurationHrs: 1, sequence: (wo.operations?.length ?? 0) + 1 };
    this.showOpsModal.set(true);
  }

  async saveOp() {
    const wo = this.opsWo();
    if (!wo || !this.opForm.workCenterId || !this.opForm.operationName) return;
    this.savingOp.set(true);
    try {
      await this.service.addOperation(wo.id, {
        workCenterId: this.opForm.workCenterId,
        operationName: this.opForm.operationName,
        plannedDurationHrs: this.opForm.plannedDurationHrs,
        sequence: this.opForm.sequence,
      });
      this.workOrders.set(await this.service.getWorkOrders());
      const updated = this.workOrders().find(w => w.id === wo.id);
      if (updated) this.opsWo.set(updated);
      this.opForm = { workCenterId: '', operationName: '', plannedDurationHrs: 1, sequence: (updated?.operations?.length ?? 0) + 1 };
      this.toast.success('Operation added.');
    } catch { this.toast.error('Failed to add operation.'); }
    finally { this.savingOp.set(false); }
  }

  async deleteOp(wo: WorkOrder, opId: string) {
    this.deletingOpId.set(opId);
    try {
      await this.service.deleteOperation(wo.id, opId);
      this.workOrders.set(await this.service.getWorkOrders());
      const updated = this.workOrders().find(w => w.id === wo.id);
      if (updated) this.opsWo.set(updated);
      this.toast.success('Operation removed.');
    } catch { this.toast.error('Failed to delete operation.'); }
    finally { this.deletingOpId.set(null); }
  }

  // Scrap
  openScrap(wo: WorkOrder) {
    this.scrapWo.set(wo);
    this.scrapForm = { productId: '', productName: '', qty: 1, reason: '', isRework: false };
    this.showScrapModal.set(true);
  }

  async saveScrap() {
    const wo = this.scrapWo();
    if (!wo || !this.scrapForm.productName || !this.scrapForm.reason) return;
    this.savingScrap.set(true);
    try {
      await this.service.recordScrap(wo.id, { ...this.scrapForm });
      this.workOrders.set(await this.service.getWorkOrders());
      this.showScrapModal.set(false);
      this.toast.success('Scrap/Rework recorded.');
    } catch { this.toast.error('Failed to record scrap.'); }
    finally { this.savingScrap.set(false); }
  }

  opStatusTone(status: string): BadgeTone {
    if (status === 'Completed') return 'success';
    if (status === 'InProgress') return 'primary';
    return 'neutral';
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
