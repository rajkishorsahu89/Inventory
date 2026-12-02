import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../../../core/api/api.config';
import { ToastService } from '../../../core/toast/toast.service';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';

interface SsoConfig {
  id: string;
  provider: string;
  clientId: string;
  aadTenantId: string | null;
  allowedDomains: string | null;
  isEnabled: boolean;
}

interface ProviderForm {
  clientId: string;
  clientSecret: string;
  aadTenantId: string;
  allowedDomains: string;
  isEnabled: boolean;
}

function emptyForm(): ProviderForm {
  return { clientId: '', clientSecret: '', aadTenantId: '', allowedDomains: '', isEnabled: true };
}

@Component({
  selector: 'app-organisation-sso',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent],
  templateUrl: './organisation-sso.component.html',
})
export class OrganisationSsoComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Organization' }, { label: 'SSO / Identity' }];

  loading = signal(true);
  configs = signal<SsoConfig[]>([]);

  // Per-provider editing state
  editingProvider = signal<string | null>(null);
  saving = signal(false);
  form: ProviderForm = emptyForm();

  readonly providers = [
    { id: 'google', label: 'Google Workspace', icon: 'google' },
    { id: 'microsoft', label: 'Microsoft Entra ID', icon: 'microsoft' },
  ];

  async ngOnInit(): Promise<void> {
    try {
      const list = await firstValueFrom(
        this.http.get<SsoConfig[]>(`${API_BASE_URL}/api/organisation/sso`)
      );
      this.configs.set(list);
    } finally {
      this.loading.set(false);
    }
  }

  configFor(provider: string): SsoConfig | undefined {
    return this.configs().find(c => c.provider === provider);
  }

  startEdit(provider: string): void {
    const existing = this.configFor(provider);
    this.form = existing
      ? { clientId: existing.clientId, clientSecret: '', aadTenantId: existing.aadTenantId ?? '', allowedDomains: existing.allowedDomains ?? '', isEnabled: existing.isEnabled }
      : emptyForm();
    this.editingProvider.set(provider);
  }

  cancelEdit(): void {
    this.editingProvider.set(null);
  }

  async save(): Promise<void> {
    const provider = this.editingProvider();
    if (!provider) return;

    if (!this.form.clientId.trim() || !this.form.clientSecret.trim()) {
      this.toast.error('Client ID and Client Secret are required.');
      return;
    }

    this.saving.set(true);
    try {
      const updated = await firstValueFrom(
        this.http.put<SsoConfig>(`${API_BASE_URL}/api/organisation/sso/${provider}`, {
          clientId: this.form.clientId.trim(),
          clientSecret: this.form.clientSecret.trim(),
          aadTenantId: this.form.aadTenantId.trim() || null,
          allowedDomains: this.form.allowedDomains.trim() || null,
          isEnabled: this.form.isEnabled,
        })
      );
      this.configs.update(list => {
        const idx = list.findIndex(c => c.provider === provider);
        return idx >= 0 ? list.map((c, i) => (i === idx ? updated : c)) : [...list, updated];
      });
      this.editingProvider.set(null);
      this.toast.success('SSO configuration saved.');
    } catch {
      this.toast.error('Could not save SSO configuration.');
    } finally {
      this.saving.set(false);
    }
  }

  async remove(provider: string): Promise<void> {
    try {
      await firstValueFrom(this.http.delete(`${API_BASE_URL}/api/organisation/sso/${provider}`));
      this.configs.update(list => list.filter(c => c.provider !== provider));
      this.toast.success('SSO configuration removed.');
    } catch {
      this.toast.error('Could not remove SSO configuration.');
    }
  }
}
