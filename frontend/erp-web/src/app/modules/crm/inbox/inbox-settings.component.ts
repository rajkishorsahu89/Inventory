import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { CardComponent } from '../../../shared/components/card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { InboxSettingsService, InboxSettingDto, SaveInboxSettingRequest } from './inbox-settings.service';
import { API_BASE_URL } from '../../../core/api/api.config';

interface ChannelForm {
  isEnabled: boolean;
  // WhatsApp
  phoneNumberId: string;
  // Instagram
  pageId: string;
  // Shared
  accessToken: string;
  appSecret: string;
  webhookVerifyToken: string;
  // Email
  smtpHost: string;
  smtpPort: number;
  smtpUseSsl: boolean;
  smtpUser: string;
  smtpPassword: string;
  fromAddress: string;
  fromName: string;
}

function defaultForm(): ChannelForm {
  return {
    isEnabled: false,
    phoneNumberId: '',
    pageId: '',
    accessToken: '',
    appSecret: '',
    webhookVerifyToken: '',
    smtpHost: '',
    smtpPort: 587,
    smtpUseSsl: true,
    smtpUser: '',
    smtpPassword: '',
    fromAddress: '',
    fromName: '',
  };
}

@Component({
  selector: 'app-inbox-settings',
  standalone: true,
  imports: [FormsModule, RouterLink, ButtonComponent, CardComponent, IconComponent, SkeletonComponent],
  templateUrl: './inbox-settings.component.html',
})
export class InboxSettingsComponent implements OnInit {
  private readonly service = inject(InboxSettingsService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly saving = signal<string | null>(null);
  readonly activeTab = signal<'WhatsApp' | 'Email' | 'Instagram'>('WhatsApp');
  readonly showPasswords = signal<Record<string, boolean>>({});

  readonly forms: Record<string, ChannelForm> = {
    WhatsApp: defaultForm(),
    Email: defaultForm(),
    Instagram: defaultForm(),
  };

  readonly webhookBase = `${API_BASE_URL}/api/webhooks`;

  async ngOnInit(): Promise<void> {
    try {
      const settings = await this.service.getAll();
      for (const s of settings) {
        this.applyDto(s);
      }
    } catch {
      // first time — no rows yet, that's fine
    } finally {
      this.loading.set(false);
    }
  }

  private applyDto(s: InboxSettingDto): void {
    const f = this.forms[s.channel];
    if (!f) return;
    f.isEnabled = s.isEnabled;
    f.accessToken = s.accessToken ?? '';
    f.appSecret = s.appSecret ?? '';
    f.webhookVerifyToken = s.webhookVerifyToken ?? '';
    f.phoneNumberId = s.phoneNumberId ?? '';
    f.pageId = s.pageId ?? '';
    f.smtpHost = s.smtpHost ?? '';
    f.smtpPort = s.smtpPort ?? 587;
    f.smtpUseSsl = s.smtpUseSsl;
    f.smtpUser = s.smtpUser ?? '';
    f.smtpPassword = s.smtpPassword ?? '';
    f.fromAddress = s.fromAddress ?? '';
    f.fromName = s.fromName ?? '';
  }

  async save(channel: string): Promise<void> {
    const f = this.forms[channel];
    if (!f) return;
    this.saving.set(channel);
    try {
      const req: SaveInboxSettingRequest = {
        isEnabled: f.isEnabled,
        accessToken: f.accessToken || undefined,
        appSecret: f.appSecret || undefined,
        webhookVerifyToken: f.webhookVerifyToken || undefined,
        phoneNumberId: f.phoneNumberId || undefined,
        pageId: f.pageId || undefined,
        smtpHost: f.smtpHost || undefined,
        smtpPort: f.smtpPort || undefined,
        smtpUseSsl: f.smtpUseSsl,
        smtpUser: f.smtpUser || undefined,
        smtpPassword: f.smtpPassword || undefined,
        fromAddress: f.fromAddress || undefined,
        fromName: f.fromName || undefined,
      };
      await this.service.save(channel, req);
      this.toast.success(`${channel} settings saved.`);
    } catch {
      this.toast.error(`Could not save ${channel} settings.`);
    } finally {
      this.saving.set(null);
    }
  }

  togglePassword(key: string): void {
    this.showPasswords.update(m => ({ ...m, [key]: !m[key] }));
  }

  copyToClipboard(text: string): void {
    navigator.clipboard.writeText(text).then(() => this.toast.success('Copied!')).catch(() => {});
  }
}
