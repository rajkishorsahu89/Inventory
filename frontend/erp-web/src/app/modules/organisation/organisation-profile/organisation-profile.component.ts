import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { ModalComponent } from '../../../shared/components/modal.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../../shared/components/select.component';
import { SignatureEditorComponent } from '../../../shared/components/signature-editor.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { AuthService } from '../../../core/auth/auth.service';
import { OrgCurrencyService } from '../../../core/organisation/org-currency.service';
import { ToastService } from '../../../core/toast/toast.service';
import { OrganisationProfileService } from './organisation-profile.service';
import { OrganisationSecurityPolicyService } from './organisation-security-policy.service';

// A representative set, not exhaustive — the same "curated dropdown beats free
// text" reasoning as the State dropdown on the employee edit form, since a typo
// here (e.g. "Asia/Kolkatta") would silently fail IANA lookup server-side.
const TIMEZONE_OPTIONS: SelectOption[] = [
  { value: '', label: 'Not set' },
  { value: 'UTC', label: 'UTC' },
  { value: 'Asia/Kolkata', label: 'India (Asia/Kolkata)' },
  { value: 'Asia/Dubai', label: 'UAE (Asia/Dubai)' },
  { value: 'Asia/Singapore', label: 'Singapore (Asia/Singapore)' },
  { value: 'Europe/London', label: 'UK (Europe/London)' },
  { value: 'Europe/Berlin', label: 'Central Europe (Europe/Berlin)' },
  { value: 'America/New_York', label: 'US Eastern (America/New_York)' },
  { value: 'America/Chicago', label: 'US Central (America/Chicago)' },
  { value: 'America/Los_Angeles', label: 'US Pacific (America/Los_Angeles)' },
  { value: 'Australia/Sydney', label: 'Australia Eastern (Australia/Sydney)' },
];

const LOCALE_OPTIONS: SelectOption[] = [
  { value: '', label: 'Not set' },
  { value: 'en-IN', label: 'English (India)' },
  { value: 'en-US', label: 'English (United States)' },
  { value: 'en-GB', label: 'English (United Kingdom)' },
  { value: 'en-AU', label: 'English (Australia)' },
];

const CURRENCY_OPTIONS: SelectOption[] = [
  { value: '', label: 'Not set' },
  // Major / most-used
  { value: 'USD', label: 'USD — US Dollar ($)' },
  { value: 'EUR', label: 'EUR — Euro (€)' },
  { value: 'GBP', label: 'GBP — British Pound (£)' },
  { value: 'INR', label: 'INR — Indian Rupee (₹)' },
  { value: 'JPY', label: 'JPY — Japanese Yen (¥)' },
  { value: 'CNY', label: 'CNY — Chinese Yuan (¥)' },
  { value: 'AUD', label: 'AUD — Australian Dollar (A$)' },
  { value: 'CAD', label: 'CAD — Canadian Dollar (C$)' },
  { value: 'CHF', label: 'CHF — Swiss Franc (CHF)' },
  { value: 'HKD', label: 'HKD — Hong Kong Dollar (HK$)' },
  { value: 'SGD', label: 'SGD — Singapore Dollar (S$)' },
  { value: 'NZD', label: 'NZD — New Zealand Dollar (NZ$)' },
  // Asia-Pacific
  { value: 'AED', label: 'AED — UAE Dirham (د.إ)' },
  { value: 'SAR', label: 'SAR — Saudi Riyal (﷼)' },
  { value: 'QAR', label: 'QAR — Qatari Riyal (ر.ق)' },
  { value: 'KWD', label: 'KWD — Kuwaiti Dinar (KD)' },
  { value: 'BHD', label: 'BHD — Bahraini Dinar (BD)' },
  { value: 'OMR', label: 'OMR — Omani Rial (﷼)' },
  { value: 'MYR', label: 'MYR — Malaysian Ringgit (RM)' },
  { value: 'IDR', label: 'IDR — Indonesian Rupiah (Rp)' },
  { value: 'THB', label: 'THB — Thai Baht (฿)' },
  { value: 'PHP', label: 'PHP — Philippine Peso (₱)' },
  { value: 'VND', label: 'VND — Vietnamese Dong (₫)' },
  { value: 'KRW', label: 'KRW — South Korean Won (₩)' },
  { value: 'TWD', label: 'TWD — Taiwan Dollar (NT$)' },
  { value: 'PKR', label: 'PKR — Pakistani Rupee (₨)' },
  { value: 'BDT', label: 'BDT — Bangladeshi Taka (৳)' },
  { value: 'LKR', label: 'LKR — Sri Lankan Rupee (Rs)' },
  { value: 'NPR', label: 'NPR — Nepalese Rupee (Rs)' },
  { value: 'MMK', label: 'MMK — Myanmar Kyat (K)' },
  { value: 'KHR', label: 'KHR — Cambodian Riel (៛)' },
  // Europe
  { value: 'SEK', label: 'SEK — Swedish Krona (kr)' },
  { value: 'NOK', label: 'NOK — Norwegian Krone (kr)' },
  { value: 'DKK', label: 'DKK — Danish Krone (kr)' },
  { value: 'PLN', label: 'PLN — Polish Złoty (zł)' },
  { value: 'CZK', label: 'CZK — Czech Koruna (Kč)' },
  { value: 'HUF', label: 'HUF — Hungarian Forint (Ft)' },
  { value: 'RON', label: 'RON — Romanian Leu (lei)' },
  { value: 'BGN', label: 'BGN — Bulgarian Lev (лв)' },
  { value: 'HRK', label: 'HRK — Croatian Kuna (kn)' },
  { value: 'RUB', label: 'RUB — Russian Ruble (₽)' },
  { value: 'UAH', label: 'UAH — Ukrainian Hryvnia (₴)' },
  { value: 'TRY', label: 'TRY — Turkish Lira (₺)' },
  // Americas
  { value: 'MXN', label: 'MXN — Mexican Peso (MX$)' },
  { value: 'BRL', label: 'BRL — Brazilian Real (R$)' },
  { value: 'ARS', label: 'ARS — Argentine Peso ($)' },
  { value: 'CLP', label: 'CLP — Chilean Peso ($)' },
  { value: 'COP', label: 'COP — Colombian Peso ($)' },
  { value: 'PEN', label: 'PEN — Peruvian Sol (S/)' },
  // Africa
  { value: 'ZAR', label: 'ZAR — South African Rand (R)' },
  { value: 'NGN', label: 'NGN — Nigerian Naira (₦)' },
  { value: 'KES', label: 'KES — Kenyan Shilling (KSh)' },
  { value: 'GHS', label: 'GHS — Ghanaian Cedi (₵)' },
  { value: 'EGP', label: 'EGP — Egyptian Pound (£)' },
  { value: 'MAD', label: 'MAD — Moroccan Dirham (MAD)' },
  { value: 'ETB', label: 'ETB — Ethiopian Birr (Br)' },
  { value: 'TZS', label: 'TZS — Tanzanian Shilling (TSh)' },
];

@Component({
  selector: 'app-organisation-profile',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, ModalComponent, PageHeaderComponent, SelectComponent, SignatureEditorComponent, SkeletonComponent],
  templateUrl: './organisation-profile.component.html',
  styles: [`.checker{background-image:linear-gradient(45deg,#e5e7eb 25%,transparent 25%),linear-gradient(-45deg,#e5e7eb 25%,transparent 25%),linear-gradient(45deg,transparent 75%,#e5e7eb 75%),linear-gradient(-45deg,transparent 75%,#e5e7eb 75%);background-size:14px 14px;background-position:0 0,0 7px,7px -7px,-7px 0px}`],
})
export class OrganisationProfileComponent implements OnInit {
  private readonly organisationProfileService = inject(OrganisationProfileService);
  private readonly securityPolicyService = inject(OrganisationSecurityPolicyService);
  private readonly auth = inject(AuthService);
  private readonly orgCurrency = inject(OrgCurrencyService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Organization' }];
  readonly timezoneOptions = TIMEZONE_OPTIONS;
  readonly localeOptions = LOCALE_OPTIONS;
  readonly currencyOptions = CURRENCY_OPTIONS;

  loading = signal(true);
  saving = signal(false);
  editing = signal(false);
  uploadingLogo = signal(false);
  logoRawUrl = signal<string | null>(null);
  logoEditing = signal(false);
  form = { name: '', logoUrl: '', timezone: '', locale: '', currency: '', phone: '', email: '', website: '' };
  private snapshot = { ...this.form };

  startEdit() { this.snapshot = { ...this.form }; this.editing.set(true); }
  cancelEdit() { this.form = { ...this.snapshot }; this.editing.set(false); }
  removeLogo() { this.form.logoUrl = ''; }

  pickLogoFile(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => {
      this.logoRawUrl.set(reader.result as string);
      this.logoEditing.set(true);
    };
    reader.readAsDataURL(file);
    input.value = '';
  }

  async onLogoApplied(dataUrl: string): Promise<void> {
    this.logoEditing.set(false);
    this.logoRawUrl.set(null);
    this.uploadingLogo.set(true);
    try {
      const res = await fetch(dataUrl);
      const blob = await res.blob();
      const file = new File([blob], 'logo.png', { type: 'image/png' });
      const { logoUrl } = await this.organisationProfileService.uploadLogo(file);
      this.form.logoUrl = logoUrl;
      this.toast.success('Logo uploaded.');
    } catch {
      this.toast.error('Could not upload the logo — please try again.');
    } finally {
      this.uploadingLogo.set(false);
    }
  }

  securityPolicyLoading = signal(true);
  requireMfaForAllUsers = signal(false);
  savingSecurityPolicy = signal(false);

  ipAllowlist = signal<string>('');
  ipAllowlistEditing = signal(false);
  ipAllowlistDraft = signal<string>('');
  savingIpAllowlist = signal(false);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const profile = await this.organisationProfileService.get();
      this.form = {
        name: profile.name,
        logoUrl: profile.logoUrl ?? '',
        timezone: profile.timezone ?? '',
        locale: profile.locale ?? '',
        currency: profile.currency ?? '',
        phone: profile.phone ?? '',
        email: profile.email ?? '',
        website: profile.website ?? '',
      };
    } finally {
      this.loading.set(false);
    }

    try {
      const policy = await this.securityPolicyService.get();
      this.requireMfaForAllUsers.set(policy.requireMfaForAllUsers);
      this.ipAllowlist.set(policy.ipAllowlist ?? '');
    } finally {
      this.securityPolicyLoading.set(false);
    }
  }

  startEditIpAllowlist(): void {
    this.ipAllowlistDraft.set(this.ipAllowlist());
    this.ipAllowlistEditing.set(true);
  }

  cancelEditIpAllowlist(): void {
    this.ipAllowlistEditing.set(false);
  }

  async saveIpAllowlist(): Promise<void> {
    this.savingIpAllowlist.set(true);
    try {
      const val = this.ipAllowlistDraft().trim() || null;
      await this.securityPolicyService.setIpAllowlist(val);
      this.ipAllowlist.set(val ?? '');
      this.ipAllowlistEditing.set(false);
      this.toast.success('IP allowlist saved.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not save the IP allowlist.');
    } finally {
      this.savingIpAllowlist.set(false);
    }
  }

  async toggleMfaRequirement(): Promise<void> {
    const next = !this.requireMfaForAllUsers();
    this.savingSecurityPolicy.set(true);
    try {
      await this.securityPolicyService.setMfaRequirement(next);
      this.requireMfaForAllUsers.set(next);
      this.toast.success(next ? 'Two-factor authentication is now required for all users.' : 'Two-factor authentication is no longer required.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not update the security policy.');
    } finally {
      this.savingSecurityPolicy.set(false);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') return err.error.error;
    return null;
  }

  async save(): Promise<void> {
    if (!this.form.name.trim()) return;

    this.saving.set(true);
    try {
      await this.organisationProfileService.update({
        name: this.form.name.trim(),
        logoUrl: this.form.logoUrl.trim() || null,
        timezone: this.form.timezone || null,
        locale: this.form.locale || null,
        currency: this.form.currency || null,
        phone: this.form.phone.trim() || null,
        email: this.form.email.trim() || null,
        website: this.form.website.trim() || null,
      });
      this.auth.setOrganisationName(this.form.name.trim());
      this.orgCurrency.set(this.form.currency);
      this.snapshot = { ...this.form };
      this.editing.set(false);
      this.toast.success('Organisation profile saved.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not save the organisation profile.');
    } finally {
      this.saving.set(false);
    }
  }
}
