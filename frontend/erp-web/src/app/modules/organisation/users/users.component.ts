import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { EntitledModulesStore } from '../../../core/modules/entitled-modules.store';
import { MODULES } from '../../../core/modules/module-registry';
import { DatePipe } from '@angular/common';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TableToolbarComponent } from '../../../shared/components/table-toolbar.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { InputComponent } from '../../../shared/components/input.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { UsersService, OrgUser } from './users.service';
import { RolesService } from '../roles/roles.service';
import { BranchService, Branch } from '../../hr/branches/branch.service';

@Component({
  selector: 'app-org-users',
  standalone: true,
  imports: [FormsModule, DatePipe, PageHeaderComponent, StatCardComponent, TableToolbarComponent,
    ButtonComponent, InputComponent, SelectComponent, BadgeComponent, SkeletonComponent, ModalComponent, IconComponent],
  templateUrl: './users.component.html',
})
export class UsersComponent implements OnInit {
  private readonly service = inject(UsersService);
  private readonly rolesService = inject(RolesService);
  private readonly branchService = inject(BranchService);

  users = signal<OrgUser[]>([]);
  loading = signal(true);
  search = signal('');

  showInvite = signal(false);
  saving = signal(false);
  modalError = signal('');
  inviteForm = { email: '', firstName: '', lastName: '', password: '', role: 'Employee' };

  // --- Module Access ---
  private readonly entitledModules = inject(EntitledModulesStore);

  // All org-entitled modules — deduplicated by code (registry has two INVENTORY entries).
  readonly gatedModules = computed(() => {
    const seen = new Set<string>();
    return MODULES.filter((m) => {
      if (seen.has(m.code)) return false;
      seen.add(m.code);
      return this.entitledModules.modules().some((e) => e.code === m.code);
    });
  });

  showManageAccess = signal(false);
  manageAccessTarget = signal<OrgUser | null>(null);
  manageAccessModules = signal<Set<string>>(new Set());
  manageAccessLoading = signal(false);
  manageAccessSaving = signal(false);
  manageAccessError = signal('');

  async openManageAccess(u: OrgUser) {
    this.manageAccessTarget.set(u);
    this.manageAccessError.set('');
    this.manageAccessLoading.set(true);
    this.showManageAccess.set(true);
    try {
      const codes = await this.service.getModuleAccess(u.id);
      this.manageAccessModules.set(new Set(codes));
    } catch { this.manageAccessError.set('Failed to load module access.'); }
    this.manageAccessLoading.set(false);
  }

  toggleModule(code: string) {
    this.manageAccessModules.update(s => {
      const next = new Set(s);
      if (next.has(code)) next.delete(code); else next.add(code);
      return next;
    });
  }

  hasModuleAccess(code: string) { return this.manageAccessModules().has(code); }

  async saveManageAccess() {
    const u = this.manageAccessTarget();
    if (!u) return;
    this.manageAccessSaving.set(true); this.manageAccessError.set('');
    try {
      await this.service.setModuleAccess(u.id, [...this.manageAccessModules()]);
      this.users.set(await this.service.getUsers());
      this.showManageAccess.set(false);
    } catch { this.manageAccessError.set('Failed to update module access.'); }
    this.manageAccessSaving.set(false);
  }
  // --- End Module Access ---

  showChangeRole = signal(false);
  changeRoleTarget = signal<OrgUser | null>(null);
  changeRoleValue = signal('Employee');
  changeRoleError = signal('');

  showReset = signal(false);
  resetTarget = signal<OrgUser | null>(null);
  resetPassword = signal('');
  resetError = signal('');

  confirmDeactivate = signal<OrgUser | null>(null);

  // --- Branch Scope ---
  allBranches = signal<Branch[]>([]);
  showBranchScope = signal(false);
  branchScopeTarget = signal<OrgUser | null>(null);
  selectedBranchIds = signal<Set<string>>(new Set());
  branchScopeSaving = signal(false);
  branchScopeError = signal('');

  roleOptions = signal<SelectOption[]>([
    { value: 'Admin', label: 'Admin' },
    { value: 'Employee', label: 'Employee' },
  ]);

  totalCount  = computed(() => this.users().length);
  activeCount = computed(() => this.users().filter(u => u.isActive).length);
  adminCount  = computed(() => this.users().filter(u => u.roleName === 'Admin').length);

  filtered = computed(() => {
    const q = this.search().toLowerCase();
    return this.users().filter(u =>
      !q || u.firstName.toLowerCase().includes(q) || u.lastName.toLowerCase().includes(q) ||
      u.email.toLowerCase().includes(q) || u.roleName.toLowerCase().includes(q)
    );
  });

  async ngOnInit() {
    try {
      const [users, roles, branches] = await Promise.all([
        this.service.getUsers(),
        this.rolesService.getRoles(),
        this.branchService.getAll().catch(() => [] as Branch[]),
        this.entitledModules.ensureLoaded(),
      ]);
      this.users.set(users);
      this.allBranches.set(branches);
      if (roles.length > 0)
        this.roleOptions.set(roles.map(r => ({ value: r.name, label: r.name })));
    } finally { this.loading.set(false); }
  }

  openInvite() {
    this.inviteForm = { email: '', firstName: '', lastName: '', password: '', role: 'Employee' };
    this.modalError.set('');
    this.showInvite.set(true);
  }

  async saveInvite() {
    const f = this.inviteForm;
    if (!f.email.trim() || !f.firstName.trim() || !f.lastName.trim() || !f.password.trim()) {
      this.modalError.set('All fields are required.'); return;
    }
    this.saving.set(true); this.modalError.set('');
    try {
      await this.service.invite({ email: f.email, firstName: f.firstName, lastName: f.lastName, password: f.password, role: f.role });
      this.users.set(await this.service.getUsers());
      this.showInvite.set(false);
    } catch { this.modalError.set('Failed to invite user. Email may already exist.'); }
    this.saving.set(false);
  }

  openChangeRole(u: OrgUser) {
    this.changeRoleTarget.set(u);
    this.changeRoleValue.set(u.roleName);
    this.changeRoleError.set('');
    this.showChangeRole.set(true);
  }

  async saveChangeRole() {
    const u = this.changeRoleTarget();
    if (!u) return;
    this.saving.set(true); this.changeRoleError.set('');
    try {
      await this.service.changeRole(u.id, this.changeRoleValue());
      this.users.set(await this.service.getUsers());
      this.showChangeRole.set(false);
    } catch { this.changeRoleError.set('Failed to change role.'); }
    this.saving.set(false);
  }

  openReset(u: OrgUser) {
    this.resetTarget.set(u);
    this.resetPassword.set('');
    this.resetError.set('');
    this.showReset.set(true);
  }

  async saveReset() {
    if (!this.resetPassword().trim()) { this.resetError.set('Password is required.'); return; }
    this.saving.set(true); this.resetError.set('');
    try {
      await this.service.resetPassword(this.resetTarget()!.id, this.resetPassword());
      this.showReset.set(false);
    } catch { this.resetError.set('Failed to reset password.'); }
    this.saving.set(false);
  }

  async reactivate(u: OrgUser) {
    await this.service.reactivate(u.id);
    this.users.set(await this.service.getUsers());
  }

  async confirmAndDeactivate() {
    const u = this.confirmDeactivate();
    if (!u) return;
    this.confirmDeactivate.set(null);
    await this.service.deactivate(u.id);
    this.users.set(await this.service.getUsers());
  }

  openBranchScope(u: OrgUser) {
    this.branchScopeTarget.set(u);
    this.selectedBranchIds.set(new Set());
    this.branchScopeError.set('');
    this.showBranchScope.set(true);
  }

  toggleBranch(id: string) {
    this.selectedBranchIds.update(s => {
      const next = new Set(s);
      if (next.has(id)) next.delete(id); else next.add(id);
      return next;
    });
  }

  hasBranch(id: string) { return this.selectedBranchIds().has(id); }

  async saveBranchScope() {
    const u = this.branchScopeTarget();
    if (!u) return;
    this.branchScopeSaving.set(true); this.branchScopeError.set('');
    try {
      await this.service.setBranchScope(u.id, [...this.selectedBranchIds()]);
      this.showBranchScope.set(false);
    } catch { this.branchScopeError.set('Failed to update branch scope.'); }
    this.branchScopeSaving.set(false);
  }
  // --- End Branch Scope ---

  initials(u: OrgUser) { return (u.firstName[0] + u.lastName[0]).toUpperCase(); }
  tone(u: OrgUser): BadgeTone { return u.isActive ? 'success' : 'neutral'; }
  roleTone(roleName: string): BadgeTone { return roleName === 'Admin' ? 'primary' : 'neutral'; }
  fullName(u: OrgUser) { return `${u.firstName} ${u.lastName}`; }
}
