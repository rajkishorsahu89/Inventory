import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SalesService, SupportTicket, SupportTicketDetail, CreateTicketRequest } from './sales.service';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InputComponent } from '../../shared/components/input.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import type { BadgeTone } from '../../shared/components/badge.component';

@Component({
  selector: 'app-sales-support-tickets',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, StatCardComponent, TableToolbarComponent, BadgeComponent, ButtonComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, InputComponent, EmptyStateComponent],
  templateUrl: './sales-support-tickets.component.html',
})
export class SalesSupportTicketsComponent implements OnInit {
  private readonly svc = inject(SalesService);

  tickets = signal<SupportTicket[]>([]);
  detail = signal<SupportTicketDetail | null>(null);
  loading = signal(true);
  search = signal('');
  showCreateModal = signal(false);
  showDetailModal = signal(false);
  saving = signal(false);
  actingId = signal<string | null>(null);
  error = signal<string | null>(null);

  newComment = signal('');
  assignTo = signal('');

  form = { customerName: '', subject: '', description: '', priority: 'Medium' };

  priorities = ['Low', 'Medium', 'High', 'Critical'];

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.tickets().filter(t =>
      t.ticketNumber.toLowerCase().includes(q) ||
      t.customerName.toLowerCase().includes(q) ||
      t.subject.toLowerCase().includes(q));
  });

  openCount = computed(() => this.tickets().filter(t => t.status === 'Open').length);
  inProgressCount = computed(() => this.tickets().filter(t => t.status === 'InProgress').length);
  resolvedCount = computed(() => this.tickets().filter(t => t.status === 'Resolved' || t.status === 'Closed').length);

  async ngOnInit() {
    await this.load();
    this.loading.set(false);
  }

  private async load() {
    this.tickets.set(await this.svc.getTickets());
  }

  openCreate() {
    this.form = { customerName: '', subject: '', description: '', priority: 'Medium' };
    this.error.set(null);
    this.showCreateModal.set(true);
  }

  async save() {
    if (!this.form.customerName || !this.form.subject || !this.form.description) {
      this.error.set('All fields are required.');
      return;
    }
    this.saving.set(true);
    try {
      const r: CreateTicketRequest = { customerName: this.form.customerName, subject: this.form.subject, description: this.form.description, priority: this.form.priority };
      await this.svc.createTicket(r);
      await this.load();
      this.showCreateModal.set(false);
    } catch { this.error.set('Failed to create ticket.'); }
    finally { this.saving.set(false); }
  }

  async openDetail(id: string) {
    this.actingId.set(id);
    try {
      this.detail.set(await this.svc.getTicket(id));
      this.newComment.set('');
      this.assignTo.set(this.detail()?.assignedTo ?? '');
      this.showDetailModal.set(true);
    } finally { this.actingId.set(null); }
  }

  async addComment() {
    const t = this.detail();
    if (!t || !this.newComment().trim()) return;
    await this.svc.addComment(t.id, 'Agent', this.newComment());
    const updated = await this.svc.getTicket(t.id);
    this.detail.set(updated);
    this.newComment.set('');
  }

  async assignTicket() {
    const t = this.detail();
    if (!t || !this.assignTo().trim()) return;
    await this.svc.assignTicket(t.id, this.assignTo());
    await this.load();
    this.detail.set(await this.svc.getTicket(t.id));
  }

  async resolve(id: string) { await this.svc.resolveTicket(id); await this.load(); if (this.detail()?.id === id) this.detail.set(await this.svc.getTicket(id)); }
  async close(id: string) { await this.svc.closeTicket(id); await this.load(); if (this.detail()?.id === id) this.detail.set(await this.svc.getTicket(id)); }
  async reopen(id: string) { await this.svc.reopenTicket(id); await this.load(); if (this.detail()?.id === id) this.detail.set(await this.svc.getTicket(id)); }

  statusTone(status: string): BadgeTone {
    if (status === 'Resolved' || status === 'Closed') return 'success';
    if (status === 'InProgress') return 'primary';
    return 'neutral';
  }

  priorityTone(priority: string): BadgeTone {
    if (priority === 'Critical') return 'danger';
    if (priority === 'High') return 'warning';
    return 'neutral';
  }

  statusLabel(status: string): string {
    if (status === 'InProgress') return 'In Progress';
    return status;
  }
}
