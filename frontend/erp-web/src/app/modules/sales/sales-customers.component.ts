import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DecimalPipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { ToastService } from '../../core/toast/toast.service';
import { SalesService, Customer } from './sales.service';

@Component({
  selector: 'app-sales-customers',
  standalone: true,
  imports: [FormsModule, DecimalPipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, BadgeComponent, CardComponent, EmptyStateComponent,
    IconComponent, SkeletonComponent, ModalComponent],
  templateUrl: './sales-customers.component.html',
})
export class SalesCustomersComponent implements OnInit {
  private readonly service = inject(SalesService);
  private readonly toast = inject(ToastService);

  customers = signal<Customer[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  editingId = signal<string | null>(null);
  confirmDelete = signal<Customer | null>(null);

  form = { name: '', email: '', phone: '', contactPerson: '', address: '', creditLimit: '' };

  filteredCustomers = computed(() => {
    const q = this.search().toLowerCase();
    return this.customers().filter(c =>
      !q || c.name.toLowerCase().includes(q) ||
      (c.email ?? '').toLowerCase().includes(q) ||
      (c.contactPerson ?? '').toLowerCase().includes(q)
    );
  });

  totalCount = computed(() => this.customers().length);
  activeCount = computed(() => this.customers().filter(c => c.isActive).length);

  async ngOnInit() { await this.load(); }

  private async load() {
    this.loading.set(true);
    try { this.customers.set(await this.service.getCustomers()); } finally { this.loading.set(false); }
  }

  openAdd() {
    this.editingId.set(null);
    this.form = { name: '', email: '', phone: '', contactPerson: '', address: '', creditLimit: '' };
    this.modalError.set('');
    this.showModal.set(true);
  }

  openEdit(c: Customer) {
    this.editingId.set(c.id);
    this.form = { name: c.name, email: c.email ?? '', phone: c.phone ?? '', contactPerson: c.contactPerson ?? '', address: c.address ?? '', creditLimit: c.creditLimit != null ? String(c.creditLimit) : '' };
    this.modalError.set('');
    this.showModal.set(true);
  }

  closeModal() { this.showModal.set(false); this.editingId.set(null); }

  async submit() {
    if (!this.form.name.trim()) { this.modalError.set('Customer name is required.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    const req = {
      name: this.form.name.trim(),
      email: this.form.email.trim() || null,
      phone: this.form.phone.trim() || null,
      contactPerson: this.form.contactPerson.trim() || null,
      address: this.form.address.trim() || null,
      creditLimit: this.form.creditLimit.trim() ? parseFloat(this.form.creditLimit) : null,
    };
    try {
      const id = this.editingId();
      if (id) {
        await this.service.updateCustomer(id, req);
        this.toast.success('Customer updated.');
      } else {
        await this.service.createCustomer(req);
        this.toast.success('Customer added.');
      }
      await this.load();
      this.closeModal();
    } catch { this.modalError.set('Could not save customer.'); } finally { this.saving.set(false); }
  }

  async confirmAndDelete() {
    const c = this.confirmDelete();
    if (!c) return;
    this.confirmDelete.set(null);
    this.actingId.set(c.id);
    try {
      await this.service.deleteCustomer(c.id);
      await this.load();
      this.toast.info(`${c.name} deleted.`);
    } catch { this.toast.error('Could not delete this customer.'); } finally { this.actingId.set(null); }
  }

  statusTone(active: boolean): BadgeTone { return active ? 'success' : 'neutral'; }

  downloadingStatementId = signal<string | null>(null);

  async downloadStatement(c: Customer) {
    this.downloadingStatementId.set(c.id);
    try {
      const blob = await this.service.downloadCustomerStatementPdf(c.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = `${c.name}-statement.pdf`; a.click();
      URL.revokeObjectURL(url);
    } finally { this.downloadingStatementId.set(null); }
  }

  // Bulk selection
  selectedIds = signal<Set<string>>(new Set());
  confirmBulkDelete = signal(false);
  bulkDeleting = signal(false);

  allSelected = computed(() => {
    const filtered = this.filteredCustomers();
    return filtered.length > 0 && filtered.every(c => this.selectedIds().has(c.id));
  });

  toggleSelect(id: string): void {
    const next = new Set(this.selectedIds());
    if (next.has(id)) next.delete(id); else next.add(id);
    this.selectedIds.set(next);
  }

  toggleAll(): void {
    const filtered = this.filteredCustomers();
    const current = this.selectedIds();
    const next = new Set(current);
    if (filtered.every(c => current.has(c.id))) {
      filtered.forEach(c => next.delete(c.id));
    } else {
      filtered.forEach(c => next.add(c.id));
    }
    this.selectedIds.set(next);
  }

  clearSelection(): void { this.selectedIds.set(new Set()); }

  exportCsv(): void {
    const rows = this.filteredCustomers();
    const header = ['Name', 'Email', 'Phone', 'Contact Person', 'Address', 'Status'];
    const lines = rows.map(c => [
      c.name, c.email ?? '', c.phone ?? '', c.contactPerson ?? '', c.address ?? '',
      c.isActive ? 'Active' : 'Inactive',
    ].map(v => `"${String(v).replace(/"/g, '""')}"`).join(','));
    const csv = [header.join(','), ...lines].join('\n');
    const blob = new Blob([csv], { type: 'text/csv' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url; a.download = 'customers.csv'; a.click();
    URL.revokeObjectURL(url);
  }

  async bulkDelete(): Promise<void> {
    const ids = [...this.selectedIds()];
    this.confirmBulkDelete.set(false);
    this.bulkDeleting.set(true);
    let failed = 0;
    for (const id of ids) {
      try { await this.service.deleteCustomer(id); } catch { failed++; }
    }
    this.selectedIds.set(new Set());
    await this.load();
    this.bulkDeleting.set(false);
    if (failed > 0) {
      this.toast.error(`${ids.length - failed} deleted; ${failed} could not be removed.`);
    } else {
      this.toast.info(`${ids.length} customer${ids.length === 1 ? '' : 's'} deleted.`);
    }
  }
}
