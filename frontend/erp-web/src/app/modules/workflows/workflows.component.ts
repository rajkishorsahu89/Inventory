import { Component, OnInit, inject, signal, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { WorkflowsService, WorkflowDefinition, CreateDefinitionRequest } from './workflows.service';
import { WorkflowDiagramComponent } from './workflow-diagram.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { UsersService, OrgUser } from '../organisation/users/users.service';
import { RolesService } from '../organisation/roles/roles.service';
import { ToastService } from '../../core/toast/toast.service';

@Component({
  selector: 'app-workflows',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, PageHeaderComponent, ButtonComponent, CardComponent,
    SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent,
    WorkflowDiagramComponent, SelectComponent, BadgeComponent],
  templateUrl: './workflows.component.html',
})
export class WorkflowsComponent implements OnInit {
  private svc = inject(WorkflowsService);
  private usersSvc = inject(UsersService);
  private rolesSvc = inject(RolesService);
  private toast = inject(ToastService);

  definitions = signal<WorkflowDefinition[]>([]);
  loading = signal(true);
  error = signal('');
  users = signal<OrgUser[]>([]);
  roles = signal<string[]>([]);

  showModal = false;
  showDiagramModal = false;
  diagramDef = signal<WorkflowDefinition | null>(null);
  diagramLoading = signal(false);
  saving = signal(false);
  stepsLoading = signal(false);
  editId: string | null = null;

  deleteConfirmId = signal<string | null>(null);

  form: CreateDefinitionRequest = { name: '', entityType: 'SalesOrder', triggerCondition: 'Always', triggerValue: null, steps: [] };
  newStep = { stepOrder: 1, stepName: '', approverType: 'Role', approverId: '', selectedUsers: [] as string[], daysToRespond: 3 };

  readonly entityTypeOptions: SelectOption[] = [
    { value: 'SalesOrder', label: 'Sales Order' },
    { value: 'PurchaseOrder', label: 'Purchase Order' },
    { value: 'Expense', label: 'Expense' },
    { value: 'Leave', label: 'Leave' },
  ];

  readonly triggerOptions: SelectOption[] = [
    { value: 'Always', label: 'Always' },
    { value: 'AmountGt', label: 'Amount >' },
    { value: 'AmountGte', label: 'Amount >=' },
  ];

  // Entities with no monetary amount — amount triggers are irrelevant
  private readonly amountlessEntities = new Set(['Leave']);

  get availableTriggerOptions(): SelectOption[] {
    return this.amountlessEntities.has(this.form.entityType)
      ? this.triggerOptions.filter(o => o.value === 'Always')
      : this.triggerOptions;
  }

  onEntityTypeChange(value: string) {
    this.form.entityType = value;
    if (this.amountlessEntities.has(value)) {
      this.form.triggerCondition = 'Always';
      this.form.triggerValue = null;
    }
  }


  showUserDropdown = false;
  userSearch = '';

  filteredUsers() {
    const q = this.userSearch.toLowerCase();
    const all = this.users().filter(u => u.isActive);
    return q ? all.filter(u =>
      `${u.firstName} ${u.lastName}`.toLowerCase().includes(q) ||
      u.email.toLowerCase().includes(q)) : all;
  }

  isUserSelected(email: string) { return this.newStep.selectedUsers.includes(email); }

  toggleUser(email: string) {
    const idx = this.newStep.selectedUsers.indexOf(email);
    if (idx === -1) this.newStep.selectedUsers = [...this.newStep.selectedUsers, email];
    else this.newStep.selectedUsers = this.newStep.selectedUsers.filter(x => x !== email);
  }

  removeSelectedUser(email: string) {
    this.newStep.selectedUsers = this.newStep.selectedUsers.filter(x => x !== email);
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(e: MouseEvent) {
    if (!(e.target as HTMLElement).closest('.user-dropdown-wrapper')) {
      this.showUserDropdown = false;
    }
  }

  async ngOnInit() {
    const [, users, roles] = await Promise.all([this.load(), this.usersSvc.getUsers(), this.rolesSvc.getRoles()]);
    this.users.set(users);
    this.roles.set(roles.map(r => r.name));
  }

  async load() {
    this.loading.set(true);
    this.error.set('');
    try { this.definitions.set(await this.svc.getDefinitions()); }
    catch (e: any) { this.error.set(e?.error?.error ?? e?.message ?? `HTTP ${e?.status ?? 'error'}`); }
    finally { this.loading.set(false); }
  }

  openNew() {
    this.editId = null;
    this.form = { name: '', entityType: 'SalesOrder', triggerCondition: 'Always', triggerValue: null, steps: [] };
    this.newStep = { stepOrder: 1, stepName: '', approverType: 'Role', approverId: '', selectedUsers: [], daysToRespond: 3 };
    this.showUserDropdown = false;
    this.userSearch = '';
    this.showModal = true;
  }

  async openEdit(d: WorkflowDefinition) {
    this.editId = d.id;
    this.form = { name: d.name, entityType: d.entityType, triggerCondition: d.triggerCondition, triggerValue: d.triggerValue, steps: [] };
    this.newStep = { stepOrder: 1, stepName: '', approverType: 'Role', approverId: '', selectedUsers: [], daysToRespond: 3 };
    this.showUserDropdown = false;
    this.userSearch = '';
    this.stepsLoading.set(true);
    this.showModal = true;
    try {
      const full = await this.svc.getDefinition(d.id);
      const mappedSteps = (full.steps ?? []).map(s => ({
        stepOrder: s.stepOrder, stepName: s.stepName,
        approverType: s.approverType, approverId: s.approverId,
        daysToRespond: s.daysToRespond,
        isParallel: s.isParallel ?? false,
        escalateTo: s.escalateTo ?? null,
        stepCondition: s.stepCondition ?? null,
        stepConditionValue: s.stepConditionValue ?? null,
      }));
      // Mutate in-place so any steps the user added while loading are preserved
      this.form.name = full.name;
      this.form.entityType = full.entityType;
      this.form.triggerCondition = full.triggerCondition;
      this.form.triggerValue = full.triggerValue;
      if (mappedSteps.length > 0) {
        this.form.steps = [...mappedSteps];
      }
      this.newStep = { stepOrder: this.form.steps.length + 1, stepName: '', approverType: 'Role', approverId: '', selectedUsers: [], daysToRespond: 3 };
    } catch (err: any) {
      console.error('getDefinition failed', err);
      this.toast.error(`Could not load steps: ${err?.message ?? 'unknown error'}`);
    } finally {
      this.stepsLoading.set(false);
    }
  }

  addStep() {
    if (!this.newStep.stepName?.trim()) return;
    const approverId = this.newStep.approverType === 'User'
      ? this.newStep.selectedUsers.join(', ')
      : this.newStep.approverId;
    if (!approverId) return;
    this.form.steps = [...this.form.steps, {
      stepOrder: this.form.steps.length + 1,
      stepName: this.newStep.stepName.trim(),
      approverType: this.newStep.approverType,
      approverId,
      daysToRespond: this.newStep.daysToRespond,
      isParallel: false,
      escalateTo: null,
      stepCondition: null,
      stepConditionValue: null,
    }];
    this.newStep = { stepOrder: this.form.steps.length + 1, stepName: '', approverType: 'Role', approverId: '', selectedUsers: [], daysToRespond: 3 };
    this.showUserDropdown = false;
    this.userSearch = '';
  }

  removeStep(i: number) { this.form.steps.splice(i, 1); }

  async save() {
    this.saving.set(true);
    try {
      if (this.editId) await this.svc.update(this.editId, this.form);
      else await this.svc.create(this.form);
      this.showModal = false;
      await this.load();
    } finally { this.saving.set(false); }
  }

  async openDiagram(d: WorkflowDefinition) {
    this.diagramDef.set(d);
    this.showDiagramModal = true;
    this.diagramLoading.set(true);
    try { this.diagramDef.set(await this.svc.getDefinition(d.id)); }
    catch { } finally { this.diagramLoading.set(false); }
  }

  async toggle(id: string) { await this.svc.toggle(id); await this.load(); }

  confirmRemove(id: string) { this.deleteConfirmId.set(id); }

  async executeRemove() {
    const id = this.deleteConfirmId();
    if (!id) return;
    await this.svc.delete(id);
    this.deleteConfirmId.set(null);
    await this.load();
  }
}
