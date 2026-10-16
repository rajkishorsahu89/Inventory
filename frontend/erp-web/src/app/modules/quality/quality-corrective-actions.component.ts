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
import { QualityService, CorrectiveAction, QualityInspection } from './quality.service';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';

@Component({
  selector: 'app-quality-corrective-actions',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent, EmptyStateComponent],
  templateUrl: './quality-corrective-actions.component.html',
})
export class QualityCorrectiveActionsComponent implements OnInit {
  private readonly service = inject(QualityService);
  private readonly toast = inject(ToastService);

  actions = signal<CorrectiveAction[]>([]);
  inspections = signal<QualityInspection[]>([]);
  loading = signal(true);
  actingId = signal<string | null>(null);
  search = signal('');

  showModal = signal(false);
  showCloseModal = signal(false);
  showEditModal = signal(false);
  saving = signal(false);
  modalError = signal('');
  editingId = signal<string | null>(null);
  confirmDelete = signal<CorrectiveAction | null>(null);
  closingId = signal<string | null>(null);

  form = { inspectionId: '', title: '', description: '', assignedTo: '', dueDate: '' };
  editForm = { title: '', description: '', assignedTo: '', dueDate: '', status: 'Open' };
  closeForm = { closingNotes: '' };

  statusOptions: SelectOption[] = [
    { value: 'Open', label: 'Open' },
    { value: 'InProgress', label: 'In Progress' },
    { value: 'Closed', label: 'Closed' },
  ];

  inspectionOptions = computed<SelectOption[]>(() => [
    { value: '', label: '— Select inspection —' },
    ...this.inspections().map(i => ({ value: i.id, label: `${i.id.slice(0, 8)} · ${i.referenceType} · ${i.status}` })),
  ]);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.actions().filter(a =>
      !q || a.title.toLowerCase().includes(q) || (a.assignedTo ?? '').toLowerCase().includes(q) || a.status.toLowerCase().includes(q)
    );
  });

  totalOpen = computed(() => this.actions().filter(a => a.status === 'Open').length);
  totalInProgress = computed(() => this.actions().filter(a => a.status === 'InProgress').length);
  totalClosed = computed(() => this.actions().filter(a => a.status === 'Closed').length);
  overdue = computed(() => {
    const now = new Date();
    return this.actions().filter(a => a.status !== 'Closed' && a.dueDate && new Date(a.dueDate) < now).length;
  });

  async ngOnInit() {
    const [actions, inspections] = await Promise.all([
      this.service.getCorrectiveActions(),
      this.service.getInspections(),
    ]);
    this.actions.set(actions);
    this.inspections.set(inspections);
    this.loading.set(false);
  }

  openCreate() {
    this.form = { inspectionId: '', title: '', description: '', assignedTo: '', dueDate: '' };
    this.modalError.set('');
    this.showModal.set(true);
  }

  async saveCreate() {
    if (!this.form.title.trim()) { this.modalError.set('Title is required.'); return; }
    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.createCorrectiveAction({
        inspectionId: this.form.inspectionId || '00000000-0000-0000-0000-000000000000',
        title: this.form.title,
        description: this.form.description || null,
        assignedTo: this.form.assignedTo || null,
        dueDate: this.form.dueDate || null,
      });
      this.actions.set(await this.service.getCorrectiveActions());
      this.showModal.set(false);
    } catch { this.modalError.set('Failed to create corrective action.'); }
    this.saving.set(false);
  }

  openEdit(a: CorrectiveAction) {
    this.editingId.set(a.id);
    this.editForm = { title: a.title, description: a.description ?? '', assignedTo: a.assignedTo ?? '', dueDate: a.dueDate?.slice(0, 10) ?? '', status: a.status };
    this.modalError.set('');
    this.showEditModal.set(true);
  }

  async saveEdit() {
    if (!this.editForm.title.trim()) { this.modalError.set('Title is required.'); return; }
    const id = this.editingId();
    if (!id) return;
    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.updateCorrectiveAction(id, {
        title: this.editForm.title,
        description: this.editForm.description || null,
        assignedTo: this.editForm.assignedTo || null,
        dueDate: this.editForm.dueDate || null,
        status: this.editForm.status,
      });
      this.actions.set(await this.service.getCorrectiveActions());
      this.showEditModal.set(false);
    } catch { this.modalError.set('Failed to update corrective action.'); }
    this.saving.set(false);
  }

  openClose(a: CorrectiveAction) {
    this.closingId.set(a.id);
    this.closeForm = { closingNotes: '' };
    this.modalError.set('');
    this.showCloseModal.set(true);
  }

  async saveClose() {
    const id = this.closingId();
    if (!id) return;
    this.saving.set(true);
    this.modalError.set('');
    try {
      await this.service.closeCorrectiveAction(id, { closingNotes: this.closeForm.closingNotes || null });
      this.actions.set(await this.service.getCorrectiveActions());
      this.showCloseModal.set(false);
    } catch { this.modalError.set('Failed to close corrective action.'); }
    this.saving.set(false);
  }

  async confirmAndDelete() {
    const a = this.confirmDelete();
    if (!a) return;
    this.confirmDelete.set(null);
    this.actingId.set(a.id);
    try {
      await this.service.deleteCorrectiveAction(a.id);
      this.actions.set(this.actions().filter(x => x.id !== a.id));
    } catch { this.toast.error('Failed to delete corrective action.'); }
    this.actingId.set(null);
  }

  tone(status: string): BadgeTone {
    if (status === 'Closed') return 'success';
    if (status === 'InProgress') return 'primary';
    if (status === 'Open') return 'warning';
    return 'neutral';
  }

  isOverdue(a: CorrectiveAction): boolean {
    return a.status !== 'Closed' && !!a.dueDate && new Date(a.dueDate) < new Date();
  }
}
