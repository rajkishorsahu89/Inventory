import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { MaintenanceService, MaintenanceSchedule, CreateScheduleRequest } from './maintenance.service';
import { ToastService } from '../../core/toast/toast.service';
import { AssetsService, Asset } from '../assets/assets.service';
import { PurchasingService, Supplier } from '../purchasing/purchasing.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';

@Component({
  selector: 'app-maintenance-schedules',
  standalone: true,
  imports: [CommonModule, DatePipe, FormsModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent],
  templateUrl: './maintenance-schedules.component.html',
})
export class MaintenanceSchedulesComponent implements OnInit {
  private svc = inject(MaintenanceService);
  private assetsSvc = inject(AssetsService);
  private purchasingSvc = inject(PurchasingService);
  private toast = inject(ToastService);
  private router = inject(Router);

  schedules = signal<MaintenanceSchedule[]>([]);
  loading = signal(true);
  saving = signal(false);
  acting = signal<string | null>(null);

  // ── New / Edit schedule modal ───────────────────────────────────────────────
  showModal = false;
  editId: string | null = null;
  form: CreateScheduleRequest = { title: '', assetId: null, assetName: null, frequency: 'Monthly', nextDueDate: '', assignedTo: null, instructions: null, scheduleType: 'Time', meterUnit: null, meterThreshold: null };

  // ── Log meter reading modal ─────────────────────────────────────────────────
  meterTarget: MaintenanceSchedule | null = null;
  showMeterModal = false;
  meterReadingValue = 0;
  loggingMeter = signal(false);

  // ── Asset picker ────────────────────────────────────────────────────────────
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

  // ── Generate PO modal ───────────────────────────────────────────────────────
  poSchedule: MaintenanceSchedule | null = null;
  showPoModal = false;
  allSuppliers: Supplier[] = [];
  supplierSearch = signal('');
  supplierDropdownOpen = signal(false);
  readonly supplierSuggestions = computed(() => {
    const q = this.supplierSearch().toLowerCase().trim();
    if (!q) return this.allSuppliers.slice(0, 8);
    return this.allSuppliers.filter(s => s.name.toLowerCase().includes(q)).slice(0, 8);
  });
  poSupplierId = '';
  poSupplierName = '';
  poExpectedDate = '';
  poNotes = '';
  generatingPo = signal(false);

  // ── Pause / Activate confirmation ───────────────────────────────────────────
  toggleTarget: MaintenanceSchedule | null = null;
  showToggleModal = false;

  // ── Delete confirmation ─────────────────────────────────────────────────────
  deleteTarget: MaintenanceSchedule | null = null;
  showDeleteModal = false;

  // ── Generate WO confirmation ─────────────────────────────────────────────────
  generateWoTarget: MaintenanceSchedule | null = null;
  showGenerateWoModal = false;
  generating = signal<string | null>(null);

  async ngOnInit() {
    await this.load();
    this.allAssets = await this.assetsSvc.getAssets().catch(() => []);
    this.allSuppliers = await this.purchasingSvc.getSuppliers().catch(() => []);
  }

  async load() {
    this.loading.set(true);
    try { this.schedules.set(await this.svc.getSchedules()); }
    finally { this.loading.set(false); }
  }

  // ── Schedule CRUD ────────────────────────────────────────────────────────────
  openNew() {
    this.editId = null;
    this.form = { title: '', assetId: null, assetName: null, frequency: 'Monthly', nextDueDate: new Date().toISOString().slice(0, 10), assignedTo: null, instructions: null, scheduleType: 'Time', meterUnit: null, meterThreshold: null };
    this.assetSearch.set(''); this.assetDropdownOpen.set(false);
    this.showModal = true;
  }

  openEdit(s: MaintenanceSchedule) {
    this.editId = s.id;
    this.form = { title: s.title, assetId: s.assetId, assetName: s.assetName, frequency: s.frequency, nextDueDate: s.nextDueDate.slice(0, 10), assignedTo: s.assignedTo, instructions: s.instructions, scheduleType: s.scheduleType || 'Time', meterUnit: s.meterUnit, meterThreshold: s.meterThreshold };
    this.assetSearch.set(s.assetName ?? ''); this.assetDropdownOpen.set(false);
    this.showModal = true;
  }

  // ── Meter reading ────────────────────────────────────────────────────────────
  openMeterModal(s: MaintenanceSchedule) {
    this.meterTarget = s;
    this.meterReadingValue = s.currentMeterReading ?? 0;
    this.showMeterModal = true;
  }

  async confirmLogMeter() {
    if (!this.meterTarget) return;
    this.loggingMeter.set(true);
    try {
      const result = await this.svc.logMeterReading(this.meterTarget.id, this.meterReadingValue);
      this.showMeterModal = false;
      await this.load();
      if (result.triggeredWorkOrderId) {
        this.toast.success('Meter threshold crossed — work order generated!');
        this.router.navigate(['/maintenance/work-orders', result.triggeredWorkOrderId]);
      } else {
        this.toast.success('Meter reading logged.');
      }
    } catch { this.toast.error('Failed to log meter reading.'); }
    finally { this.loggingMeter.set(false); }
  }

  async save() {
    this.saving.set(true);
    try {
      if (this.editId) await this.svc.updateSchedule(this.editId, this.form);
      else await this.svc.createSchedule(this.form);
      this.showModal = false; await this.load();
    } finally { this.saving.set(false); }
  }

  // ── Asset picker helpers ─────────────────────────────────────────────────────
  pickAsset(a: Asset): void { this.form.assetId = a.id; this.form.assetName = a.name; this.assetSearch.set(a.name); this.assetDropdownOpen.set(false); }
  clearAsset(): void { this.form.assetId = null; this.form.assetName = null; this.assetSearch.set(''); this.assetDropdownOpen.set(false); }

  // ── Toggle (Pause/Activate) ─────────────────────────────────────────────────
  openToggle(s: MaintenanceSchedule) { this.toggleTarget = s; this.showToggleModal = true; }
  async confirmToggle() {
    if (!this.toggleTarget) return;
    this.acting.set(this.toggleTarget.id);
    try { await this.svc.toggleSchedule(this.toggleTarget.id); this.showToggleModal = false; await this.load(); }
    finally { this.acting.set(null); }
  }

  // ── Delete ──────────────────────────────────────────────────────────────────
  openDelete(s: MaintenanceSchedule) { this.deleteTarget = s; this.showDeleteModal = true; }
  async confirmDelete() {
    if (!this.deleteTarget) return;
    this.acting.set(this.deleteTarget.id);
    try { await this.svc.deleteSchedule(this.deleteTarget.id); this.showDeleteModal = false; await this.load(); }
    finally { this.acting.set(null); }
  }

  // ── Generate WO ──────────────────────────────────────────────────────────────
  openGenerateWo(s: MaintenanceSchedule) { this.generateWoTarget = s; this.showGenerateWoModal = true; }

  async confirmGenerateWo() {
    if (!this.generateWoTarget) return;
    this.generating.set(this.generateWoTarget.id);
    try { await this.svc.generateWorkOrder(this.generateWoTarget.id); this.showGenerateWoModal = false; await this.load(); }
    finally { this.generating.set(null); }
  }

  // ── Generate PO ──────────────────────────────────────────────────────────────
  openGeneratePo(s: MaintenanceSchedule) {
    this.poSchedule = s;
    this.poSupplierId = ''; this.poSupplierName = '';
    this.poExpectedDate = ''; this.poNotes = '';
    this.supplierSearch.set(''); this.supplierDropdownOpen.set(false);
    this.showPoModal = true;
  }

  pickSupplier(s: Supplier) {
    this.poSupplierId = s.id; this.poSupplierName = s.name;
    this.supplierSearch.set(s.name); this.supplierDropdownOpen.set(false);
  }
  clearSupplier() { this.poSupplierId = ''; this.poSupplierName = ''; this.supplierSearch.set(''); }

  async confirmGeneratePo() {
    if (!this.poSchedule || !this.poSupplierId) return;
    this.generatingPo.set(true);
    try {
      await this.svc.generatePo(this.poSchedule.id, this.poSupplierId, this.poSupplierName, this.poExpectedDate || undefined, this.poNotes || undefined);
      this.showPoModal = false; await this.load();
    } finally { this.generatingPo.set(false); }
  }
}
