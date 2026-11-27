import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ToastService } from '../../core/toast/toast.service';
import { QualityService, Ncr, CreateNcrRequest, UpdateNcrRequest } from './quality.service';
import { InventoryService, Product } from '../inventory/inventory.service';
import { UsersService, OrgUser } from '../organisation/users/users.service';

@Component({
  selector: 'app-quality-ncrs',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './quality-ncrs.component.html',
})
export class QualityNcrsComponent implements OnInit {
  private readonly service = inject(QualityService);
  private readonly toast = inject(ToastService);
  private readonly inventorySvc = inject(InventoryService);
  private readonly usersSvc = inject(UsersService);

  ncrs = signal<Ncr[]>([]);
  loading = signal(true);
  search = signal('');
  statusFilter = signal('');
  sourceFilter = signal('');

  products = signal<Product[]>([]);
  users = signal<OrgUser[]>([]);

  productSearch = signal('');
  showProductDrop = signal(false);
  userSearch = signal('');
  showUserDrop = signal(false);

  filteredProducts = computed(() => {
    const q = this.productSearch().toLowerCase().trim();
    if (!q) return this.products().slice(0, 10);
    return this.products().filter(p => p.name.toLowerCase().includes(q) || p.sku.toLowerCase().includes(q)).slice(0, 10);
  });

  filteredUsers = computed(() => {
    const q = this.userSearch().toLowerCase().trim();
    const all = this.users();
    if (!q) return all.slice(0, 10);
    return all.filter(u => `${u.firstName} ${u.lastName}`.toLowerCase().includes(q) || u.email.toLowerCase().includes(q)).slice(0, 10);
  });

  toDateInput(val: string | null): string {
    if (!val) return '';
    return val.length >= 10 ? val.slice(0, 10) : val;
  }

  showForm = signal(false);
  showCloseModal = signal(false);
  showDeleteModal = signal(false);
  saving = signal(false);
  editingId = signal<string | null>(null);
  closingId = signal<string | null>(null);
  closingNotes = signal('');
  deletingNcr = signal<Ncr | null>(null);

  form = signal<CreateNcrRequest & { status: string }>({
    source: 'Internal', title: '', description: null, inspectionId: null,
    productName: null, disposition: 'Rework', assignedTo: null, dueDate: null, status: 'Open',
  });

  sourceOptions: SelectOption[] = [
    { value: 'Customer', label: 'Customer' },
    { value: 'Internal', label: 'Internal' },
    { value: 'Supplier', label: 'Supplier' },
  ];
  dispositionOptions: SelectOption[] = [
    { value: 'Rework', label: 'Rework' },
    { value: 'Scrap', label: 'Scrap' },
    { value: 'UseAsIs', label: 'Use As-Is' },
    { value: 'Return', label: 'Return' },
  ];
  statusFilterOptions: SelectOption[] = [
    { value: '', label: 'All Statuses' },
    { value: 'Open', label: 'Open' },
    { value: 'UnderReview', label: 'Under Review' },
    { value: 'Closed', label: 'Closed' },
  ];

  filtered = computed(() => {
    let rows = this.ncrs();
    const q = this.search().toLowerCase();
    if (q) rows = rows.filter(r => r.title.toLowerCase().includes(q) || r.ncrNumber.toLowerCase().includes(q));
    if (this.statusFilter()) rows = rows.filter(r => r.status === this.statusFilter());
    if (this.sourceFilter()) rows = rows.filter(r => r.source === this.sourceFilter());
    return rows;
  });

  openCount = computed(() => this.ncrs().filter(n => n.status === 'Open').length);
  reviewCount = computed(() => this.ncrs().filter(n => n.status === 'UnderReview').length);
  closedCount = computed(() => this.ncrs().filter(n => n.status === 'Closed').length);

  async ngOnInit() {
    const [, prods, users] = await Promise.all([
      this.load(),
      this.inventorySvc.getAll(),
      this.usersSvc.getUsers(),
    ]);
    this.products.set(prods);
    this.users.set(users.filter(u => u.isActive));
  }

  async load() {
    this.loading.set(true);
    try { this.ncrs.set(await this.service.getNcrs()); } finally { this.loading.set(false); }
  }

  openCreate() {
    this.editingId.set(null);
    this.form.set({ source: 'Internal', title: '', description: null, inspectionId: null, productName: null, disposition: 'Rework', assignedTo: null, dueDate: null, status: 'Open' });
    this.productSearch.set('');
    this.userSearch.set('');
    this.showForm.set(true);
  }

  openEdit(n: Ncr) {
    this.editingId.set(n.id);
    this.form.set({ source: n.source, title: n.title, description: n.description, inspectionId: n.inspectionId, productName: n.productName, disposition: n.disposition, assignedTo: n.assignedTo, dueDate: n.dueDate ? this.toDateInput(n.dueDate) : null, status: n.status });
    this.productSearch.set(n.productName ?? '');
    const user = this.users().find(u => u.email === n.assignedTo);
    this.userSearch.set(user ? `${user.firstName} ${user.lastName}` : (n.assignedTo ?? ''));
    this.showForm.set(true);
  }

  selectUser(u: OrgUser) {
    this.form.update(f => ({ ...f, assignedTo: u.email }));
    this.userSearch.set(`${u.firstName} ${u.lastName}`);
    this.showUserDrop.set(false);
  }

  clearUser() {
    this.form.update(f => ({ ...f, assignedTo: null }));
    this.userSearch.set('');
  }

  onUserSearchChange(val: string) {
    this.userSearch.set(val);
    this.showUserDrop.set(true);
  }

  closeUserDropDelayed() {
    setTimeout(() => this.showUserDrop.set(false), 150);
  }

  selectProduct(p: Product) {
    this.form.update(f => ({ ...f, productName: p.name }));
    this.productSearch.set(p.name);
    this.showProductDrop.set(false);
  }

  clearProduct() {
    this.form.update(f => ({ ...f, productName: null }));
    this.productSearch.set('');
  }

  onProductSearchChange(val: string) {
    this.productSearch.set(val);
    this.form.update(f => ({ ...f, productName: val || null }));
    this.showProductDrop.set(true);
  }

  closeProductDropDelayed() {
    setTimeout(() => this.showProductDrop.set(false), 150);
  }

  async save() {
    const f = this.form();
    if (!f.title.trim()) { this.toast.error('Title is required'); return; }
    this.saving.set(true);
    try {
      const id = this.editingId();
      if (id) {
        await this.service.updateNcr(id, f as UpdateNcrRequest);
        this.toast.success('NCR updated');
      } else {
        await this.service.createNcr(f as CreateNcrRequest);
        this.toast.success('NCR created');
      }
      this.showForm.set(false);
      await this.load();
    } catch { this.toast.error('Failed to save NCR'); }
    finally { this.saving.set(false); }
  }

  openClose(n: Ncr) {
    this.closingId.set(n.id);
    this.closingNotes.set('');
    this.showCloseModal.set(true);
  }

  async confirmClose() {
    const id = this.closingId();
    if (!id) return;
    this.saving.set(true);
    try {
      await this.service.closeNcr(id, this.closingNotes() || null);
      this.toast.success('NCR closed');
      this.showCloseModal.set(false);
      await this.load();
    } catch { this.toast.error('Failed to close NCR'); }
    finally { this.saving.set(false); }
  }

  openDelete(n: Ncr) {
    this.deletingNcr.set(n);
    this.showDeleteModal.set(true);
  }

  async confirmDelete() {
    const n = this.deletingNcr();
    if (!n) return;
    this.saving.set(true);
    try {
      await this.service.deleteNcr(n.id);
      this.toast.success('NCR deleted');
      this.showDeleteModal.set(false);
      this.deletingNcr.set(null);
      await this.load();
    } catch { this.toast.error('Failed to delete NCR'); }
    finally { this.saving.set(false); }
  }

  statusTone(status: string): BadgeTone {
    return status === 'Closed' ? 'success' : status === 'UnderReview' ? 'warning' : 'danger';
  }
}
