import { Component, OnInit, inject, signal, computed, HostListener } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { WorkflowsService, WorkflowDefinition, WorkflowInstance, WorkflowStep } from './workflows.service';
import { WorkflowDiagramComponent } from './workflow-diagram.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { BadgeComponent } from '../../shared/components/badge.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { IconComponent, IconName } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { InputComponent } from '../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { UsersService, OrgUser } from '../organisation/users/users.service';
import { RolesService } from '../organisation/roles/roles.service';
import { ToastService } from '../../core/toast/toast.service';

type Tab = 'overview' | 'steps' | 'diagram' | 'history';

interface StepForm {
  id?: string;
  stepOrder: number;
  stepName: string;
  approverType: string;
  approverId: string;
  daysToRespond: number;
  isParallel?: boolean;
  escalateTo?: string | null;
  stepCondition?: string | null;
  stepConditionValue?: number | null;
}

@Component({
  selector: 'app-workflow-detail',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, RouterLink,
    PageHeaderComponent, ButtonComponent, BadgeComponent, StatCardComponent,
    IconComponent, SkeletonComponent, InputComponent, SelectComponent,
    WorkflowDiagramComponent, ModalComponent],
  templateUrl: './workflow-detail.component.html',
})
export class WorkflowDetailComponent implements OnInit {
  private svc      = inject(WorkflowsService);
  private usersSvc = inject(UsersService);
  private rolesSvc = inject(RolesService);
  private toast    = inject(ToastService);
  private route    = inject(ActivatedRoute);
  private router   = inject(Router);

  // ── State ──────────────────────────────────────────────────────────────────
  loading          = signal(true);
  def              = signal<WorkflowDefinition | null>(null);
  instances        = signal<WorkflowInstance[]>([]);
  instancesLoading = signal(true);
  toggling         = signal(false);
  saving           = signal(false);
  activeTab        = signal<Tab>('overview');
  expandedId       = signal<string | null>(null);

  // Steps editing
  steps            = signal<StepForm[]>([]);
  editingIdx       = signal<number | null>(null);
  editBuf          = signal<StepForm | null>(null);
  dragOverIdx      = signal<number | null>(null);
  dragStartIdx: number | null = null;
  stepsChanged     = signal(false);
  deleteConfirmIdx = signal<number | null>(null);

  // New step form
  newStep = { stepName: '', approverType: 'Role' as string, approverId: '', selectedUsers: [] as string[], daysToRespond: 3 };
  showUserDropdown = false;
  userSearch = '';
  users = signal<OrgUser[]>([]);
  roles = signal<string[]>([]);

  // ── Computed ───────────────────────────────────────────────────────────────
  totalInstances  = computed(() => this.instances().length);
  pendingCount    = computed(() => this.instances().filter(i => i.status === 'Pending').length);
  approvedCount   = computed(() => this.instances().filter(i => i.status === 'Approved').length);
  rejectedCount   = computed(() => this.instances().filter(i => i.status === 'Rejected').length);

  tabs: { id: Tab; label: string; icon: IconName }[] = [
    { id: 'overview', label: 'Overview',  icon: 'file-text' },
    { id: 'steps',    label: 'Steps',     icon: 'list' },
    { id: 'diagram',  label: 'Diagram',   icon: 'sitemap' },
    { id: 'history',  label: 'History',   icon: 'clock' },
  ];


  // ── Lifecycle ──────────────────────────────────────────────────────────────
  async ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    const [, users, roles] = await Promise.all([
      this.loadDef(id),
      this.usersSvc.getUsers(),
      this.rolesSvc.getRoles(),
    ]);
    this.users.set(users);
    this.roles.set(roles.map(r => r.name));
    this.loadInstances(id);
  }

  async loadDef(id: string) {
    this.loading.set(true);
    try {
      const d = await this.svc.getDefinition(id);
      if (!d) { this.router.navigate(['/workflows']); return; }
      this.def.set(d);
      this.steps.set((d.steps ?? []).map(s => ({ ...s })));
    } finally { this.loading.set(false); }
  }

  async loadInstances(id: string) {
    this.instancesLoading.set(true);
    try { this.instances.set(await this.svc.getInstancesForDefinition(id)); }
    catch { this.instances.set([]); }
    finally { this.instancesLoading.set(false); }
  }

  // ── Toggle active ──────────────────────────────────────────────────────────
  async toggle() {
    const d = this.def(); if (!d) return;
    this.toggling.set(true);
    try { await this.svc.toggle(d.id); await this.loadDef(d.id); }
    finally { this.toggling.set(false); }
  }

  // ── Steps tab ──────────────────────────────────────────────────────────────
  startEdit(i: number) {
    this.editingIdx.set(i);
    this.editBuf.set({ ...this.steps()[i] });
  }
  cancelEdit() { this.editingIdx.set(null); this.editBuf.set(null); }
  saveEdit(i: number) {
    const buf = this.editBuf();
    if (!buf || !buf.stepName.trim() || !buf.approverId.trim()) return;
    this.steps.update(arr => arr.map((s, idx) => idx === i ? { ...buf } : s));
    this.editingIdx.set(null);
    this.editBuf.set(null);
    this.stepsChanged.set(true);
  }
  confirmRemoveStep(i: number) { this.deleteConfirmIdx.set(i); }
  async executeRemoveStep() {
    const i = this.deleteConfirmIdx();
    if (i === null) return;
    this.steps.update(arr => arr.filter((_, idx) => idx !== i)
      .map((s, idx) => ({ ...s, stepOrder: idx + 1 })));
    this.deleteConfirmIdx.set(null);
    await this.saveSteps();
  }

  addStep() {
    if (!this.newStep.stepName.trim()) {
      this.toast.error('Enter a step name.'); return;
    }
    const approverId = this.newStep.approverType === 'User'
      ? this.newStep.selectedUsers.join(', ')
      : this.newStep.approverId;
    if (!approverId) {
      this.toast.error(this.newStep.approverType === 'User' ? 'Select at least one user.' : 'Select a role.'); return;
    }
    this.steps.update(arr => [...arr, {
      stepOrder: arr.length + 1,
      stepName: this.newStep.stepName.trim(),
      approverType: this.newStep.approverType,
      approverId,
      daysToRespond: this.newStep.daysToRespond || 3,
    }]);
    this.newStep = { stepName: '', approverType: 'Role', approverId: '', selectedUsers: [], daysToRespond: 3 };
    this.showUserDropdown = false;
    this.userSearch = '';
    this.stepsChanged.set(true);
  }

  async saveSteps() {
    const d = this.def(); if (!d) return;
    // Auto-add pending step if the user filled the form but forgot to click Add
    if (this.newStep.stepName.trim()) {
      this.addStep();
      // If addStep failed validation (toast shown), approverId is still empty — bail out
      const approverId = this.newStep.approverType === 'User'
        ? this.newStep.selectedUsers.join(', ')
        : this.newStep.approverId;
      if (this.newStep.stepName.trim() && !approverId) return; // addStep() already showed toast
    }
    const payload = this.steps().map(s => ({
      stepOrder: s.stepOrder, stepName: s.stepName,
      approverType: s.approverType, approverId: s.approverId,
      daysToRespond: s.daysToRespond,
      isParallel: s.isParallel ?? false,
      escalateTo: s.escalateTo ?? null,
      stepCondition: s.stepCondition ?? null,
      stepConditionValue: s.stepConditionValue ?? null,
    }));
    this.saving.set(true);
    try {
      await this.svc.update(d.id, {
        name: d.name, entityType: d.entityType,
        triggerCondition: d.triggerCondition, triggerValue: d.triggerValue,
        steps: payload,
      });
      this.stepsChanged.set(false);
      await this.loadDef(d.id);
      this.toast.success('Steps saved.');
    } catch (err: any) {
      this.toast.error(`Save failed: ${err?.error?.error ?? err?.message ?? 'unknown error'}`);
    } finally { this.saving.set(false); }
  }

  // ── Drag & drop reorder ────────────────────────────────────────────────────
  onDragStart(i: number) { this.dragStartIdx = i; }
  onDragOver(e: DragEvent, i: number) { e.preventDefault(); this.dragOverIdx.set(i); }
  onDrop(e: DragEvent, i: number) {
    e.preventDefault();
    const from = this.dragStartIdx;
    if (from === null || from === i) { this.dragOverIdx.set(null); return; }
    this.steps.update(arr => {
      const copy = [...arr];
      const [moved] = copy.splice(from, 1);
      copy.splice(i, 0, moved);
      return copy.map((s, idx) => ({ ...s, stepOrder: idx + 1 }));
    });
    this.dragOverIdx.set(null);
    this.dragStartIdx = null;
    this.stepsChanged.set(true);
  }
  onDragEnd() { this.dragOverIdx.set(null); this.dragStartIdx = null; }

  // ── User lookup helpers ────────────────────────────────────────────────────
  userByEmail(email: string): OrgUser | undefined {
    return this.users().find(u => u.email.toLowerCase() === email.trim().toLowerCase());
  }

  stepApproverLabel(step: StepForm): string {
    if (step.approverType !== 'User') return step.approverId;
    return step.approverId.split(',').map(e => {
      const u = this.userByEmail(e.trim());
      return u ? `${u.firstName} ${u.lastName}` : e.trim();
    }).join(', ');
  }

  stepApproverSub(step: StepForm): string {
    if (step.approverType !== 'User') return '';
    return step.approverId.split(',').map(e => {
      const u = this.userByEmail(e.trim());
      return u ? u.roleName : '';
    }).filter(Boolean).join(', ');
  }

  // ── Users dropdown ─────────────────────────────────────────────────────────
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
  onDocClick(e: MouseEvent) {
    if (!(e.target as HTMLElement).closest('.user-dd-wrap')) this.showUserDropdown = false;
  }

  // ── History ────────────────────────────────────────────────────────────────
  toggleExpand(id: string) { this.expandedId.set(this.expandedId() === id ? null : id); }
  statusTone(s: string) {
    if (s === 'Approved') return 'success' as const;
    if (s === 'Rejected') return 'danger' as const;
    return 'warning' as const;
  }
}
