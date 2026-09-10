import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Contact, ContactService } from './contact.service';

@Component({
  selector: 'app-contacts',
  standalone: true,
  imports: [DatePipe, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './contacts.component.html',
})
export class ContactsComponent implements OnInit {
  private readonly contactService = inject(ContactService);

  contacts = signal<Contact[]>([]);
  loading = signal(true);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.contacts.set(await this.contactService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
