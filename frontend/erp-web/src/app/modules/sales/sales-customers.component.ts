import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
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
  imports: [FormsModule, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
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

  form = { name: '', email: '', phone: '', contactPerson: '', address: '' };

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
    this.form = { name: '', email: '', phone: '', contactPerson: '', address: '' };
    this.modalError.set('');
    this.showModal.set(true);
  }

  openEdit(c: Customer) {
    this.editingId.set(c.id);
    this.form = { name: c.name, email: c.email ?? '', phone: c.phone ?? '', contactPerson: c.contactPerson ?? '', address: c.address ?? '' };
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

  async deleteCustomer(c: Customer) {
    if (!confirm(`Delete "${c.name}"? This cannot be undone.`)) return;
    this.actingId.set(c.id);
    try {
      await this.service.deleteCustomer(c.id);
      await this.load();
      this.toast.info(`${c.name} deleted.`);
    } catch { this.toast.error('Could not delete this customer.'); } finally { this.actingId.set(null); }
  }

  statusTone(active: boolean): BadgeTone { return active ? 'success' : 'neutral'; }
}
