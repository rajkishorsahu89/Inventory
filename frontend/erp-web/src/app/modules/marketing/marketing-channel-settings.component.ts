import { Component, inject, signal, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { InboxSettingsService, InboxSettingDto, SaveInboxSettingRequest } from '../crm/inbox/inbox-settings.service';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';

type Channel = 'WhatsApp' | 'Instagram' | 'Facebook' | 'Email';

const CHANNEL_META: Record<Channel, { icon: string; label: string; color: string; desc: string }> = {
  WhatsApp: { icon: 'chat-bubble-left-right', label: 'WhatsApp', color: 'bg-green-500', desc: 'Send & receive messages via WhatsApp Business API (Meta).' },
  Instagram: { icon: 'photo', label: 'Instagram', color: 'bg-pink-500', desc: 'Respond to Instagram DMs and Story mentions.' },
  Facebook: { icon: 'users', label: 'Facebook', color: 'bg-indigo-600', desc: 'Connect your Facebook Page to respond to messages and comments.' },
  Email: { icon: 'mail', label: 'Email (SMTP)', color: 'bg-blue-500', desc: 'Send email campaigns via your own SMTP server.' },
};

@Component({
  selector: 'app-marketing-channel-settings',
  standalone: true,
  imports: [FormsModule, BadgeComponent, ButtonComponent, IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent],
  template: `
    <div class="space-y-6">
      <app-page-header title="Channel Settings" subtitle="Configure the marketing channels used for campaigns and broadcasts." />

      @if (loading()) {
        <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (_ of [1,2,3,4]; track $index) { <app-skeleton height="140px" /> }
        </div>
      } @else {
        <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (ch of channels; track ch) {
            <div class="flex flex-col gap-4 rounded-[6px] border border-border bg-surface p-5 shadow-[var(--shadow-xs)]">
              <div class="flex items-center gap-3">
                <div class="flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-full" [class]="meta(ch).color">
                  <app-icon [name]="$any(meta(ch).icon)" [size]="5" class="text-white" />
                </div>
                <div class="min-w-0 flex-1">
                  <p class="text-[13px] font-semibold text-fg">{{ meta(ch).label }}</p>
                  <p class="mt-0.5 text-[11px] leading-snug text-fg-muted">{{ meta(ch).desc }}</p>
                </div>
              </div>

              <div class="flex items-center justify-between">
                <app-badge [tone]="settingFor(ch)?.isEnabled ? 'success' : 'neutral'">
                  {{ settingFor(ch)?.isEnabled ? 'Connected' : 'Not configured' }}
                </app-badge>
                <app-button variant="secondary" size="sm" (click)="openEdit(ch)">
                  {{ settingFor(ch) ? 'Edit' : 'Configure' }}
                </app-button>
              </div>

              @if (ch === 'WhatsApp' && settingFor(ch)?.isEnabled) {
                <div class="space-y-0.5 border-t border-border pt-3 text-[11px] text-fg-muted">
                  @if (settingFor(ch)?.phoneNumberId) {
                    <p><span class="text-fg-muted/60">Phone ID:</span> {{ settingFor(ch)?.phoneNumberId }}</p>
                  }
                  @if (settingFor(ch)?.wabaId) {
                    <p><span class="text-fg-muted/60">WABA:</span> {{ settingFor(ch)?.wabaId }}</p>
                  }
                </div>
              }
              @if ((ch === 'Instagram' || ch === 'Facebook') && settingFor(ch)?.isEnabled) {
                <div class="space-y-0.5 border-t border-border pt-3 text-[11px] text-fg-muted">
                  @if (settingFor(ch)?.pageId) {
                    <p><span class="text-fg-muted/60">Page ID:</span> {{ settingFor(ch)?.pageId }}</p>
                  }
                </div>
              }
              @if (ch === 'Email' && settingFor(ch)?.isEnabled) {
                <div class="space-y-0.5 border-t border-border pt-3 text-[11px] text-fg-muted">
                  @if (settingFor(ch)?.smtpHost) {
                    <p><span class="text-fg-muted/60">Host:</span> {{ settingFor(ch)?.smtpHost }}:{{ settingFor(ch)?.smtpPort }}</p>
                  }
                  @if (settingFor(ch)?.fromAddress) {
                    <p><span class="text-fg-muted/60">From:</span> {{ settingFor(ch)?.fromAddress }}</p>
                  }
                </div>
              }
            </div>
          }
        </div>
      }

      <!-- Configure Modal -->
      @if (editingChannel()) {
        <app-modal [title]="'Configure ' + meta(editingChannel()!).label" (close)="closeModal()">
          <div class="max-h-[70vh] space-y-4 overflow-y-auto">
            <label class="flex cursor-pointer items-center gap-3">
              <input type="checkbox" class="h-4 w-4 accent-primary" [(ngModel)]="form.isEnabled" />
              <span class="text-[13px] font-medium text-fg">Enable this channel</span>
            </label>

            @if (editingChannel() === 'WhatsApp' || editingChannel() === 'Instagram' || editingChannel() === 'Facebook') {
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Access Token</label>
                <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.accessToken" placeholder="Meta Page Access Token" />
              </div>
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">App Secret</label>
                <input type="password" class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.appSecret" placeholder="Meta App Secret (for webhook HMAC)" />
              </div>
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Webhook Verify Token</label>
                <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.webhookVerifyToken" placeholder="Custom verification token" />
              </div>
            }

            @if (editingChannel() === 'WhatsApp') {
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Phone Number ID</label>
                <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.phoneNumberId" placeholder="WhatsApp Business phone number ID" />
              </div>
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">WABA ID</label>
                <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.wabaId" placeholder="WhatsApp Business Account ID" />
              </div>
            }
            @if (editingChannel() === 'Instagram') {
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Page ID</label>
                <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.pageId" placeholder="Facebook Page ID connected to Instagram" />
              </div>
            }
            @if (editingChannel() === 'Facebook') {
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">Page ID</label>
                <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.pageId" placeholder="Facebook Page ID" />
              </div>
            }

            @if (editingChannel() === 'Email') {
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">SMTP Host</label>
                <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.smtpHost" placeholder="smtp.example.com" />
              </div>
              <div class="flex gap-3">
                <div class="flex-1">
                  <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">SMTP Port</label>
                  <input type="number" class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                         [(ngModel)]="form.smtpPort" placeholder="587" />
                </div>
                <div class="flex items-end pb-1">
                  <label class="flex cursor-pointer items-center gap-2 text-[13px] text-fg">
                    <input type="checkbox" class="h-4 w-4 accent-primary" [(ngModel)]="form.smtpUseSsl" />
                    Use SSL
                  </label>
                </div>
              </div>
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">SMTP User</label>
                <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.smtpUser" placeholder="user@example.com" />
              </div>
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">SMTP Password</label>
                <input type="password" class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.smtpPassword" />
              </div>
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">From Address</label>
                <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.fromAddress" placeholder="noreply@yourcompany.com" />
              </div>
              <div>
                <label class="mb-1 block text-[11px] font-semibold uppercase tracking-[.7px] text-fg-muted">From Name</label>
                <input class="w-full rounded-[5px] border border-border bg-surface-hover px-3 py-1.5 text-[13px] text-fg focus:border-primary focus:outline-none focus:ring-4 focus:ring-primary/10"
                       [(ngModel)]="form.fromName" placeholder="Your Company" />
              </div>
            }

            @if (saveError()) {
              <p class="rounded-[5px] border border-red-200 bg-red-50 px-3 py-2 text-[12px] text-red-600 dark:border-red-800 dark:bg-red-900/20 dark:text-red-400">{{ saveError() }}</p>
            }

            <div class="flex justify-end gap-2 pt-2">
              <app-button variant="secondary" (click)="closeModal()">Cancel</app-button>
              <app-button [loading]="saving()" (click)="save()">Save</app-button>
            </div>
          </div>
        </app-modal>
      }
    </div>
  `,
})
export class MarketingChannelSettingsComponent implements OnInit {
  private readonly settingsSvc = inject(InboxSettingsService);

  settings = signal<InboxSettingDto[]>([]);
  loading = signal(true);
  editingChannel = signal<Channel | null>(null);
  saving = signal(false);
  saveError = signal('');

  readonly channels: Channel[] = ['WhatsApp', 'Instagram', 'Facebook', 'Email'];

  form: SaveInboxSettingRequest = { isEnabled: false, smtpUseSsl: false };

  async ngOnInit() {
    this.settings.set(await this.settingsSvc.getAll());
    this.loading.set(false);
  }

  meta(ch: Channel) {
    return CHANNEL_META[ch];
  }

  settingFor(ch: Channel): InboxSettingDto | undefined {
    return this.settings().find((s) => s.channel === ch);
  }

  openEdit(ch: Channel) {
    const existing = this.settingFor(ch);
    this.form = existing
      ? { ...existing }
      : { isEnabled: false, smtpUseSsl: false };
    this.saveError.set('');
    this.editingChannel.set(ch);
  }

  closeModal() {
    this.editingChannel.set(null);
  }

  async save() {
    const ch = this.editingChannel();
    if (!ch) return;
    this.saving.set(true);
    this.saveError.set('');
    try {
      await this.settingsSvc.save(ch, this.form);
      this.settings.set(await this.settingsSvc.getAll());
      this.closeModal();
    } catch (e: any) {
      this.saveError.set(e?.error?.detail ?? e?.message ?? 'Failed to save settings.');
    } finally {
      this.saving.set(false);
    }
  }
}
