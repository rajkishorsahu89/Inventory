import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PaginationComponent } from '../../../shared/components/pagination.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { SortableThComponent, SortState } from '../../../shared/components/sortable-th.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { Contact, ContactService } from './contact.service';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-contacts',
  standalone: true,
  imports: [
    DatePipe, FormsModule, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    PageHeaderComponent, PaginationComponent, SkeletonComponent, SortableThComponent, TableToolbarComponent,
  ],
  templateUrl: './contacts.component.html',
})
export class ContactsComponent implements OnInit {
  private readonly contactService = inject(ContactService);

  contacts = signal<Contact[]>([]);
  loading = signal(true);

  search = signal('');
  sort = signal<SortState | null>({ key: 'name', direction: 'asc' });
  page = signal(1);
  readonly pageSize = PAGE_SIZE;

  filteredContacts = computed(() => {
    const term = this.search().trim().toLowerCase();
    if (!term) return this.contacts();
    return this.contacts().filter((c) => {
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

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.contacts.set(await this.contactService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
