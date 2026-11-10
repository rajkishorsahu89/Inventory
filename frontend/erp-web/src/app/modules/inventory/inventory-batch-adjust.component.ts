import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { IconComponent } from '../../shared/components/icon.component';
import { CardComponent } from '../../shared/components/card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { ToastService } from '../../core/toast/toast.service';
import { InventoryService, Product, AdjustmentBatchLine } from './inventory.service';
import { UsersService, OrgUser } from '../organisation/users/users.service';

const MOVEMENT_TYPE_OPTIONS: SelectOption[] = [
  { value: 'In', label: 'Stock In' },
  { value: 'Out', label: 'Stock Out' },
  { value: 'Adjustment', label: 'Adjustment' },
];

type AdjEntry = { movementType: string; quantity: number; note: string };

@Component({
  selector: 'app-inventory-batch-adjust',
  standalone: true,
  imports: [CommonModule, FormsModule, PageHeaderComponent, ButtonComponent, InputComponent,
    SelectComponent, BadgeComponent, SkeletonComponent, IconComponent, CardComponent,
    TableToolbarComponent, EmptyStateComponent, ModalComponent],
  templateUrl: './inventory-batch-adjust.component.html',
})
export class InventoryBatchAdjustComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  products = signal<Product[]>([]);
  users = signal<OrgUser[]>([]);
  loading = signal(true);
  saving = signal(false);
  search = signal('');
  selectedIds = signal<Set<string>>(new Set());
  adjData: Record<string, AdjEntry> = {};

  // Approver picker
  showApproverModal = signal(false);
  selectedApproverIds = signal<Set<string>>(new Set());
  approverSearch = '';

  readonly movementTypeOptions = MOVEMENT_TYPE_OPTIONS;

  get searchValue(): string { return this.search(); }
  set searchValue(v: string) { this.search.set(v); }

  filteredProducts = computed(() => {
    const q = this.search().toLowerCase();
    return this.products().filter(p =>
      p.isActive && (!q || p.name.toLowerCase().includes(q) || p.sku.toLowerCase().includes(q))
    );
  });

  selectedCount = computed(() => this.selectedIds().size);

  allSelected = computed(() => {
    const fp = this.filteredProducts();
    return fp.length > 0 && fp.every(p => this.selectedIds().has(p.id));
  });

  get filteredApprovers(): OrgUser[] {
    const q = this.approverSearch.toLowerCase();
    return this.users().filter(u => u.isActive &&
      (!q || `${u.firstName} ${u.lastName}`.toLowerCase().includes(q) || u.email.toLowerCase().includes(q))
    );
  }

  get selectedApprovers(): OrgUser[] {
    return this.users().filter(u => this.selectedApproverIds().has(u.id));
  }

  initials(u: OrgUser): string {
    return `${u.firstName[0] ?? ''}${u.lastName[0] ?? ''}`.toUpperCase();
  }

  avatarColor(u: OrgUser): string {
    const colors = ['bg-violet-500','bg-blue-500','bg-green-500','bg-orange-500','bg-pink-500','bg-teal-500'];
    const idx = (u.firstName.charCodeAt(0) + u.lastName.charCodeAt(0)) % colors.length;
    return colors[idx];
  }

  toggleApprover(id: string) {
    const next = new Set(this.selectedApproverIds());
    if (next.has(id)) next.delete(id); else next.add(id);
    this.selectedApproverIds.set(next);
  }

  isApproverSelected(id: string) { return this.selectedApproverIds().has(id); }

  openApproverModal() {
    if (this.selectedCount() === 0) {
      this.toast.error('Select at least one product first.');
      return;
    }
    this.approverSearch = '';
    this.showApproverModal.set(true);
  }

  closeApproverModal() { this.showApproverModal.set(false); }

  async ngOnInit() {
    this.loading.set(true);
    try {
      const [products, users] = await Promise.all([
        this.inventoryService.getAll(),
        this.usersService.getUsers(),
      ]);
      this.products.set(products);
      this.users.set(users);
    } finally { this.loading.set(false); }
  }

  isSelected(id: string): boolean { return this.selectedIds().has(id); }

  toggleSelect(id: string): void {
    const next = new Set(this.selectedIds());
    if (next.has(id)) {
      next.delete(id);
    } else {
      next.add(id);
      if (!this.adjData[id]) {
        this.adjData[id] = { movementType: 'Adjustment', quantity: 1, note: '' };
      }
    }
    this.selectedIds.set(next);
  }

  toggleAll(): void {
    const fp = this.filteredProducts();
    if (this.allSelected()) {
      const next = new Set(this.selectedIds());
      fp.forEach(p => next.delete(p.id));
      this.selectedIds.set(next);
    } else {
      const next = new Set(this.selectedIds());
      fp.forEach(p => {
        next.add(p.id);
        if (!this.adjData[p.id]) {
          this.adjData[p.id] = { movementType: 'Adjustment', quantity: 1, note: '' };
        }
      });
      this.selectedIds.set(next);
    }
  }

  clearAll(): void { this.selectedIds.set(new Set()); }

  getAdj(id: string): AdjEntry {
    if (!this.adjData[id]) {
      this.adjData[id] = { movementType: 'Adjustment', quantity: 1, note: '' };
    }
    return this.adjData[id];
  }

  stockTone(p: Product): BadgeTone {
    if (p.currentStock === 0) return 'danger';
    if (p.currentStock <= p.reorderLevel) return 'warning';
    return 'success';
  }

  async submitWithApprovers() {
    const ids = [...this.selectedIds()];
    const items = ids
      .map(id => ({ id, adj: this.adjData[id], p: this.products().find(x => x.id === id) }))
      .filter(({ adj }) => adj && adj.quantity > 0);
    if (items.length === 0) {
      this.toast.error('Select at least one product with a quantity greater than 0.');
      return;
    }
    this.saving.set(true);
    this.showApproverModal.set(false);
    try {
      const approvers = this.selectedApprovers;
      const notifyApprovers = approvers.map(u => `${u.firstName} ${u.lastName} <${u.email}>`);
      const lines: AdjustmentBatchLine[] = items.map(({ id, adj, p }) => ({
        productId: id,
        productName: p?.name ?? id,
        movementType: adj.movementType,
        quantity: adj.quantity,
        note: adj.note || null,
      }));
      await this.inventoryService.submitAdjustmentBatch(lines, notifyApprovers);
      this.toast.success(`Submitted ${items.length} adjustment${items.length === 1 ? '' : 's'} for approval.`);
      this.router.navigate(['/inventory/adj-approvals']);
    } catch {
      this.toast.error('Failed to submit adjustments for approval.');
    } finally {
      this.saving.set(false);
    }
  }
}
