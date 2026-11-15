import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { AiInsightBarComponent } from '../../../shared/components/ai-insight-bar.component';
import { ToastService } from '../../../core/toast/toast.service';
import { AddContactModalComponent } from './add-contact-modal.component';
import { EditContactModalComponent } from './edit-contact-modal.component';
import { Contact, ContactService } from './contact.service';
import { exportToCsv } from '../../../shared/utils/csv-export';

type StatusFilter = 'All' | 'Active' | 'Inactive';
const PAGE_SIZE = 20;

@Component({
  selector: 'app-contacts',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink,
    AiInsightBarComponent, AddContactModalComponent, EditContactModalComponent,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, ModalComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent, StatCardComponent, TableToolbarComponent,
  ],
  templateUrl: './contacts.component.html',
})
export class ContactsComponent implements OnInit {
  private readonly contactService = inject(ContactService);
  private readonly toast = inject(ToastService);

  contacts = signal<Contact[]>([]);
  loading = signal(true);
  togglingId = signal<string | null>(null);
  addingContact = signal(false);
  editingContact = signal<Contact | null>(null);
  viewMode = signal<'grid' | 'list'>('grid');

  selectedIds = signal<Set<string>>(new Set());
  bulkActing = signal(false);

  readonly allPageSelected = computed(() => {
    const ids = this.selectedIds();
    const page = this.pagedContacts();
    return page.length > 0 && page.every((c) => ids.has(c.id));
  });

  search = signal('');
  statusFilter = signal<StatusFilter>('Active');
  sort = signal<SortState | null>({ key: 'name', direction: 'asc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  readonly statusOptions: { value: StatusFilter; label: string }[] = [
    { value: 'All', label: 'All' },
    { value: 'Active', label: 'Active' },
    { value: 'Inactive', label: 'Inactive' },
  ];

  readonly activeCount = computed(() => this.contacts().filter((c) => c.isActive).length);
  readonly inactiveCount = computed(() => this.contacts().filter((c) => !c.isActive).length);

  readonly thisMonthCount = computed(() => {
    const start = new Date();
    start.setDate(1);
    start.setHours(0, 0, 0, 0);
    return this.contacts().filter((c) => new Date(c.createdAt) >= start).length;
  });

  readonly activeRate = computed(() => {
    const total = this.contacts().length || 1;
    return Math.round((this.activeCount() / total) * 100);
  });

  readonly insightTitle = computed(() =>
    `Contacts Overview · ${this.contacts().length} contact${this.contacts().length !== 1 ? 's' : ''}`
  );

  readonly insightBody = computed(() => {
    const month = this.thisMonthCount();
    return `${this.activeCount()} active · ${this.inactiveCount()} inactive · ${this.activeRate()}% active rate · ${month} added this month`;
  });

  readonly insightChips = computed(() => [
    `${this.activeCount()} active`,
    `${this.activeRate()}% active rate`,
    `${this.thisMonthCount()} this month`,
    `${this.inactiveCount()} inactive`,
  ]);

  readonly topCompanies = computed(() => {
    const map = new Map<string, number>();
    for (const c of this.contacts()) map.set(c.companyName, (map.get(c.companyName) ?? 0) + 1);
    const total = this.contacts().length || 1;
    return [...map.entries()]
      .sort((a, b) => b[1] - a[1])
      .slice(0, 5)
      .map(([company, count]) => ({ company, count, pct: Math.round((count / total) * 100) }));
  });

  filteredContacts = computed(() => {
    const term = this.search().trim().toLowerCase();
    const status = this.statusFilter();
    return this.contacts().filter((c) => {
      if (status === 'Active' && !c.isActive) return false;
      if (status === 'Inactive' && c.isActive) return false;
      if (!term) return true;
      const haystack = `${c.firstName} ${c.lastName} ${c.companyName} ${c.email} ${c.phone ?? ''}`.toLowerCase();
      return haystack.includes(term);
    });
  });

  sortedContacts = computed(() => {
    const state = this.sort();
    const list = [...this.filteredContacts()];
    if (!state) return list;

    const direction = state.direction === 'asc' ? 1 : -1;
    return list.sort((a, b) => {
      const left = this.sortValue(a, state.key);
      const right = this.sortValue(b, state.key);
      if (left < right) return -1 * direction;
      if (left > right) return 1 * direction;
      return 0;
    });
  });

  pagedContacts = computed(() => {
    const start = (this.page() - 1) * this.pageSize;
    return this.sortedContacts().slice(start, start + this.pageSize);
  });

  constructor() {
    effect(() => {
      this.filteredContacts();
      this.page.set(1);
    });
  }

  private sortValue(contact: Contact, key: string): string | number {
    switch (key) {
      case 'name':
        return `${contact.firstName} ${contact.lastName}`.toLowerCase();
      case 'company':
        return contact.companyName.toLowerCase();
      case 'email':
        return contact.email.toLowerCase();
      case 'added':
        return contact.createdAt;
      default:
        return '';
    }
  }

  onSort(state: SortState): void {
    this.sort.set(state);
  }

  setStatusFilter(status: StatusFilter): void {
    this.statusFilter.set(status);
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      this.contacts.set(await this.contactService.getAll());
    } finally {
      this.loading.set(false);
    }
  }

  async toggleActive(contact: Contact): Promise<void> {
    this.togglingId.set(contact.id);
    try {
      if (contact.isActive) {
        await this.contactService.deactivate(contact.id);
        this.toast.info(`${contact.firstName} ${contact.lastName} deactivated.`);
      } else {
        await this.contactService.activate(contact.id);
        this.toast.success(`${contact.firstName} ${contact.lastName} reactivated.`);
      }
      this.contacts.update((list) => list.map((c) => (c.id === contact.id ? { ...c, isActive: !c.isActive } : c)));
    } catch {
      this.toast.error('Could not update this contact.');
    } finally {
      this.togglingId.set(null);
    }
  }

  toggleSelect(id: string): void {
    this.selectedIds.update((set) => {
      const next = new Set(set);
      next.has(id) ? next.delete(id) : next.add(id);
      return next;
    });
  }

  toggleSelectPage(): void {
    const page = this.pagedContacts();
    if (this.allPageSelected()) {
      this.selectedIds.update((set) => {
        const next = new Set(set);
        page.forEach((c) => next.delete(c.id));
        return next;
      });
    } else {
      this.selectedIds.update((set) => {
        const next = new Set(set);
        page.forEach((c) => next.add(c.id));
        return next;
      });
    }
  }

  clearSelection(): void {
    this.selectedIds.set(new Set());
  }

  async bulkDeactivate(): Promise<void> {
    const ids = [...this.selectedIds()];
    if (!ids.length) return;
    this.bulkActing.set(true);
    try {
      const count = await this.contactService.bulkDeactivate(ids);
      this.toast.success(`${count} contact${count !== 1 ? 's' : ''} deactivated.`);
      this.contacts.update((list) => list.map((c) => ids.includes(c.id) ? { ...c, isActive: false } : c));
      this.clearSelection();
    } catch {
      this.toast.error('Could not deactivate contacts. Please try again.');
    } finally {
      this.bulkActing.set(false);
    }
  }

  exportSelected(): void {
    const ids = this.selectedIds();
    const toExport = ids.size > 0
      ? this.sortedContacts().filter((c) => ids.has(c.id))
      : this.sortedContacts();

    exportToCsv(`contacts-${new Date().toISOString().slice(0, 10)}.csv`, toExport.map((c) => ({
      'First Name': c.firstName,
      'Last Name': c.lastName,
      Email: c.email,
      Phone: c.phone ?? '',
      Company: c.companyName,
      Status: c.isActive ? 'Active' : 'Inactive',
      'Created At': c.createdAt.slice(0, 10),
    })));
  }
}
