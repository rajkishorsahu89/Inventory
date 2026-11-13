import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { InventoryService, WarehouseMaster, CreateWarehouseRequest, UpdateWarehouseRequest } from './inventory.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';

@Component({
  selector: 'app-inventory-warehouses',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, BadgeComponent, InputComponent,
    ModalComponent, StatCardComponent, SkeletonComponent, EmptyStateComponent, IconComponent],
  templateUrl: './inventory-warehouses.component.html',
})
export class InventoryWarehousesComponent implements OnInit {
  constructor(private inventoryService: InventoryService) {}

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
    if (!this.form.code.trim() || !this.form.name.trim()) {
      this.modalError.set('Code and Name are required.');
      return;
    }
    this.saving.set(true);
    this.modalError.set(null);
    try {
      if (this.editingId()) {
        const req: UpdateWarehouseRequest = { code: this.form.code, name: this.form.name, description: this.form.description || null, isActive: this.form.isActive };
        await this.inventoryService.updateWarehouseMaster(this.editingId()!, req);
      } else {
        const req: CreateWarehouseRequest = { code: this.form.code, name: this.form.name, description: this.form.description || null };
        await this.inventoryService.createWarehouseMaster(req);
      }
      await this.load();
      this.showModal.set(false);
    } catch (e: any) {
      this.modalError.set(e?.error?.message ?? 'Failed to save warehouse.');
    } finally {
      this.saving.set(false);
    }
  }

  async confirmAndDelete() {
    const w = this.confirmDelete();
    if (!w) return;
    this.confirmDelete.set(null);
    this.actingId.set(w.id);
    try { await this.inventoryService.deleteWarehouseMaster(w.id); await this.load(); }
    finally { this.actingId.set(null); }
  }
}
