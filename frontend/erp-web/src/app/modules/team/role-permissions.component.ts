import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { Role, RolesService } from './roles.service';

interface PermissionGroup {
  name: string;
  codes: string[];
}

const GROUP_DISPLAY_NAMES: Record<string, string> = {
  Lead: 'CRM',
  Opportunity: 'CRM',
  Contact: 'CRM',
};

@Component({
  selector: 'app-role-permissions',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SelectComponent, SkeletonComponent],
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
    const groups = new Map<string, string[]>();
    for (const code of this.allPermissionCodes()) {
      const groupName = code.includes('.') ? code.split('.')[0] : code;
      const list = groups.get(groupName) ?? [];
      list.push(code);
      groups.set(groupName, list);
    }
    // Merge entries that share the same display name (e.g. Lead/Opportunity/Contact → CRM)
    const merged = new Map<string, string[]>();
    for (const [prefix, codes] of groups.entries()) {
      const display = GROUP_DISPLAY_NAMES[prefix] ?? prefix;
      merged.set(display, [...(merged.get(display) ?? []), ...codes]);
    }
    return [...merged.entries()]
      .sort(([a], [b]) => a.localeCompare(b))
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
