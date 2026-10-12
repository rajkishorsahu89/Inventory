import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { IconComponent } from '../../shared/components/icon.component';
import { PurchasingService, Supplier } from './purchasing.service';

@Component({
  selector: 'app-purchasing-suppliers',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent],
  templateUrl: './purchasing-suppliers.component.html',
})
export class PurchasingSuppliersComponent implements OnInit {
  private readonly service = inject(PurchasingService);

  suppliers = signal<Supplier[]>([]);
  loading = signal(true);
  search = signal('');
  actingId = signal<string | null>(null);

  showModal = signal(false);
  editingId = signal<string | null>(null);
  saving = signal(false);
  error = signal('');

  form = { name: '', email: '', phone: '', contactPerson: '', address: '' };

  filteredSuppliers = computed(() => {
    const q = this.search().toLowerCase();
    return this.suppliers().filter(s =>
      !q || s.name.toLowerCase().includes(q) || (s.email ?? '').toLowerCase().includes(q)
    );
  });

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

  async deleteSupplier(s: Supplier) {
    this.actingId.set(s.id);
    try { await this.service.deleteSupplier(s.id); await this.load(); }
    catch { } finally { this.actingId.set(null); }
  }
}
