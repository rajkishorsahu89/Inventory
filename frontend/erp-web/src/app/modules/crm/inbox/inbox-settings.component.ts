import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { CardComponent } from '../../../shared/components/card.component';
import { ToastService } from '../../../core/toast/toast.service';
import { InboxSettingsService, InboxSettingDto, SaveInboxSettingRequest, AssignmentRuleDto } from './inbox-settings.service';
import { ConversationService, AgentDto } from './conversation.service';
import { API_BASE_URL } from '../../../core/api/api.config';

interface ChannelForm {
  isEnabled: boolean;
  // WhatsApp
  phoneNumberId: string;
  wabaId: string;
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
    wabaId: '',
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
  private readonly conversationService = inject(ConversationService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly saving = signal<string | null>(null);
  readonly activeTab = signal<'WhatsApp' | 'Email' | 'Instagram' | 'AutoAssign'>('WhatsApp');
  readonly showPasswords = signal<Record<string, boolean>>({});

  // Auto-assignment
  readonly rules = signal<AssignmentRuleDto[]>([]);
  readonly agents = signal<AgentDto[]>([]);
  readonly loadingRules = signal(false);
  readonly savingRule = signal(false);
  readonly showRuleForm = signal(false);
  readonly editingRule = signal<Partial<AssignmentRuleDto> | null>(null);
  readonly rulePoolSearch = signal('');

  // Dropdown options: 0..n where n = current rule count (allows appending at end)
  readonly priorityOptions = computed(() => {
    const count = this.rules().length;
    return Array.from({ length: count + 1 }, (_, i) => i);
  });

  readonly forms: Record<string, ChannelForm> = {
    WhatsApp: defaultForm(),
    Email: defaultForm(),
    Instagram: defaultForm(),
  };

  readonly webhookBase = `${API_BASE_URL}/api/webhooks`;

  async ngOnInit(): Promise<void> {
    try {
      const settings = await this.service.getAll();
      for (const s of settings) this.applyDto(s);
    } catch { /* first time — no rows */ } finally {
      this.loading.set(false);
    }
    this.loadRules();
  }

  async loadRules(): Promise<void> {
    this.loadingRules.set(true);
    try {
      this.rules.set(await this.service.getRules());
    } catch { /* non-critical */ } finally {
      this.loadingRules.set(false);
    }
  }

  async loadAgents(): Promise<void> {
    if (this.agents().length > 0) return;
    try {
      this.agents.set(await this.conversationService.getAgents());
    } catch { /* non-critical */ }
  }

  openNewRule(): void {
    this.editingRule.set({ channel: null, strategy: 'Direct', priority: this.rules().length, isActive: true, directAgentId: null, directAgentName: null, agentPool: [] });
    this.showRuleForm.set(true);
    this.loadAgents();
  }

  openEditRule(rule: AssignmentRuleDto): void {
    this.editingRule.set({ ...rule, agentPool: [...rule.agentPool] });
    this.showRuleForm.set(true);
    this.loadAgents();
  }

  cancelRuleForm(): void {
    this.showRuleForm.set(false);
    this.editingRule.set(null);
  }

  togglePoolAgent(agent: AgentDto): void {
    const rule = this.editingRule();
    if (!rule) return;
    const pool = rule.agentPool ?? [];
    const exists = pool.some(a => a.agentId === agent.id);
    this.editingRule.set({
      ...rule,
      agentPool: exists
        ? pool.filter(a => a.agentId !== agent.id)
        : [...pool, { agentId: agent.id, agentName: agent.name }],
    });
  }

  async saveRule(): Promise<void> {
    const rule = this.editingRule();
    if (!rule) return;
    if (rule.strategy === 'Direct' && !rule.directAgentId) {
      this.toast.error('Select an agent for direct assignment.'); return;
    }
    if (rule.strategy === 'RoundRobin' && (!rule.agentPool || rule.agentPool.length < 2)) {
      this.toast.error('Add at least 2 agents for round-robin.'); return;
    }
    this.savingRule.set(true);
    try {
      const saved = await this.service.upsertRule({
        id: rule.id,
        channel: rule.channel ?? null,
        strategy: rule.strategy as 'Direct' | 'RoundRobin',
        priority: rule.priority ?? 0,
        isActive: rule.isActive ?? true,
        directAgentId: rule.directAgentId ?? null,
        directAgentName: rule.directAgentName ?? null,
        agentPool: rule.agentPool ?? [],
      });
      this.rules.update(list => {
        const idx = list.findIndex(r => r.id === saved.id);
        return idx >= 0 ? list.map(r => r.id === saved.id ? saved : r) : [...list, saved];
      });
      this.cancelRuleForm();
      this.toast.success('Rule saved.');
    } catch {
      this.toast.error('Could not save rule.');
    } finally {
      this.savingRule.set(false);
    }
  }

  async deleteRule(id: string): Promise<void> {
    try {
      await this.service.deleteRule(id);
      this.rules.update(list => list.filter(r => r.id !== id));
      this.toast.success('Rule deleted.');
    } catch {
      this.toast.error('Could not delete rule.');
    }
  }

  async toggleRuleActive(rule: AssignmentRuleDto): Promise<void> {
    try {
      const saved = await this.service.upsertRule({ ...rule, isActive: !rule.isActive });
      this.rules.update(list => list.map(r => r.id === saved.id ? saved : r));
    } catch {
      this.toast.error('Could not update rule.');
    }
  }

  setDirectAgent(agent: AgentDto): void {
    this.editingRule.update(r => r ? { ...r, directAgentId: agent.id, directAgentName: agent.name } : r);
  }

  private applyDto(s: InboxSettingDto): void {
    const f = this.forms[s.channel];
    if (!f) return;
    f.isEnabled = s.isEnabled;
    f.accessToken = s.accessToken ?? '';
    f.appSecret = s.appSecret ?? '';
    f.webhookVerifyToken = s.webhookVerifyToken ?? '';
    f.phoneNumberId = s.phoneNumberId ?? '';
    f.wabaId = s.wabaId ?? '';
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
        wabaId: f.wabaId || undefined,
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
