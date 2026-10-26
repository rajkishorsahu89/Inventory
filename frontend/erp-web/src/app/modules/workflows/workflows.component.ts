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

@Component({
  selector: 'app-workflows',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, PageHeaderComponent, ButtonComponent, CardComponent, SkeletonComponent, EmptyStateComponent, IconComponent, InputComponent, ModalComponent, WorkflowDiagramComponent],
  templateUrl: './workflows.component.html',
})
export class WorkflowsComponent implements OnInit {
  private svc = inject(WorkflowsService);
  definitions = signal<WorkflowDefinition[]>([]);
  loading = signal(true);
  error = signal('');
  showModal = false;
  showDiagramModal = false;
  diagramDef = signal<WorkflowDefinition | null>(null);
  diagramLoading = signal(false);
  saving = signal(false);
  editId: string | null = null;
  form: CreateDefinitionRequest = { name: '', entityType: 'SalesOrder', triggerCondition: 'Always', triggerValue: null, steps: [] };
  newStep = { stepOrder: 1, stepName: '', approverType: 'Role', approverId: '', selectedUsers: [] as string[], daysToRespond: 3 };

  readonly roleOptions = [
    { group: 'Management', items: ['CEO', 'COO', 'CFO', 'CTO'] },
    { group: 'Finance', items: ['Finance Manager', 'Finance Director', 'Accountant'] },
    { group: 'Operations', items: ['Operations Manager', 'Procurement Manager', 'Warehouse Manager'] },
    { group: 'HR', items: ['HR Manager', 'HR Director'] },
    { group: 'Sales', items: ['Sales Manager', 'Sales Director'] },
    { group: 'Department', items: ['Department Head', 'Team Lead'] },
  ];

  readonly userOptions = [
    'admin@example.com',
    'cfo@example.com',
    'finance.manager@example.com',
    'operations.manager@example.com',
    'hr.manager@example.com',
    'sales.manager@example.com',
    'procurement.manager@example.com',
    'team.lead@example.com',
  ];

  showUserDropdown = false;
  userSearch = '';

  filteredUsers() {
    const q = this.userSearch.toLowerCase();
    return q ? this.userOptions.filter(u => u.toLowerCase().includes(q)) : this.userOptions;
  }

  isUserSelected(u: string) { return this.newStep.selectedUsers.includes(u); }

  toggleUser(u: string) {
    const idx = this.newStep.selectedUsers.indexOf(u);
    if (idx === -1) this.newStep.selectedUsers = [...this.newStep.selectedUsers, u];
    else this.newStep.selectedUsers = this.newStep.selectedUsers.filter(x => x !== u);
  }

  removeSelectedUser(u: string) {
    this.newStep.selectedUsers = this.newStep.selectedUsers.filter(x => x !== u);
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(e: MouseEvent) {
    if (!(e.target as HTMLElement).closest('.user-dropdown-wrapper')) {
      this.showUserDropdown = false;
    }
  }

  async ngOnInit() { await this.load(); }
  async load() {
    this.loading.set(true);
    this.error.set('');
    try {
      this.definitions.set(await this.svc.getDefinitions());
    } catch (e: any) {
      this.error.set(e?.error?.error ?? e?.message ?? `HTTP ${e?.status ?? 'error'}`);
    } finally {
      this.loading.set(false);
    }
  }
  openNew() {
    this.editId = null;
    this.form = { name: '', entityType: 'SalesOrder', triggerCondition: 'Always', triggerValue: null, steps: [] };
    this.newStep = { stepOrder: 1, stepName: '', approverType: 'Role', approverId: '', selectedUsers: [], daysToRespond: 3 };
    this.showUserDropdown = false;
    this.userSearch = '';
    this.showModal = true;
  }
  addStep() {
    if (!this.newStep.stepName) return;
    const approverId = this.newStep.approverType === 'User'
      ? this.newStep.selectedUsers.join(', ')
      : this.newStep.approverId;
    if (!approverId) return;
    this.form.steps.push({
      stepOrder: this.newStep.stepOrder,
      stepName: this.newStep.stepName,
      approverType: this.newStep.approverType,
      approverId,
      daysToRespond: this.newStep.daysToRespond,
    });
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
  async remove(id: string) { if (confirm('Delete workflow?')) { await this.svc.delete(id); await this.load(); } }
}
