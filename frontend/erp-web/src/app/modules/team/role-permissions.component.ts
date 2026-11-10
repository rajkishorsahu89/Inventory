import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { Role, RolesService } from './roles.service';

interface PermissionGroup {
  name: string;
  codes: string[];
}

const MODULE_SECTIONS: Record<string, string> = {
  // HR — Employee (self-service)
  ESS: 'HR · Employee',
  // HR — Manager (team oversight)
  Leave: 'HR · Manager', Goal: 'HR · Manager', Review: 'HR · Manager',
  Team: 'HR · Manager', Recruitment: 'HR · Manager',
  // HR — Admin
  Employee: 'HR · Admin', Attendance: 'HR · Admin', Holiday: 'HR · Admin',
  Survey: 'HR · Admin', BiometricDevice: 'HR · Admin', Asset: 'HR · Admin',
  EmployeeCase: 'HR · Admin', SalaryRevision: 'HR · Admin',
  // Payroll
  Payroll: 'Payroll', SalaryStructure: 'Payroll', Tax: 'Payroll',
  TaxDeclaration: 'Payroll', Loan: 'Payroll', Reimbursement: 'Payroll',
  Bonus: 'Payroll', PriorEmployerIncome: 'Payroll', SalaryBankFile: 'Payroll',
  TaxCompliance: 'Payroll',
  // Benefits
  Pf: 'Benefits', PfEcr: 'Benefits', Esi: 'Benefits', EsiReturn: 'Benefits', Insurance: 'Benefits',
  // CRM
  Lead: 'CRM', Contact: 'CRM', Opportunity: 'CRM', Automation: 'CRM', AiCallAgent: 'CRM',
  // Projects
  Project: 'Projects',
  // Inventory
  Inventory: 'Inventory',
  // Purchasing
  Purchasing: 'Purchasing',
  // Sales
  Sales: 'Sales',
  // Quality
  Quality: 'Quality',
  // Finance
  Finance: 'Finance',
  // Production
  Production: 'Production',
  // POS
  Pos: 'POS',
  // Fixed Assets
  FixedAsset: 'Assets',
  // Contracts
  Contract: 'Contracts',
  // Maintenance
  Maintenance: 'Maintenance',
  // Subscriptions
  Subscription: 'Subscriptions',
  // Workflows
  Workflow: 'Workflows',
  // Organization / Admin
  User: 'Organization', Organisation: 'Organization', Billing: 'Organization',
};

const MODULE_ORDER = [
  'HR · Employee', 'HR · Manager', 'HR · Admin',
  'Payroll', 'Benefits', 'CRM', 'Projects', 'Inventory',
  'Purchasing', 'Sales', 'Quality', 'Finance', 'Production', 'POS',
  'Assets', 'Contracts', 'Maintenance', 'Subscriptions', 'Workflows', 'Organization',
];

const HR_SECTIONS = new Set(['HR · Employee', 'HR · Manager', 'HR · Admin']);

@Component({
  selector: 'app-role-permissions',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, ModalComponent, PageHeaderComponent, SelectComponent, SkeletonComponent],
  templateUrl: './role-permissions.component.html',
})
export class RolePermissionsComponent implements OnInit {
  private readonly rolesService = inject(RolesService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Organization' }];

  loading = signal(true);
  roles = signal<Role[]>([]);
  allPermissionCodes = signal<string[]>([]);
  selectedRoleId = signal('');
  pendingCodes = signal<Set<string>>(new Set());

  addingRole = signal(false);
  savingRole = signal(false);
  newRoleName = '';

  roleOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Select a role…' },
    ...this.roles().map((r) => ({ value: r.id, label: r.name })),
  ]);

  selectedRole = computed<Role | null>(() => this.roles().find((r) => r.id === this.selectedRoleId()) ?? null);

  permissionGroups = computed<PermissionGroup[]>(() => {
    const merged = new Map<string, string[]>();
    for (const code of this.allPermissionCodes()) {
      const prefix = code.includes('.') ? code.split('.')[0] : code;
      const section = MODULE_SECTIONS[prefix] ?? prefix;
      merged.set(section, [...(merged.get(section) ?? []), code]);
    }
    return [...merged.entries()]
      .sort(([a], [b]) => {
        const ai = MODULE_ORDER.indexOf(a);
        const bi = MODULE_ORDER.indexOf(b);
        if (ai !== -1 && bi !== -1) return ai - bi;
        if (ai !== -1) return -1;
        if (bi !== -1) return 1;
        return a.localeCompare(b);
      })
      .map(([name, codes]) => ({ name, codes }));
  });

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const [roles, codes] = await Promise.all([this.rolesService.getAll(), this.rolesService.getAllPermissionCodes()]);
      this.roles.set(roles);
      this.allPermissionCodes.set(codes);
    } finally {
      this.loading.set(false);
    }
  }

  isGranted(code: string): boolean {
    return this.selectedRole()?.permissionCodes.includes(code) ?? false;
  }

  isPending(code: string): boolean {
    return this.pendingCodes().has(code);
  }

  async toggle(code: string): Promise<void> {
    const role = this.selectedRole();
    if (!role || this.isPending(code)) return;

    this.pendingCodes.update((set) => new Set(set).add(code));
    const currentlyGranted = this.isGranted(code);

    try {
      if (currentlyGranted) {
        await this.rolesService.revoke(role.id, code);
      } else {
        await this.rolesService.grant(role.id, code);
      }
      const updatedCodes = currentlyGranted
        ? role.permissionCodes.filter((c) => c !== code)
        : [...role.permissionCodes, code];
      this.roles.update((roles) => roles.map((r) => (r.id === role.id ? { ...r, permissionCodes: updatedCodes } : r)));
    } catch {
      this.toast.error(`Could not update '${code}'.`);
    } finally {
      this.pendingCodes.update((set) => {
        const next = new Set(set);
        next.delete(code);
        return next;
      });
    }
  }

  openEdit(roleId: string): void { this.selectedRoleId.set(roleId); }
  closeEdit(): void { this.selectedRoleId.set(''); }

  categoryTags(role: Role): string[] {
    const modules = new Set(role.permissionCodes.map(c => {
      const prefix = c.split('.')[0];
      return MODULE_SECTIONS[prefix] ?? prefix;
    }));
    // Collapse all HR sub-sections into a single "HR" badge
    const display = new Set([...modules].map(m => HR_SECTIONS.has(m) ? 'HR' : m));
    const displayOrder = ['HR', ...MODULE_ORDER.filter(m => !HR_SECTIONS.has(m))];
    const ordered = displayOrder.filter(m => display.has(m));
    const others = [...display].filter(m => !displayOrder.includes(m)).sort();
    return [...ordered, ...others];
  }

  actionLabel(code: string): string {
    const [prefix, action] = code.split('.');
    if (!action) return code;
    return MODULE_SECTIONS[prefix] ? `${prefix} · ${action}` : action;
  }

  groupGrantedCount(group: PermissionGroup): number {
    return group.codes.filter(c => this.isGranted(c)).length;
  }

  async addRole(): Promise<void> {
    if (!this.newRoleName.trim()) return;

    this.savingRole.set(true);
    try {
      const id = await this.rolesService.create(this.newRoleName.trim());
      this.roles.update((roles) => [...roles, { id, name: this.newRoleName.trim(), permissionCodes: [] }]);
      this.selectedRoleId.set(id);
      this.newRoleName = '';
      this.addingRole.set(false);
      this.toast.success('Role added.');
    } catch {
      this.toast.error('Could not add this role — it may already exist.');
    } finally {
      this.savingRole.set(false);
    }
  }
}
