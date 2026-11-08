import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { InputComponent } from '../../../shared/components/input.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { RolesService, OrgRole } from './roles.service';

const MODULE_SECTIONS: Record<string, string> = {
  Employee: 'HR', Attendance: 'HR', Leave: 'HR', Holiday: 'HR',
  Survey: 'HR', Recruitment: 'HR', Goal: 'HR', Review: 'HR',
  Team: 'HR', ESS: 'HR', BiometricDevice: 'HR', Asset: 'HR',
  EmployeeCase: 'HR', SalaryRevision: 'HR',
  Payroll: 'Payroll', SalaryStructure: 'Payroll', Tax: 'Payroll',
  TaxDeclaration: 'Payroll', Loan: 'Payroll', Reimbursement: 'Payroll',
  Bonus: 'Payroll', PriorEmployerIncome: 'Payroll', SalaryBankFile: 'Payroll',
  TaxCompliance: 'Payroll',
  Pf: 'Benefits', PfEcr: 'Benefits', Esi: 'Benefits', EsiReturn: 'Benefits', Insurance: 'Benefits',
  Lead: 'CRM', Contact: 'CRM', Opportunity: 'CRM', Automation: 'CRM', AiCallAgent: 'CRM',
  Project: 'Projects',
  Inventory: 'Inventory',
  Purchasing: 'Purchasing',
  Sales: 'Sales',
  Quality: 'Quality',
  Finance: 'Finance',
  Production: 'Production',
  Pos: 'POS',
  FixedAsset: 'Assets',
  Contract: 'Contracts',
  Maintenance: 'Maintenance',
  Subscription: 'Subscriptions',
  Workflow: 'Workflows',
  User: 'Organization', Organisation: 'Organization', Billing: 'Organization',
};

const MODULE_ORDER = [
  'HR', 'Payroll', 'Benefits', 'CRM', 'Projects', 'Inventory',
  'Purchasing', 'Sales', 'Quality', 'Finance', 'Production', 'POS',
  'Assets', 'Contracts', 'Maintenance', 'Subscriptions', 'Workflows', 'Organization',
];

@Component({
  selector: 'app-org-roles',
  standalone: true,
  imports: [FormsModule, PageHeaderComponent, ButtonComponent, InputComponent,
    SkeletonComponent, ModalComponent],
  templateUrl: './roles.component.html',
})
export class RolesComponent implements OnInit {
  private readonly service = inject(RolesService);

  roles = signal<OrgRole[]>([]);
  allPermissions = signal<string[]>([]);
  loading = signal(true);

  showCreate = signal(false);
  newRoleName = signal('');
  createError = signal('');
  saving = signal(false);

  editingRole = signal<OrgRole | null>(null);
  togglingCode = signal<string | null>(null);

  permGroups = computed(() => {
    const merged = new Map<string, string[]>();
    for (const code of this.allPermissions()) {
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
      });
  });

  async ngOnInit() {
    try {
      const [roles, perms] = await Promise.all([this.service.getRoles(), this.service.getAllPermissions()]);
      this.roles.set(roles);
      this.allPermissions.set(perms);
    } finally { this.loading.set(false); }
  }

  openCreate() {
    this.newRoleName.set('');
    this.createError.set('');
    this.showCreate.set(true);
  }

  async saveCreate() {
    if (!this.newRoleName().trim()) { this.createError.set('Name is required.'); return; }
    this.saving.set(true); this.createError.set('');
    try {
      await this.service.createRole(this.newRoleName().trim());
      this.roles.set(await this.service.getRoles());
      this.showCreate.set(false);
    } catch { this.createError.set('Failed to create role.'); }
    this.saving.set(false);
  }

  openEdit(role: OrgRole) { this.editingRole.set(role); }

  async togglePermission(code: string) {
    const role = this.editingRole();
    if (!role) return;
    this.togglingCode.set(code);
    try {
      if (role.permissionCodes.includes(code)) {
        await this.service.revokePermission(role.id, code);
      } else {
        await this.service.grantPermission(role.id, code);
      }
      const updated = await this.service.getRoles();
      this.roles.set(updated);
      this.editingRole.set(updated.find(r => r.id === role.id) ?? null);
    } catch { }
    this.togglingCode.set(null);
  }

  hasPermission(code: string) { return this.editingRole()?.permissionCodes.includes(code) ?? false; }

  categoryTags(role: OrgRole): string[] {
    const modules = new Set(role.permissionCodes.map(c => {
      const prefix = c.split('.')[0];
      return MODULE_SECTIONS[prefix] ?? prefix;
    }));
    const ordered = MODULE_ORDER.filter(m => modules.has(m));
    const others = [...modules].filter(m => !MODULE_ORDER.includes(m)).sort();
    return [...ordered, ...others];
  }

  actionLabel(code: string): string {
    const [prefix, action] = code.split('.');
    if (!action) return code;
    return MODULE_SECTIONS[prefix] ? `${prefix} · ${action}` : action;
  }

  groupGrantedCount(codes: string[]): number {
    const role = this.editingRole();
    if (!role) return 0;
    return codes.filter(c => role.permissionCodes.includes(c)).length;
  }
}
