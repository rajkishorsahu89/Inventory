import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';
import { PurchasingService, Supplier } from './purchasing.service';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';

@Component({
  selector: 'app-purchasing-suppliers',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './purchasing-suppliers.component.html',
})
export class PurchasingSuppliersComponent implements OnInit {
  private readonly service = inject(PurchasingService);
  private readonly toast = inject(ToastService);

  suppliers = signal<Supplier[]>([]);
  loading = signal(true);
  search = signal('');
  actingId = signal<string | null>(null);

  showModal = signal(false);
  editingId = signal<string | null>(null);
  saving = signal(false);
  error = signal('');

  confirmDelete = signal<Supplier | null>(null);

  form = { name: '', email: '', phone: '', contactPerson: '', address: '' };

  filteredSuppliers = computed(() => {
    const q = this.search().toLowerCase();
    return this.suppliers().filter(s =>
      !q || s.name.toLowerCase().includes(q) || (s.email ?? '').toLowerCase().includes(q)
    );
  });

  withEmail = computed(() => this.suppliers().filter(s => !!s.email).length);
  withPhone = computed(() => this.suppliers().filter(s => !!s.phone).length);
  withContact = computed(() => this.suppliers().filter(s => !!s.contactPerson).length);

  async ngOnInit() {
    await this.load();
  }

  private async load() {
    this.loading.set(true);
    try { this.suppliers.set(await this.service.getSuppliers()); } finally { this.loading.set(false); }
  }

  openAdd() {
    this.editingId.set(null);
    this.form = { name: '', email: '', phone: '', contactPerson: '', address: '' };
    this.error.set('');
    this.showModal.set(true);
  }

  openEdit(s: Supplier) {
    this.editingId.set(s.id);
    this.form = { name: s.name, email: s.email ?? '', phone: s.phone ?? '', contactPerson: s.contactPerson ?? '', address: s.address ?? '' };
    this.error.set('');
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); }

  async submit() {
    if (!this.form.name.trim()) { this.error.set('Name is required.'); return; }
    this.saving.set(true);
    try {
      const payload = { name: this.form.name, email: this.form.email || null, phone: this.form.phone || null, contactPerson: this.form.contactPerson || null, address: this.form.address || null };
      if (this.editingId()) {
        await this.service.updateSupplier(this.editingId()!, payload);
      } else {
        await this.service.createSupplier(payload);
      }
      await this.load();
      this.closeModal();
    } catch { this.error.set('Failed to save supplier.'); } finally { this.saving.set(false); }
  }

  async confirmAndDelete() {
    const s = this.confirmDelete();
    if (!s) return;
    this.confirmDelete.set(null);
    this.actingId.set(s.id);
    try { await this.service.deleteSupplier(s.id); await this.load(); }
    catch { this.toast.error('Failed to delete supplier.'); } finally { this.actingId.set(null); }
  }

  // Bulk selection
  selectedIds = signal<Set<string>>(new Set());
  confirmBulkDelete = signal(false);
  bulkDeleting = signal(false);

  allSelected = computed(() => {
    const filtered = this.filteredSuppliers();
    return filtered.length > 0 && filtered.every(s => this.selectedIds().has(s.id));
  });

  toggleSelect(id: string): void {
    const next = new Set(this.selectedIds());
    if (next.has(id)) next.delete(id); else next.add(id);
    this.selectedIds.set(next);
  }

  toggleAll(): void {
    const filtered = this.filteredSuppliers();
    const current = this.selectedIds();
    const next = new Set(current);
    if (filtered.every(s => current.has(s.id))) {
      filtered.forEach(s => next.delete(s.id));
    } else {
      filtered.forEach(s => next.add(s.id));
    }
    this.selectedIds.set(next);
  }

  clearSelection(): void { this.selectedIds.set(new Set()); }

  exportCsv(): void {
    const rows = this.filteredSuppliers();
    const header = ['Name', 'Email', 'Phone', 'Contact Person', 'Address'];
    const lines = rows.map(s => [
      s.name, s.email ?? '', s.phone ?? '', s.contactPerson ?? '', s.address ?? '',
    ].map(v => `"${String(v).replace(/"/g, '""')}"`).join(','));
    const csv = [header.join(','), ...lines].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = 'suppliers.csv'; a.click();
    URL.revokeObjectURL(url);
  }

  async bulkDelete(): Promise<void> {
    const ids = [...this.selectedIds()];
    this.confirmBulkDelete.set(false);
    this.bulkDeleting.set(true);
    let failed = 0;
    for (const id of ids) {
      try { await this.service.deleteSupplier(id); } catch { failed++; }
    }
    this.selectedIds.set(new Set());
    await this.load();
    this.bulkDeleting.set(false);
    if (failed > 0) {
      this.toast.error(`${ids.length - failed} deleted; ${failed} could not be removed.`);
    } else {
      this.toast.info(`${ids.length} supplier${ids.length === 1 ? '' : 's'} deleted.`);
    }
  }
}
