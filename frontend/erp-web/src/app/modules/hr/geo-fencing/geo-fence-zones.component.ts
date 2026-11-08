import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { Branch, BranchService } from '../branches/branch.service';
import { GeoFenceZone, GeoFenceZoneService } from './geo-fence-zone.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-geo-fence-zones',
  standalone: true,
  imports: [
    FormsModule, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, InputComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './geo-fence-zones.component.html',
})
export class GeoFenceZonesComponent implements OnInit {
  private readonly zoneService = inject(GeoFenceZoneService);
  private readonly branchService = inject(BranchService);
  private readonly toast = inject(ToastService);

  zones = signal<GeoFenceZone[]>([]);
  branches = signal<Branch[]>([]);
  loading = signal(true);
  search = signal('');

  filteredZones = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.zones();
    return this.zones().filter((z) => z.name.toLowerCase().includes(term));
  });

  page = signal(1);
  readonly pageSize = PAGE_SIZE;
  pagedZones = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.filteredZones().slice(start, start + this.pageSize);
  });

  activeCount = computed(() => this.zones().filter((z) => z.isActive).length);

  branchName(branchId: string | null): string {
    if (!branchId) return 'All branches';
    return this.branches().find(b => b.id === branchId)?.name ?? 'Unknown branch';
  }

  addingZone = signal(false);
  addForm = { name: '', latitude: 0, longitude: 0, radiusMeters: 200 };
  addSelectedBranchId = signal('');
  addSaving = signal(false);
  confirmDeleteZone = signal<GeoFenceZone | null>(null);

  editingZone = signal<GeoFenceZone | null>(null);
  editingForm = { name: '', latitude: 0, longitude: 0, radiusMeters: 200, isActive: true, branchId: null as string | null };
  saving = signal(false);
  deletingId = signal<string | null>(null);
  togglingId = signal<string | null>(null);

  constructor() {
    effect(() => { this.search(); this.page.set(1); });
  }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [zones, branches] = await Promise.all([
        this.zoneService.getAll(),
        this.branchService.getAll(),
      ]);
      this.zones.set(zones);
      this.branches.set(branches);
    } finally {
      this.loading.set(false);
    }
  }

  startAdd(): void {
    this.addForm = { name: '', latitude: 0, longitude: 0, radiusMeters: 200 };
    this.addSelectedBranchId.set('');
    this.addingZone.set(true);
  }

  onAddBranchChange(branchId: string): void {
    this.addSelectedBranchId.set(branchId);
    if (!branchId) return;
    const branch = this.branches().find(b => b.id === branchId);
    if (branch?.latitude != null && branch?.longitude != null) {
      this.addForm.latitude = branch.latitude;
      this.addForm.longitude = branch.longitude;
    }
  }

  cancelAdd(): void {
    this.addingZone.set(false);
  }

  async confirmAdd(): Promise<void> {
    if (!this.addForm.name.trim()) return;
    this.addSaving.set(true);
    try {
      const branchId = this.addSelectedBranchId() || null;
      const id = await this.zoneService.create({
        name: this.addForm.name.trim(),
        latitude: Number(this.addForm.latitude),
        longitude: Number(this.addForm.longitude),
        radiusMeters: Number(this.addForm.radiusMeters),
        branchId,
      });
      this.zones.update((list) => [...list, {
        id,
        name: this.addForm.name.trim(),
        latitude: Number(this.addForm.latitude),
        longitude: Number(this.addForm.longitude),
        radiusMeters: Number(this.addForm.radiusMeters),
        isActive: true,
        branchId,
      }]);
      this.addingZone.set(false);
      this.toast.success('Geo-fence zone added.');
    } catch {
      this.toast.error('Could not add this zone — the name may already be in use.');
    } finally {
      this.addSaving.set(false);
    }
  }

  openEditModal(zone: GeoFenceZone): void {
    this.editingZone.set(zone);
    this.editingForm = {
      name: zone.name,
      latitude: zone.latitude,
      longitude: zone.longitude,
      radiusMeters: zone.radiusMeters,
      isActive: zone.isActive,
      branchId: zone.branchId,
    };
  }

  closeEditModal(): void {
    this.editingZone.set(null);
  }

  async confirmEdit(): Promise<void> {
    const zone = this.editingZone();
    if (!zone || !this.editingForm.name.trim()) return;
    this.saving.set(true);
    try {
      const request = {
        name: this.editingForm.name.trim(),
        latitude: Number(this.editingForm.latitude),
        longitude: Number(this.editingForm.longitude),
        radiusMeters: Number(this.editingForm.radiusMeters),
        isActive: this.editingForm.isActive,
        branchId: this.editingForm.branchId,
      };
      await this.zoneService.update(zone.id, request);
      this.zones.update((list) => list.map((z) => z.id === zone.id ? { ...z, ...request } : z));
      this.closeEditModal();
      this.toast.success('Zone updated.');
    } catch {
      this.toast.error('Could not update this zone.');
    } finally {
      this.saving.set(false);
    }
  }

  async toggleActive(zone: GeoFenceZone): Promise<void> {
    this.togglingId.set(zone.id);
    try {
      await this.zoneService.update(zone.id, { ...zone, isActive: !zone.isActive });
      this.zones.update((list) => list.map((z) => z.id === zone.id ? { ...z, isActive: !z.isActive } : z));
    } catch {
      this.toast.error('Could not update this zone.');
    } finally {
      this.togglingId.set(null);
    }
  }

  promptDelete(zone: GeoFenceZone): void {
    this.confirmDeleteZone.set(zone);
  }

  cancelDelete(): void {
    this.confirmDeleteZone.set(null);
  }

  async confirmDelete(): Promise<void> {
    const zone = this.confirmDeleteZone();
    if (!zone) return;
    this.confirmDeleteZone.set(null);
    this.deletingId.set(zone.id);
    try {
      await this.zoneService.delete(zone.id);
      this.zones.update((list) => list.filter((z) => z.id !== zone.id));
      this.toast.success('Zone deleted.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not delete this zone.');
    } finally {
      this.deletingId.set(null);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') {
      return err.error.error;
    }
    return null;
  }
}
