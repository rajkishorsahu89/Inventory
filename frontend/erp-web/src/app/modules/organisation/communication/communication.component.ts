import { Component, ElementRef, ViewChild, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../../shared/components/badge.component';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { TextareaComponent } from '../../../shared/components/textarea.component';
import { ToastService } from '../../../core/toast/toast.service';
import { EmailService, SavedEmailTemplate, EmailAccount } from '../email/email.service';

export type TemplateCategory = 'SalesOrder' | 'PurchaseOrder' | 'Quotation' | 'LeadAssignment' | 'General';

const CATEGORY_VARS: Record<TemplateCategory, string[]> = {
  SalesOrder:     ['{{CustomerName}}', '{{OrderId}}', '{{OrderValue}}', '{{OrderDate}}', '{{CompanyName}}'],
  PurchaseOrder:  ['{{VendorName}}', '{{OrderId}}', '{{OrderValue}}', '{{OrderDate}}', '{{CompanyName}}'],
  Quotation:      ['{{CustomerName}}', '{{QuotationId}}', '{{TotalValue}}', '{{ValidUntil}}', '{{CompanyName}}'],
  LeadAssignment: ['{{LeadName}}', '{{AssigneeName}}', '{{LeadSource}}', '{{CompanyName}}'],
  General:        ['{{RecipientName}}', '{{CompanyName}}'],
};

const CATEGORY_DEFAULTS: Record<TemplateCategory, { subject: string; body: string }> = {
  SalesOrder: {
    subject: 'Your order {{OrderId}} is confirmed — {{CompanyName}}',
    body: `Hi {{CustomerName}},

Thank you for your order. Here is a summary:

  Order ID    : {{OrderId}}
  Order Date  : {{OrderDate}}
  Order Value : {{OrderValue}}

We will keep you updated on the next steps.

Regards,
{{CompanyName}}`,
  },
  PurchaseOrder: {
    subject: 'Purchase Order {{OrderId}} — {{CompanyName}}',
    body: `Dear {{VendorName}},

Please find below the details of our purchase order:

  Order ID    : {{OrderId}}
  Order Date  : {{OrderDate}}
  Order Value : {{OrderValue}}

Kindly confirm receipt of this order.

Regards,
{{CompanyName}}`,
  },
  Quotation: {
    subject: 'Quotation {{QuotationId}} from {{CompanyName}}',
    body: `Hi {{CustomerName}},

Please find your quotation details below:

  Quotation ID : {{QuotationId}}
  Total Value  : {{TotalValue}}
  Valid Until  : {{ValidUntil}}

Feel free to reach out with any questions.

Regards,
{{CompanyName}}`,
  },
  LeadAssignment: {
    subject: 'New lead assigned to you — {{LeadName}}',
    body: `Hi {{AssigneeName}},

A new lead has been assigned to you:

  Lead Name   : {{LeadName}}
  Lead Source : {{LeadSource}}

Log in to review and take action.

Regards,
{{CompanyName}}`,
  },
  General: {
    subject: '',
    body: `Hi {{RecipientName}},



Regards,
{{CompanyName}}`,
  },
};

@Component({
  selector: 'app-communication',
  standalone: true,
  imports: [
    FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, InputComponent, ModalComponent, PageHeaderComponent,
    SelectComponent, StatCardComponent, TextareaComponent,
  ],
  templateUrl: './communication.component.html',
})
export class CommunicationComponent {
  private readonly toast = inject(ToastService);
  private readonly emailService = inject(EmailService);

  readonly breadcrumbs = [
    { label: 'Organisation', routerLink: '/organisation/users' },
    { label: 'Communication' },
  ];

  activeTab = signal<'templates' | 'settings'>('templates');
  loading = signal(true);

  // ── Templates ──────────────────────────────────────────────────────────
  templates = signal<SavedEmailTemplate[]>([]);

  editingTemplate = signal<SavedEmailTemplate | null>(null);
  isNewTemplate = signal(false);
  saving = signal(false);
  confirmDeleteId = signal<string | null>(null);

  editForm: { name: string; category: TemplateCategory; subject: string; body: string } = {
    name: '', category: 'General', subject: '', body: '',
  };

  @ViewChild('bodyTextareaEl') bodyTextareaEl?: ElementRef<HTMLTextAreaElement>;

  readonly categoryVars = computed(() => CATEGORY_VARS[this.editForm.category] ?? []);

  readonly categoryOptions: SelectOption[] = [
    { value: 'SalesOrder',     label: 'Sales Order' },
    { value: 'PurchaseOrder',  label: 'Purchase Order' },
    { value: 'Quotation',      label: 'Quotation' },
    { value: 'LeadAssignment', label: 'Lead Assignment' },
    { value: 'General',        label: 'General' },
  ];

  categoryBadgeTone(cat: string): BadgeTone {
    const map: Record<string, BadgeTone> = {
      SalesOrder:     'success',
      PurchaseOrder:  'neutral',
      Quotation:      'warning',
      LeadAssignment: 'primary',
      General:        'neutral',
    };
    return map[cat] ?? 'neutral';
  }

  async ngOnInit(): Promise<void> {
    await Promise.all([this.loadTemplates(), this.loadAccount()]);
    this.loading.set(false);
  }

  private async loadTemplates(): Promise<void> {
    try {
      const list = await this.emailService.getSavedTemplates();
      this.templates.set(list);
    } catch {
      this.toast.error('Failed to load templates.');
    }
  }

  openNew(): void {
    this.editForm = { name: '', category: 'General', subject: '', body: '' };
    this.applyDefaults('General');
    this.isNewTemplate.set(true);
    this.editingTemplate.set({ id: '', name: '', category: 'General', subject: '', body: '', updatedAt: '' });
  }

  onCategoryChange(cat: TemplateCategory): void {
    if (!this.isNewTemplate()) return;
    this.applyDefaults(cat);
  }

  private applyDefaults(cat: TemplateCategory): void {
    const def = CATEGORY_DEFAULTS[cat];
    this.editForm.subject = def.subject;
    this.editForm.body    = def.body;
  }

  openEdit(tpl: SavedEmailTemplate): void {
    this.editForm = {
      name: tpl.name,
      category: (tpl.category as TemplateCategory) || 'General',
      subject: tpl.subject,
      body: tpl.body,
    };
    this.isNewTemplate.set(false);
    this.editingTemplate.set(tpl);
  }

  closeEdit(): void {
    this.editingTemplate.set(null);
  }

  async saveTemplate(): Promise<void> {
    if (!this.editForm.name.trim() || !this.editForm.subject.trim() || !this.editForm.body.trim()) return;

    this.saving.set(true);
    try {
      if (this.isNewTemplate()) {
        await this.emailService.createSavedTemplate(
          this.editForm.name.trim(),
          this.editForm.category,
          this.editForm.subject.trim(),
          this.editForm.body.trim(),
        );
        this.toast.success('Template created.');
      } else {
        await this.emailService.updateSavedTemplate(
          this.editingTemplate()!.id,
          this.editForm.name.trim(),
          this.editForm.category,
          this.editForm.subject.trim(),
          this.editForm.body.trim(),
        );
        this.toast.success('Template saved.');
      }
      await this.loadTemplates();
      this.closeEdit();
    } catch {
      this.toast.error('Failed to save template.');
    } finally {
      this.saving.set(false);
    }
  }

  confirmDelete(id: string): void {
    this.confirmDeleteId.set(id);
  }

  async deleteTemplate(): Promise<void> {
    const id = this.confirmDeleteId();
    if (!id) return;
    try {
      await this.emailService.deleteSavedTemplate(id);
      this.templates.update((list) => list.filter((t) => t.id !== id));
      this.toast.success('Template deleted.');
    } catch {
      this.toast.error('Failed to delete template.');
    } finally {
      this.confirmDeleteId.set(null);
    }
  }

  insertVar(v: string): void {
    const ta = this.bodyTextareaEl?.nativeElement;
    if (!ta) {
      this.editForm.body += v;
      return;
    }
    const start = ta.selectionStart ?? ta.value.length;
    const end   = ta.selectionEnd   ?? ta.value.length;
    const before = ta.value.slice(0, start);
    const after  = ta.value.slice(end);
    this.editForm.body = before + v + after;
    setTimeout(() => {
      ta.selectionStart = ta.selectionEnd = start + v.length;
      ta.focus();
    });
  }

  highlightVars(text: string): string {
    return text
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/(\{\{[^}]+\}\})/g, '<span class="text-primary font-semibold">$1</span>');
  }

  // ── Settings ───────────────────────────────────────────────────────────
  accountId = signal<string | null>(null);
  hasAccount = signal(false);

  accountForm = {
    name: '',
    fromDisplayName: '',
    domain: '',
    service: 'smtp',
    enableOutgoing: true,
    enableIncoming: false,
  };

  readonly serviceOptions: SelectOption[] = [
    { value: 'smtp',  label: 'SMTP' },
    { value: 'azure', label: 'Azure Communication Services' },
    { value: 'ses',   label: 'Amazon SES' },
  ];

  savingAccount = signal(false);

  private async loadAccount(): Promise<void> {
    try {
      const accounts = await this.emailService.getAccounts();
      const def = accounts.find((a) => a.isDefaultOutgoing) ?? accounts[0];
      if (def) {
        this.accountId.set(def.id);
        this.hasAccount.set(true);
        this.accountForm = {
          name: def.name,
          fromDisplayName: def.fromDisplayName,
          domain: def.domain ?? '',
          service: def.service ?? 'smtp',
          enableOutgoing: def.enableOutgoing,
          enableIncoming: def.enableIncoming,
        };
      }
    } catch {
      this.toast.error('Failed to load account settings.');
    }
  }

  async saveAccount(): Promise<void> {
    this.savingAccount.set(true);
    try {
      const req = {
        name: this.accountForm.name.trim() || 'Default',
        fromDisplayName: this.accountForm.fromDisplayName.trim() || this.accountForm.name.trim() || 'Default',
        service: this.accountForm.service || null,
        domain: this.accountForm.domain.trim() || null,
        enableIncoming: this.accountForm.enableIncoming,
        enableOutgoing: this.accountForm.enableOutgoing,
      };

      const id = this.accountId();
      if (id) {
        await this.emailService.updateAccount(id, req);
      } else {
        const newId = await this.emailService.createAccount(req);
        this.accountId.set(newId);
        this.hasAccount.set(true);
      }
      this.toast.success('Settings saved.');
    } catch {
      this.toast.error('Failed to save settings.');
    } finally {
      this.savingAccount.set(false);
    }
  }
}
