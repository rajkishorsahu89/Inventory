import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { MaintenanceService, MaintenanceWorkOrder, PartLineDto } from './maintenance.service';
import { ToastService } from '../../core/toast/toast.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';

@Component({
  selector: 'app-maintenance-work-order-detail',
  standalone: true,
  imports: [CommonModule, CurrencyPipe, DatePipe, FormsModule, RouterLink,
    PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent,
    BadgeComponent, IconComponent, ModalComponent],
  templateUrl: './maintenance-work-order-detail.component.html',
})
export class MaintenanceWorkOrderDetailComponent implements OnInit {
  private svc = inject(MaintenanceService);
  readonly orgCurrency = inject(OrgCurrencyService);
  private toast = inject(ToastService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  workOrder = signal<MaintenanceWorkOrder | null>(null);
  loading = signal(true);
  acting = signal(false);

  activeTab = signal<'details' | 'parts'>('details');

  // Parts
  partLines = signal<PartLineDto[]>([]);
  partsLoading = signal(false);
  partsActing = signal(false);
  showAddPartModal = signal(false);
  addPartForm = { productName: '', qtyRequired: 1, unit: 'pcs' };

  showStartModal = signal(false);
  showCompleteModal = signal(false);
  completionNotes = '';
  actualCost: number | null = null;

  private get id(): string { return this.route.snapshot.paramMap.get('id')!; }

  async ngOnInit() { await this.load(); }

  async load() {
    this.loading.set(true);
    try {
      const wo = await this.svc.getWorkOrder(this.id);
      this.workOrder.set(wo ?? null);
      if (!wo) { this.toast.error('Work order not found.'); this.router.navigate(['/maintenance/work-orders']); return; }
      await this.loadParts();
    } finally { this.loading.set(false); }
  }

  async loadParts() {
    this.partsLoading.set(true);
    try { this.partLines.set(await this.svc.getPartLines(this.id)); }
    catch { }
    finally { this.partsLoading.set(false); }
  }

  openAddPart() { this.addPartForm = { productName: '', qtyRequired: 1, unit: 'pcs' }; this.showAddPartModal.set(true); }

  async saveAddPart() {
    if (!this.addPartForm.productName.trim()) return;
    this.partsActing.set(true);
    try {
      await this.svc.addPartLine(this.id, { productName: this.addPartForm.productName, qtyRequired: this.addPartForm.qtyRequired, unit: this.addPartForm.unit });
      this.toast.success('Part added.');
      this.showAddPartModal.set(false);
      await this.loadParts();
    } catch { this.toast.error('Failed to add part.'); }
    finally { this.partsActing.set(false); }
  }

  async removePart(lineId: string) {
    this.partsActing.set(true);
    try { await this.svc.removePartLine(this.id, lineId); await this.loadParts(); }
    catch { this.toast.error('Failed to remove part.'); }
    finally { this.partsActing.set(false); }
  }

  async issuePart(lineId: string) {
    this.partsActing.set(true);
    try { await this.svc.issueParts(this.id, lineId); this.toast.success('Parts issued.'); await this.loadParts(); }
    catch { this.toast.error('Failed to issue parts.'); }
    finally { this.partsActing.set(false); }
  }

  slaStatus(wo: MaintenanceWorkOrder): { responseOk: boolean | null; resolutionOk: boolean | null; resolutionHrsLeft: number | null } {
    const responseOk = wo.slaResponseHours ? !wo.responseBreached : null;
    let resolutionOk: boolean | null = null;
    let resolutionHrsLeft: number | null = null;
    if (wo.slaResolutionHours) {
      if (wo.resolutionBreached) { resolutionOk = false; }
      else if (wo.status === 'Completed') { resolutionOk = true; }
      else {
        const deadline = new Date(wo.openedAt ?? wo.createdAt).getTime() + wo.slaResolutionHours * 3600000;
        resolutionHrsLeft = Math.round((deadline - Date.now()) / 3600000);
        resolutionOk = resolutionHrsLeft > 0;
      }
    }
    return { responseOk, resolutionOk, resolutionHrsLeft };
  }

  async startWork() {
    this.acting.set(true);
    try {
      await this.svc.updateStatus(this.id, 'InProgress');
      this.toast.success('Work order started.');
      this.showStartModal.set(false);
      await this.load();
    } catch { this.toast.error('Failed to update status.'); }
    finally { this.acting.set(false); }
  }

  openComplete() {
    this.completionNotes = '';
    this.actualCost = this.workOrder()?.estimatedCost ?? null;
    this.showCompleteModal.set(true);
  }

  async doComplete() {
    this.acting.set(true);
    try {
      await this.svc.updateStatus(this.id, 'Completed', this.completionNotes || undefined, this.actualCost ?? undefined);
      this.toast.success('Work order completed.');
      this.showCompleteModal.set(false);
      await this.load();
    } catch { this.toast.error('Failed to complete work order.'); }
    finally { this.acting.set(false); }
  }

  async cancelWork() {
    this.acting.set(true);
    try {
      await this.svc.updateStatus(this.id, 'Cancelled');
      this.toast.info('Work order cancelled.');
      await this.load();
    } catch { this.toast.error('Failed to cancel work order.'); }
    finally { this.acting.set(false); }
  }

  priorityTone(p: string): 'danger' | 'warning' | 'neutral' {
    if (p === 'Critical') return 'danger';
    if (p === 'High') return 'warning';
    return 'neutral';
  }

  statusTone(s: string): 'success' | 'primary' | 'warning' | 'neutral' {
    if (s === 'Completed') return 'success';
    if (s === 'InProgress') return 'primary';
    if (s === 'Open') return 'warning';
    return 'neutral';
  }

  isOverdue(wo: MaintenanceWorkOrder): boolean {
    return wo.status !== 'Completed' && wo.status !== 'Cancelled' && new Date(wo.dueDate) < new Date();
  }

  isOverBudget(wo: MaintenanceWorkOrder): boolean {
    return wo.actualCost !== null && wo.actualCost > wo.estimatedCost;
  }

  estimatedBarWidth(wo: MaintenanceWorkOrder): number {
    if (wo.actualCost === null || wo.estimatedCost === 0) return 100;
    const max = Math.max(wo.estimatedCost, wo.actualCost);
    return Math.round((wo.estimatedCost / max) * 100);
  }

  actualBarWidth(wo: MaintenanceWorkOrder): number {
    if (wo.actualCost === null) return 0;
    const max = Math.max(wo.estimatedCost, wo.actualCost);
    return max === 0 ? 0 : Math.round((wo.actualCost / max) * 100);
  }

  costVariance(wo: MaintenanceWorkOrder): number {
    return Math.abs((wo.estimatedCost) - (wo.actualCost ?? 0));
  }
}
