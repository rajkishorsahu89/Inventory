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
import { IconComponent } from '../../shared/components/icon.component';
import { QualityService, QualityInspection, CreateQualityLineRequest } from './quality.service';
import { RouterLink } from '@angular/router';
import { PurchasingService, PurchaseOrder } from '../purchasing/purchasing.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { ProductionService, WorkOrder } from '../production/production.service';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';

@Component({
  selector: 'app-quality-inspections',
  standalone: true,
  imports: [FormsModule, DatePipe, RouterLink, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './quality-inspections.component.html',
})
export class QualityInspectionsComponent implements OnInit {
  private readonly service = inject(QualityService);
  private readonly purchasingService = inject(PurchasingService);
  private readonly inventoryService = inject(InventoryService);
  private readonly productionService = inject(ProductionService);

  inspections = signal<QualityInspection[]>([]);
  products = signal<Product[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  expandedId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  showCloseModal = signal(false);
  saving = signal(false);
  modalError = signal('');

  form = { referenceType: 'General', referenceId: '', inspectorName: '', notes: '' };
  formLines: { productId: string; productName: string; qty: number }[] = [];

  closingId = signal<string | null>(null);
  closeForm = { overallResult: 'Passed', lineResults: [] as { lineId: string; result: string; notes: string }[] };

  showCaModal = signal(false);
  caInspectionId = signal<string | null>(null);
  caForm = { title: '', assignedTo: '', dueDate: '' };
  caSaving = signal(false);

  approvedPOs = signal<PurchaseOrder[]>([]);
  workOrders = signal<WorkOrder[]>([]);
  referenceTypeOptions: SelectOption[] = [
    { value: 'General', label: 'General' },
    { value: 'PO', label: 'Purchase Order' },
    { value: 'WorkOrder', label: 'Work Order' },
  ];
  resultOptions: SelectOption[] = [{ value: 'Passed', label: 'Passed' }, { value: 'Failed', label: 'Failed' }];
  lineResultOptions: SelectOption[] = [{ value: 'Pass', label: 'Pass' }, { value: 'Fail', label: 'Fail' }];

  poOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select PO —' },
    ...this.approvedPOs().map(po => ({ value: po.id, label: `${po.poNumber} · ${po.supplierName}` })),
  ]);

  woOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select work order —' },
    ...this.workOrders()
      .filter(wo => wo.status !== 'Cancelled')
      .map(wo => ({ value: wo.id, label: `${wo.woNumber} · ${wo.productName} (${wo.status})` })),
  ]);

  productOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select product —' },
    ...this.products().filter(p => p.isActive).map(p => ({
      value: p.id,
      label: `${p.name} (${p.currentStock} ${p.unit})`,
    })),
  ]);

  filteredInspections = computed(() => {
    const q = this.search().toLowerCase();
    return this.inspections().filter(i =>
      !q || i.inspectorName.toLowerCase().includes(q) || i.referenceType.toLowerCase().includes(q)
    );
  });

  pendingCount = computed(() => this.inspections().filter(i => i.status === 'Pending').length);
  passedCount = computed(() => this.inspections().filter(i => i.status === 'Passed').length);
  failedCount = computed(() => this.inspections().filter(i => i.status === 'Failed').length);

  statusTone(status: string): BadgeTone {
    return ({ Pending: 'warning', Passed: 'success', Failed: 'danger' } as Record<string, BadgeTone>)[status] ?? 'neutral';
  }

  lineTone(result: string): BadgeTone {
    return ({ Pass: 'success', Fail: 'danger', Pending: 'neutral' } as Record<string, BadgeTone>)[result] ?? 'neutral';
  }

  async ngOnInit() {
    const [, pos, products, wos] = await Promise.all([
      this.load(),
      this.purchasingService.getOrders(),
      this.inventoryService.getAll(),
      this.productionService.getWorkOrders().catch(() => [] as WorkOrder[]),
    ]);
    this.approvedPOs.set(pos.filter(po => po.status === 'Approved'));
    this.products.set(products);
    this.workOrders.set(wos);
  }

  private async load() {
    this.loading.set(true);
    try { this.inspections.set(await this.service.getInspections()); } finally { this.loading.set(false); }
  }

  toggleExpand(id: string) { this.expandedId.set(this.expandedId() === id ? null : id); }

  openAdd() {
    this.form = { referenceType: 'General', referenceId: '', inspectorName: '', notes: '' };
    this.formLines = [{ productId: '', productName: '', qty: 1 }];
    this.modalError.set('');
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); }
  addLine() { this.formLines.push({ productId: '', productName: '', qty: 1 }); }
  removeLine(i: number) { this.formLines.splice(i, 1); }

  pickProduct(i: number, productId: string) {
    const p = this.products().find(p => p.id === productId);
    this.formLines[i].productName = p ? p.name : '';
  }

  async submit() {
    if (!this.form.inspectorName.trim()) { this.modalError.set('Inspector name is required.'); return; }
    if (this.formLines.length === 0) { this.modalError.set('Add at least one line.'); return; }
    this.saving.set(true);
    try {
      await this.service.createInspection({
        referenceType: this.form.referenceType,
        referenceId: this.form.referenceId || null,
        inspectorName: this.form.inspectorName,
        notes: this.form.notes || null,
        lines: this.formLines as CreateQualityLineRequest[],
      });
      await this.load(); this.closeModal();
    } catch { this.modalError.set('Failed to create inspection.'); } finally { this.saving.set(false); }
  }

  openClose(inspection: QualityInspection) {
    this.closingId.set(inspection.id);
    this.closeForm = {
      overallResult: 'Passed',
      lineResults: inspection.lines.map(l => ({ lineId: l.id, result: 'Pass', notes: '' })),
    };
    this.showCloseModal.set(true);
  }

  closeCloseModal() { this.showCloseModal.set(false); this.closingId.set(null); }

  closingInspection = computed(() => this.inspections().find(i => i.id === this.closingId()) ?? null);

  async submitClose() {
    const id = this.closingId();
    if (!id) return;
    this.saving.set(true);
    const failed = this.closeForm.overallResult === 'Failed';
    try {
      await this.service.closeInspection(id, {
        overallResult: this.closeForm.overallResult,
        lineResults: this.closeForm.lineResults.map(l => ({ lineId: l.lineId, result: l.result, notes: l.notes || null })),
      });
      await this.load();
      this.closeCloseModal();
      if (failed) {
        this.caInspectionId.set(id);
        this.caForm = { title: '', assignedTo: '', dueDate: '' };
        this.showCaModal.set(true);
      }
    } catch { } finally { this.saving.set(false); }
  }

  closeCaModal() { this.showCaModal.set(false); this.caInspectionId.set(null); }

  async submitCa() {
    const inspectionId = this.caInspectionId();
    if (!inspectionId || !this.caForm.title.trim()) return;
    this.caSaving.set(true);
    try {
      await this.service.createCorrectiveAction({
        inspectionId,
        title: this.caForm.title,
        description: null,
        assignedTo: this.caForm.assignedTo || null,
        dueDate: this.caForm.dueDate || null,
      });
      this.closeCaModal();
    } catch { } finally { this.caSaving.set(false); }
  }

  reInspect(inspection: QualityInspection) {
    this.form = {
      referenceType: inspection.referenceType,
      referenceId: inspection.referenceId ?? '',
      inspectorName: inspection.inspectorName,
      notes: `Re-inspection of failed ${inspection.referenceType} inspection`,
    };
    this.formLines = inspection.lines.map(l => ({ productId: l.productId, productName: l.productName, qty: l.qty }));
    this.modalError.set('');
    this.showModal.set(true);
  }
}
