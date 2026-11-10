import { Component, OnInit, signal, computed } from '@angular/core';
import { DatePipe } from '@angular/common';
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
import { EmailSequence, EmailSequenceService, SequenceEnrollment, SequenceStep } from './email-sequence.service';

import { Lead, LeadService } from '../leads/lead.service';
import { Contact, ContactService } from '../contacts/contact.service';

@Component({
  selector: 'app-crm-sequences',
  standalone: true,
  imports: [
    DatePipe, FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent,
    ModalComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './crm-sequences.component.html',
})
export class CrmSequencesComponent implements OnInit {
  private readonly sequenceService = inject(EmailSequenceService);
  private readonly leadService = inject(LeadService);
  private readonly contactService = inject(ContactService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  sequences = signal<EmailSequence[]>([]);
  sequenceFilter = signal('');
  readonly filteredSequences = computed(() => {
    const q = this.sequenceFilter().toLowerCase().trim();
    if (!q) return this.sequences();
    return this.sequences().filter(s =>
      s.name.toLowerCase().includes(q) || s.description?.toLowerCase().includes(q)
    );
  });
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

  // Sequence name inline editing
  editingName = signal(false);
  editNameValue = signal('');
  savingName = signal(false);

  startEditName(seq: EmailSequence): void {
    this.editNameValue.set(seq.name);
    this.editingName.set(true);
  }

  cancelEditName(): void {
    this.editingName.set(false);
  }

  async saveEditName(seq: EmailSequence): Promise<void> {
    const name = this.editNameValue().trim();
    if (!name || name === seq.name) { this.editingName.set(false); return; }
    this.savingName.set(true);
    try {
      await this.sequenceService.update(seq.id, name, seq.description, seq.isActive);
      const updated = { ...seq, name };
      this.sequences.update(list => list.map(s => s.id === seq.id ? updated : s));
      this.selectedSequence.set(updated as EmailSequence);
      this.editingName.set(false);
      this.toast.success('Sequence renamed.');
    } catch {
      this.toast.error('Could not rename sequence.');
    } finally {
      this.savingName.set(false);
    }
  }

  // Step inline editing
  editingStepId = signal<string | null>(null);
  editStepForm = { subject: '', body: '' };

  startEditStep(step: SequenceStep): void {
    this.editStepForm = { subject: step.subject, body: step.body };
    this.editingStepId.set(step.id);
  }

  cancelEditStep(): void {
    this.editingStepId.set(null);
  }

  async saveEditStep(seq: EmailSequence, stepId: string): Promise<void> {
    if (!this.editStepForm.subject.trim() || !this.editStepForm.body.trim()) return;
    try {
      await this.sequenceService.updateStep(seq.id, stepId, this.editStepForm.subject, this.editStepForm.body);
      this.editingStepId.set(null);
      const updated = await this.sequenceService.getById(seq.id);
      this.sequences.update(list => list.map(s => s.id === seq.id ? updated : s));
      this.selectedSequence.set(updated);
      this.toast.success('Step updated.');
    } catch {
      this.toast.error('Could not update step.');
    }
  }

  // Step drag-and-drop reorder
  draggedStepId = signal<string | null>(null);
  dragOverStepId = signal<string | null>(null);

  onDragStart(stepId: string): void {
    this.draggedStepId.set(stepId);
  }

  onDragOver(e: DragEvent, stepId: string): void {
    e.preventDefault();
    if (this.draggedStepId() !== stepId) this.dragOverStepId.set(stepId);
  }

  onDragLeave(stepId: string): void {
    if (this.dragOverStepId() === stepId) this.dragOverStepId.set(null);
  }

  async onDrop(e: DragEvent, seq: EmailSequence, targetStepId: string): Promise<void> {
    e.preventDefault();
    const fromId = this.draggedStepId();
    this.draggedStepId.set(null);
    this.dragOverStepId.set(null);
    if (!fromId || fromId === targetStepId) return;
    const steps = [...seq.steps].sort((a, b) => a.dayOffset - b.dayOffset);
    const fromIdx = steps.findIndex(s => s.id === fromId);
    const toIdx = steps.findIndex(s => s.id === targetStepId);
    if (fromIdx === -1 || toIdx === -1) return;
    const [moved] = steps.splice(fromIdx, 1);
    steps.splice(toIdx, 0, moved);
    try {
      await this.sequenceService.reorderSteps(seq.id, steps.map(s => s.id));
      const updated = await this.sequenceService.getById(seq.id);
      this.sequences.update(list => list.map(s => s.id === seq.id ? updated : s));
      this.selectedSequence.set(updated);
    } catch {
      this.toast.error('Could not reorder steps.');
    }
  }

  onDragEnd(): void {
    this.draggedStepId.set(null);
    this.dragOverStepId.set(null);
  }

  // Step body expand/collapse
  expandedStepIds = signal<Set<string>>(new Set());

  isStepExpanded(stepId: string): boolean {
    return this.expandedStepIds().has(stepId);
  }

  toggleStepBody(stepId: string): void {
    const next = new Set(this.expandedStepIds());
    if (next.has(stepId)) next.delete(stepId); else next.add(stepId);
    this.expandedStepIds.set(next);
  }

  async reorderStep(seq: EmailSequence, step: SequenceStep, direction: 'up' | 'down'): Promise<void> {
    const steps = [...seq.steps].sort((a, b) => a.dayOffset - b.dayOffset);
    const idx = steps.findIndex(s => s.id === step.id);
    const swapIdx = direction === 'up' ? idx - 1 : idx + 1;
    if (swapIdx < 0 || swapIdx >= steps.length) return;
    [steps[idx], steps[swapIdx]] = [steps[swapIdx], steps[idx]];
    try {
      await this.sequenceService.reorderSteps(seq.id, steps.map(s => s.id));
      const updated = await this.sequenceService.getById(seq.id);
      this.sequences.update(list => list.map(s => s.id === seq.id ? updated : s));
      this.selectedSequence.set(updated);
    } catch {
      this.toast.error('Could not reorder steps.');
    }
  }

  // Enrollments
  detailTab = signal<'steps' | 'enrollments'>('steps');
  enrollments = signal<SequenceEnrollment[]>([]);
  loadingEnrollments = signal(false);
  showEnrollModal = signal(false);
  enrollForm: { contactType: 'Lead' | 'Contact'; contactId: string } = { contactType: 'Lead', contactId: '' };
  enrollError = signal('');
  enrolling = signal(false);
  leads = signal<Lead[]>([]);
  contacts = signal<Contact[]>([]);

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
    this.detailTab.set('steps');
    this.enrollments.set([]);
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

  async loadEnrollments(sequenceId: string): Promise<void> {
    this.loadingEnrollments.set(true);
    try {
      this.enrollments.set(await this.sequenceService.getEnrollments(sequenceId));
    } finally {
      this.loadingEnrollments.set(false);
    }
  }

  async switchTab(tab: 'steps' | 'enrollments'): Promise<void> {
    this.detailTab.set(tab);
    if (tab === 'enrollments') {
      const seq = this.selectedSequence();
      if (seq) {
        if (this.leads().length === 0 && this.contacts().length === 0) {
          const [leads, contacts] = await Promise.all([
            this.leadService.getAll().catch(() => [] as Lead[]),
            this.contactService.getAll().catch(() => [] as Contact[]),
          ]);
          this.leads.set(leads);
          this.contacts.set(contacts);
        }
        await this.loadEnrollments(seq.id);
      }
    }
  }

  async openEnrollModal(): Promise<void> {
    this.enrollForm = { contactType: 'Lead', contactId: '' };
    this.enrollError.set('');
    if (this.leads().length === 0 && this.contacts().length === 0) {
      const [leads, contacts] = await Promise.all([
        this.leadService.getAll().catch(() => [] as Lead[]),
        this.contactService.getAll().catch(() => [] as Contact[]),
      ]);
      this.leads.set(leads);
      this.contacts.set(contacts);
    }
    this.showEnrollModal.set(true);
  }

  async enroll(): Promise<void> {
    const seq = this.selectedSequence();
    if (!seq || !this.enrollForm.contactId) { this.enrollError.set('Please select a contact or lead.'); return; }
    this.enrolling.set(true);
    try {
      await this.sequenceService.enroll(seq.id, this.enrollForm.contactType, this.enrollForm.contactId);
      this.toast.success('Enrolled successfully.');
      this.showEnrollModal.set(false);
      await this.loadEnrollments(seq.id);
    } catch {
      this.enrollError.set('Could not enroll — they may already be active in this sequence.');
    } finally {
      this.enrolling.set(false);
    }
  }

  async updateEnrollmentStatus(enrollment: SequenceEnrollment, status: string): Promise<void> {
    const seq = this.selectedSequence();
    if (!seq) return;
    try {
      await this.sequenceService.updateEnrollmentStatus(seq.id, enrollment.id, status);
      await this.loadEnrollments(seq.id);
    } catch {
      this.toast.error('Could not update status.');
    }
  }

  async unenroll(enrollment: SequenceEnrollment): Promise<void> {
    const seq = this.selectedSequence();
    if (!seq) return;
    try {
      await this.sequenceService.unenroll(seq.id, enrollment.id);
      this.enrollments.update(list => list.filter(e => e.id !== enrollment.id));
      this.toast.success('Unenrolled.');
    } catch {
      this.toast.error('Could not unenroll.');
    }
  }

  enrollmentContactName(enrollment: SequenceEnrollment): string {
    if (enrollment.contactType === 'Lead') {
      const lead = this.leads().find(l => l.id === enrollment.contactId);
      return lead ? `${lead.firstName} ${lead.lastName}` : enrollment.contactId;
    }
    const contact = this.contacts().find(c => c.id === enrollment.contactId);
    return contact ? `${contact.firstName} ${contact.lastName}` : enrollment.contactId;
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
