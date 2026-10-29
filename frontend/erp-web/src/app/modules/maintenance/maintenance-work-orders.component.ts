import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { exportToCsv } from '../../shared/utils/csv-export';
import { OrgCurrencyService } from '../../core/organisation/org-currency.service';
import { MaintenanceService, MaintenanceWorkOrder, CreateWorkOrderRequest } from './maintenance.service';
import { AssetsService, Asset } from '../assets/assets.service';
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
  imports: [CommonModule, DatePipe, CurrencyPipe, FormsModule, RouterLink, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent],
  templateUrl: './maintenance-work-orders.component.html',
})
export class MaintenanceWorkOrdersComponent implements OnInit {
  private svc = inject(MaintenanceService);
  private assetsSvc = inject(AssetsService);
  readonly orgCurrency = inject(OrgCurrencyService);

  workOrders = signal<MaintenanceWorkOrder[]>([]);
  loading = signal(true);
  statusFilter = '';
  showModal = false;
  saving = signal(false);
  form: CreateWorkOrderRequest = { scheduleId: null, assetId: null, assetName: null, title: '', description: null, priority: 'Normal', assignedTo: null, dueDate: '', estimatedCost: 0 };

  private allAssets: Asset[] = [];
  assetSearch = signal('');
  assetDropdownOpen = signal(false);
  readonly assetSuggestions = computed(() => {
    const q = this.assetSearch().toLowerCase().trim();
    if (!q) return this.allAssets.slice(0, 8);
    return this.allAssets.filter(a =>
      a.name.toLowerCase().includes(q) || a.assetCode.toLowerCase().includes(q) || (a.category ?? '').toLowerCase().includes(q)
    ).slice(0, 8);
  });

  async ngOnInit() {
    await this.load();
    this.allAssets = await this.assetsSvc.getAssets().catch(() => []);
  }

  async load() {
    this.loading.set(true);
    try { this.workOrders.set(await this.svc.getWorkOrders(this.statusFilter || undefined)); }
    finally { this.loading.set(false); }
  }

  openNew() {
    this.form = { scheduleId: null, assetId: null, assetName: null, title: '', description: null, priority: 'Normal', assignedTo: null, dueDate: new Date().toISOString().slice(0, 10), estimatedCost: 0 };
    this.assetSearch.set('');
    this.assetDropdownOpen.set(false);
    this.showModal = true;
  }

  pickAsset(a: Asset): void {
    this.form.assetId = a.id;
    this.form.assetName = a.name;
    this.assetSearch.set(a.name);
    this.assetDropdownOpen.set(false);
  }

  clearAsset(): void {
    this.form.assetId = null;
    this.form.assetName = null;
    this.assetSearch.set('');
    this.assetDropdownOpen.set(false);
  }
  async save() {
    this.saving.set(true);
    try { await this.svc.createWorkOrder(this.form); this.showModal = false; await this.load(); }
    finally { this.saving.set(false); }
  }
  // ── Start confirmation ──────────────────────────────────────────────────────
  startTarget: MaintenanceWorkOrder | null = null;
  showStartModal = false;

  openStart(w: MaintenanceWorkOrder) { this.startTarget = w; this.showStartModal = true; }

  async confirmStart() {
    if (!this.startTarget) return;
    this.saving.set(true);
    try { await this.svc.updateStatus(this.startTarget.id, 'InProgress'); this.showStartModal = false; await this.load(); }
    finally { this.saving.set(false); }
  }

  async updateStatus(id: string, status: string) { await this.svc.updateStatus(id, status); await this.load(); }
  priorityClass(p: string) { return p === 'Critical' ? 'text-danger' : p === 'High' ? 'text-warning' : 'text-fg-muted'; }
  statusClass(s: string) { return s === 'Completed' ? 'text-success' : s === 'InProgress' ? 'text-primary' : s === 'Cancelled' ? 'text-fg-subtle' : 'text-fg-muted'; }

  sparkActualWidth(w: MaintenanceWorkOrder): number {
    if (w.actualCost === null || w.estimatedCost === 0) return 0;
    const max = Math.max(w.estimatedCost, w.actualCost);
    return Math.round((w.actualCost / max) * 100);
  }
  sparkEstWidth(w: MaintenanceWorkOrder): number {
    if (w.actualCost === null || w.estimatedCost === 0) return 100;
    const max = Math.max(w.estimatedCost, w.actualCost);
    return Math.round((w.estimatedCost / max) * 100);
  }

  isOverdue(w: MaintenanceWorkOrder): boolean {
    return w.status !== 'Completed' && w.status !== 'Cancelled' && new Date(w.dueDate) < new Date();
  }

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
