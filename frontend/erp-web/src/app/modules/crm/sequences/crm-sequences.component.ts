import { Component, OnInit, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { inject } from '@angular/core';
import { BadgeComponent } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ToastService } from '../../../core/toast/toast.service';
import { EmailSequence, EmailSequenceService, SequenceStep } from './email-sequence.service';

@Component({
  selector: 'app-crm-sequences',
  standalone: true,
  imports: [
    FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    ModalComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './crm-sequences.component.html',
})
export class CrmSequencesComponent implements OnInit {
  private readonly sequenceService = inject(EmailSequenceService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  sequences = signal<EmailSequence[]>([]);
  selectedSequence = signal<EmailSequence | null>(null);
  showCreateModal = signal(false);
  showStepModal = signal(false);
  showConfirmDelete = signal(false);
  pendingDeleteId = signal<string | null>(null);
  showConfirmStepDelete = signal(false);
  pendingStepDelete = signal<{ sequenceId: string; stepId: string } | null>(null);
  showConfirmToggle = signal(false);
  pendingToggleSeq = signal<EmailSequence | null>(null);
  saving = signal(false);
  deletingId = signal<string | null>(null);

  createForm = { name: '', description: '' };
  createSteps: { dayOffset: number; subject: string; body: string }[] = [];
  createError = signal('');

  stepForm = { dayOffset: 0, subject: '', body: '' };
  stepError = signal('');

  readonly detailSequence = computed(() => {
    if (!this.selectedSequence()) return null;
    return this.sequences().find(s => s.id === this.selectedSequence()!.id) ?? null;
  });

  async ngOnInit(): Promise<void> {
    await this.refresh();
  }

  private readonly STORAGE_KEY = 'crm_seq_selected';

  private savedId(): string | null {
    try { return localStorage.getItem(this.STORAGE_KEY); } catch { return null; }
  }

  private saveId(id: string | null): void {
    try {
      if (id) localStorage.setItem(this.STORAGE_KEY, id);
      else localStorage.removeItem(this.STORAGE_KEY);
    } catch { /* ignore */ }
  }

  async refresh(): Promise<void> {
    this.loading.set(true);
    try {
      const list = await this.sequenceService.getAll();
      this.sequences.set(list);
      const targetId = this.selectedSequence()?.id ?? this.savedId();
      const reselect = targetId ? list.find(s => s.id === targetId) : null;
      const next = reselect ?? list[0] ?? null;
      this.selectedSequence.set(next);
      this.saveId(next?.id ?? null);
    } finally {
      this.loading.set(false);
    }
  }

  openCreate(): void {
    this.createForm = { name: '', description: '' };
    this.createSteps = [];
    this.createError.set('');
    this.showCreateModal.set(true);
  }

  addDraftStep(): void {
    this.createSteps.push({ dayOffset: this.createSteps.length * 3, subject: '', body: '' });
  }

  removeDraftStep(index: number): void {
    this.createSteps.splice(index, 1);
  }

  async createSequence(): Promise<void> {
    if (!this.createForm.name.trim()) { this.createError.set('Name is required.'); return; }
    this.saving.set(true);
    try {
      await this.sequenceService.create({
        name: this.createForm.name,
        description: this.createForm.description || null,
        steps: this.createSteps,
      });
      this.toast.success('Sequence created.');
      this.showCreateModal.set(false);
      await this.refresh();
    } catch {
      this.createError.set('Could not create sequence — please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  selectSequence(seq: EmailSequence): void {
    if (this.selectedSequence()?.id === seq.id) return;
    this.selectedSequence.set(seq);
    this.saveId(seq.id);
  }

  openAddStep(): void {
    this.stepForm = { dayOffset: (this.detailSequence()?.steps.length ?? 0) * 3, subject: '', body: '' };
    this.stepError.set('');
    this.showStepModal.set(true);
  }

  async addStep(): Promise<void> {
    const seq = this.selectedSequence();
    if (!seq || !this.stepForm.subject.trim() || !this.stepForm.body.trim()) {
      this.stepError.set('Subject and body are required.');
      return;
    }
    this.saving.set(true);
    try {
      await this.sequenceService.addStep(seq.id, this.stepForm.dayOffset, this.stepForm.subject, this.stepForm.body);
      this.toast.success('Step added.');
      this.showStepModal.set(false);
      const updated = await this.sequenceService.getById(seq.id);
      this.sequences.update(list => list.map(s => s.id === seq.id ? updated : s));
      this.selectedSequence.set(updated);
    } catch {
      this.stepError.set('Could not add step — please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  confirmRemoveStep(sequenceId: string, stepId: string): void {
    this.pendingStepDelete.set({ sequenceId, stepId });
    this.showConfirmStepDelete.set(true);
  }

  cancelRemoveStep(): void {
    this.pendingStepDelete.set(null);
    this.showConfirmStepDelete.set(false);
  }

  async removeStep(): Promise<void> {
    const pending = this.pendingStepDelete();
    if (!pending) return;
    this.showConfirmStepDelete.set(false);
    try {
      await this.sequenceService.removeStep(pending.sequenceId, pending.stepId);
      const updated = await this.sequenceService.getById(pending.sequenceId);
      this.sequences.update(list => list.map(s => s.id === pending.sequenceId ? updated : s));
      if (this.selectedSequence()?.id === pending.sequenceId) this.selectedSequence.set(updated);
      this.toast.success('Step removed.');
    } catch {
      this.toast.error('Could not remove step.');
    } finally {
      this.pendingStepDelete.set(null);
    }
  }

  confirmToggleActive(seq: EmailSequence): void {
    this.pendingToggleSeq.set(seq);
    this.showConfirmToggle.set(true);
  }

  cancelToggleActive(): void {
    this.pendingToggleSeq.set(null);
    this.showConfirmToggle.set(false);
  }

  async toggleActive(): Promise<void> {
    const seq = this.pendingToggleSeq();
    if (!seq) return;
    this.showConfirmToggle.set(false);
    try {
      await this.sequenceService.update(seq.id, seq.name, seq.description, !seq.isActive);
      this.pendingToggleSeq.set(null);
      await this.refresh();
    } catch {
      this.toast.error('Could not update sequence.');
      this.pendingToggleSeq.set(null);
    }
  }

  confirmDeleteSequence(id: string): void {
    this.pendingDeleteId.set(id);
    this.showConfirmDelete.set(true);
  }

  cancelDeleteSequence(): void {
    this.pendingDeleteId.set(null);
    this.showConfirmDelete.set(false);
  }

  async deleteSequence(): Promise<void> {
    const id = this.pendingDeleteId();
    if (!id) return;
    this.deletingId.set(id);
    this.showConfirmDelete.set(false);
    try {
      await this.sequenceService.delete(id);
      this.sequences.update(list => list.filter(s => s.id !== id));
      if (this.selectedSequence()?.id === id) this.selectedSequence.set(null);
      this.toast.success('Sequence deleted.');
    } catch {
      this.toast.error('Could not delete sequence.');
    } finally {
      this.deletingId.set(null);
      this.pendingDeleteId.set(null);
    }
  }
}
