import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { InventoryService, WarehouseMaster, CreateWarehouseRequest, UpdateWarehouseRequest, BinLocation, CreateBinLocationRequest, UpdateBinLocationRequest } from './inventory.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';

@Component({
  selector: 'app-inventory-warehouses',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, ButtonComponent, BadgeComponent, InputComponent,
    ModalComponent, StatCardComponent, SkeletonComponent, EmptyStateComponent, IconComponent],
  templateUrl: './inventory-warehouses.component.html',
})
export class InventoryWarehousesComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly toast = inject(ToastService);

  // ── Warehouses ────────────────────────────────────────────────────────────
  warehouses = signal<WarehouseMaster[]>([]);
  loading = signal(false);
  saving = signal(false);
  modalError = signal<string | null>(null);
  showModal = signal(false);
  editingId = signal<string | null>(null);
  actingId = signal<string | null>(null);
  confirmDelete = signal<WarehouseMaster | null>(null);
  form = { code: '', name: '', description: '', isActive: true };

  readonly activeCount = computed(() => this.warehouses().filter(w => w.isActive).length);

  // ── Bin Locations ─────────────────────────────────────────────────────────
  selectedWarehouse = signal<WarehouseMaster | null>(null);
  binLocations = signal<BinLocation[]>([]);
  loadingBins = signal(false);
  showBinModal = signal(false);
  editingBinId = signal<string | null>(null);
  savingBin = signal(false);
  binModalError = signal<string | null>(null);
  binForm = { code: '', name: '', description: '' };

  ngOnInit() { this.load(); }

  async load() {
    this.loading.set(true);
    try { this.warehouses.set(await this.inventoryService.getWarehouseMasters()); }
    finally { this.loading.set(false); }
  }

  openAdd() {
    this.editingId.set(null);
    this.form = { code: '', name: '', description: '', isActive: true };
    this.modalError.set(null);
    this.showModal.set(true);
  }

  openEdit(w: WarehouseMaster) {
    this.editingId.set(w.id);
    this.form = { code: w.code, name: w.name, description: w.description ?? '', isActive: w.isActive };
    this.modalError.set(null);
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); }

  async save() {
    if (!this.form.code.trim() || !this.form.name.trim()) { this.modalError.set('Code and Name are required.'); return; }
    this.saving.set(true);
    this.modalError.set(null);
    try {
      if (this.editingId()) {
        await this.inventoryService.updateWarehouseMaster(this.editingId()!, { code: this.form.code, name: this.form.name, description: this.form.description || null, isActive: this.form.isActive } as UpdateWarehouseRequest);
      } else {
        await this.inventoryService.createWarehouseMaster({ code: this.form.code, name: this.form.name, description: this.form.description || null } as CreateWarehouseRequest);
      }
      await this.load(); this.showModal.set(false);
    } catch (e: any) { this.modalError.set(e?.error?.message ?? 'Failed to save warehouse.'); }
    finally { this.saving.set(false); }
  }

  async confirmAndDelete() {
    const w = this.confirmDelete();
    if (!w) return;
    this.confirmDelete.set(null);
    this.actingId.set(w.id);
    try { await this.inventoryService.deleteWarehouseMaster(w.id); await this.load(); }
    finally { this.actingId.set(null); }
  }

  // ── Bin location methods ──────────────────────────────────────────────────

  async openBins(w: WarehouseMaster) {
    this.selectedWarehouse.set(w);
    this.loadingBins.set(true);
    try { this.binLocations.set(await this.inventoryService.getBinLocations(w.id)); }
    finally { this.loadingBins.set(false); }
  }

  closeBins() { this.selectedWarehouse.set(null); this.binLocations.set([]); }

  openAddBin() {
    this.editingBinId.set(null);
    this.binForm = { code: '', name: '', description: '' };
    this.binModalError.set(null);
    this.showBinModal.set(true);
  }

  openEditBin(b: BinLocation) {
    this.editingBinId.set(b.id);
    this.binForm = { code: b.code, name: b.name, description: b.description ?? '' };
    this.binModalError.set(null);
    this.showBinModal.set(true);
  }

  closeBinModal() { this.showBinModal.set(false); }

  async saveBin() {
    const w = this.selectedWarehouse();
    if (!w) return;
    if (!this.binForm.code.trim() || !this.binForm.name.trim()) { this.binModalError.set('Code and Name are required.'); return; }
    this.savingBin.set(true);
    this.binModalError.set(null);
    try {
      if (this.editingBinId()) {
        await this.inventoryService.updateBinLocation(this.editingBinId()!, { code: this.binForm.code, name: this.binForm.name, description: this.binForm.description || null } as UpdateBinLocationRequest);
      } else {
        await this.inventoryService.createBinLocation({ warehouseId: w.id, code: this.binForm.code, name: this.binForm.name, description: this.binForm.description || null } as CreateBinLocationRequest);
      }
      this.binLocations.set(await this.inventoryService.getBinLocations(w.id));
      this.showBinModal.set(false);
      this.toast.success('Bin location saved.');
    } catch (e: any) { this.binModalError.set(e?.error?.message ?? 'Failed to save.'); }
    finally { this.savingBin.set(false); }
  }

  async deleteBin(b: BinLocation) {
    const w = this.selectedWarehouse();
    if (!w) return;
    try {
      await this.inventoryService.deleteBinLocation(b.id);
      this.binLocations.set(await this.inventoryService.getBinLocations(w.id));
      this.toast.success('Bin location removed.');
    } catch { this.toast.error('Failed to delete bin location.'); }
  }
}
