import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SalesService, SupportTicket, SupportTicketDetail, CreateTicketRequest } from './sales.service';
import { UsersService, OrgUser } from '../organisation/users/users.service';
import { AccountService } from '../../core/auth/account.service';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../shared/components/table-toolbar.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InputComponent } from '../../shared/components/input.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import type { BadgeTone } from '../../shared/components/badge.component';

@Component({
  selector: 'app-sales-support-tickets',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, StatCardComponent, TableToolbarComponent, BadgeComponent, ButtonComponent, ModalComponent, PageHeaderComponent, SkeletonComponent, InputComponent, EmptyStateComponent, IconComponent],
  templateUrl: './sales-support-tickets.component.html',
})
export class SalesSupportTicketsComponent implements OnInit {
  private readonly svc = inject(SalesService);
  private readonly usersSvc = inject(UsersService);
  private readonly accountSvc = inject(AccountService);

  tickets = signal<SupportTicket[]>([]);
  detail = signal<SupportTicketDetail | null>(null);
  users = signal<OrgUser[]>([]);
  currentUserName = signal('Agent');
  loading = signal(true);
  search = signal('');
  showCreateModal = signal(false);
  showDetailModal = signal(false);
  saving = signal(false);
  actingId = signal<string | null>(null);
  error = signal<string | null>(null);

  newComment = signal('');
  assignTo = signal('');
  showAssigneePicker = signal(false);
  userSearch = signal('');
  showResolveConfirm = signal(false);
  resolveComment = signal('');
  resolveTargetId = signal<string | null>(null);

  filteredUsers = computed(() => {
    const q = this.userSearch().toLowerCase();
    return this.users().filter(u =>
      !q || `${u.firstName} ${u.lastName}`.toLowerCase().includes(q) ||
      u.email.toLowerCase().includes(q) || u.roleName.toLowerCase().includes(q)
    );
  });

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
  slaBreachedCount = computed(() => this.tickets().filter(t => t.slaBreached && t.status !== 'Resolved' && t.status !== 'Closed').length);

  async ngOnInit() {
    const [tickets, users, profile] = await Promise.all([
      this.svc.getTickets(),
      this.usersSvc.getUsers(),
      this.accountSvc.getProfile(),
    ]);
    this.tickets.set(tickets);
    this.users.set(users.filter(u => u.isActive));
    this.currentUserName.set(`${profile.firstName} ${profile.lastName}`);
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
      this.showAssigneePicker.set(false);
      this.userSearch.set('');
      this.showDetailModal.set(true);
    } finally { this.actingId.set(null); }
  }

  async addComment() {
    const t = this.detail();
    if (!t || !this.newComment().trim()) return;
    await this.svc.addComment(t.id, this.currentUserName(), this.newComment());
    const updated = await this.svc.getTicket(t.id);
    this.detail.set(updated);
    this.newComment.set('');
  }

  async selectAssignee(user: OrgUser) {
    const t = this.detail();
    if (!t) return;
    const name = `${user.firstName} ${user.lastName}`;
    this.assignTo.set(name);
    this.showAssigneePicker.set(false);
    this.userSearch.set('');
    await this.svc.assignTicket(t.id, name);
    await this.load();
    this.detail.set(await this.svc.getTicket(t.id));
  }

  async assignTicket() {
    const t = this.detail();
    if (!t || !this.assignTo().trim()) return;
    await this.svc.assignTicket(t.id, this.assignTo());
    await this.load();
    this.detail.set(await this.svc.getTicket(t.id));
  }

  initials(u: OrgUser): string { return `${u.firstName[0]}${u.lastName[0]}`.toUpperCase(); }

  avatarColor(u: OrgUser): string {
    const colors = ['#6366f1','#8b5cf6','#ec4899','#f59e0b','#10b981','#3b82f6','#ef4444','#14b8a6'];
    const i = (u.firstName.charCodeAt(0) + u.lastName.charCodeAt(0)) % colors.length;
    return colors[i];
  }

  findUser(name: string): OrgUser | undefined {
    return this.users().find(u => `${u.firstName} ${u.lastName}` === name);
  }

  promptResolve(id: string) {
    this.resolveTargetId.set(id);
    this.resolveComment.set('');
    this.showResolveConfirm.set(true);
  }

  async confirmResolve() {
    const id = this.resolveTargetId();
    if (!id) return;
    if (this.resolveComment().trim()) {
      await this.svc.addComment(id, this.currentUserName(), this.resolveComment().trim());
    }
    await this.svc.resolveTicket(id);
    this.showResolveConfirm.set(false);
    this.resolveTargetId.set(null);
    this.resolveComment.set('');
    await this.load();
    if (this.detail()?.id === id) this.detail.set(await this.svc.getTicket(id));
  }

  async resolve(id: string) { await this.svc.resolveTicket(id); await this.load(); if (this.detail()?.id === id) this.detail.set(await this.svc.getTicket(id)); }
  async close(id: string) { await this.svc.closeTicket(id); await this.load(); if (this.detail()?.id === id) this.detail.set(await this.svc.getTicket(id)); }
  async reopen(id: string) { await this.svc.reopenTicket(id); await this.load(); if (this.detail()?.id === id) this.detail.set(await this.svc.getTicket(id)); }
  async escalate(id: string) { await this.svc.escalateTicket(id); await this.load(); if (this.detail()?.id === id) this.detail.set(await this.svc.getTicket(id)); }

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

  escalationLabel(level: number): string {
    return level === 0 ? 'None' : level === 1 ? 'Escalated' : 'Critical';
  }

  escalationTone(level: number): BadgeTone {
    return level === 2 ? 'danger' : level === 1 ? 'warning' : 'neutral';
  }

  slaTimeLabel(due: string | null): string {
    if (!due) return '—';
    const diff = Math.round((new Date(due).getTime() - Date.now()) / 60000);
    if (diff < 0) return `${Math.abs(diff)}m overdue`;
    if (diff < 60) return `${diff}m left`;
    const h = Math.floor(diff / 60);
    if (h < 24) return `${h}h left`;
    return `${Math.floor(h / 24)}d left`;
  }

  slaTimeTone(due: string | null, breached: boolean): BadgeTone {
    if (breached) return 'danger';
    if (!due) return 'neutral';
    const diff = new Date(due).getTime() - Date.now();
    if (diff < 0) return 'danger';
    if (diff < 2 * 3600000) return 'warning';
    return 'success';
  }
}
