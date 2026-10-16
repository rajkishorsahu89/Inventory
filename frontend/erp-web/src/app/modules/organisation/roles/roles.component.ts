import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { InputComponent } from '../../../shared/components/input.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { RolesService, OrgRole } from './roles.service';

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
    const perms = this.allPermissions();
    const groups: Record<string, string[]> = {};
    for (const p of perms) {
      const group = p.split('.')[0];
      (groups[group] ??= []).push(p);
    }
    return Object.entries(groups).sort(([a], [b]) => a.localeCompare(b));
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
    const cats = new Set(role.permissionCodes.map(c => c.split('.')[0]));
    return [...cats].sort();
  }

  actionLabel(code: string) { return code.split('.')[1] ?? code; }

  groupGrantedCount(codes: string[]): number {
    const role = this.editingRole();
    if (!role) return 0;
    return codes.filter(c => role.permissionCodes.includes(c)).length;
  }
}
