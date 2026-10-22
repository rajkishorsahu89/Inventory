import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { TextareaComponent } from '../../../shared/components/textarea.component';
import { ToastService } from '../../../core/toast/toast.service';
import { ComplianceProfileService } from './compliance-profile.service';

@Component({
  selector: 'app-compliance-profile',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, IconComponent, InputComponent, PageHeaderComponent, SkeletonComponent, TextareaComponent],
  templateUrl: './compliance-profile.component.html',
})
export class ComplianceProfileComponent implements OnInit {
  private readonly complianceProfileService = inject(ComplianceProfileService);
  private readonly toast = inject(ToastService);

  readonly breadcrumbs = [{ label: 'Organization' }];

  loading = signal(true);
  saving = signal(false);
  editing = signal(false);
  logoUrl = signal<string | null>(null);
  uploadingLogo = signal(false);
  deletingLogo = signal(false);

  form = {
    pan: '',
    tan: '',
    cin: '',
    gstin: '',
    pfEstablishmentCode: '',
    esiEmployerCode: '',
    authorizedSignatory: '',
    authorizedSignatoryDesignation: '',
    registeredAddress: '',
    defaultGstPct: null as number | null,
  };

  private snapshot = { ...this.form };

  startEdit() { this.snapshot = { ...this.form }; this.editing.set(true); }
  cancelEdit() { this.form = { ...this.snapshot }; this.editing.set(false); }

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      const profile = await this.complianceProfileService.get();
      this.logoUrl.set(profile.logoUrl);
      this.form = {
        pan: profile.pan ?? '',
        tan: profile.tan ?? '',
        cin: profile.cin ?? '',
        gstin: profile.gstin ?? '',
        pfEstablishmentCode: profile.pfEstablishmentCode ?? '',
        esiEmployerCode: profile.esiEmployerCode ?? '',
        authorizedSignatory: profile.authorizedSignatory ?? '',
        authorizedSignatoryDesignation: profile.authorizedSignatoryDesignation ?? '',
        registeredAddress: profile.registeredAddress ?? '',
        defaultGstPct: profile.defaultGstPct ?? null,
      };
    } finally {
      this.loading.set(false);
    }
  }

  async onLogoSelected(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    input.value = '';

    this.uploadingLogo.set(true);
    try {
      const result = await this.complianceProfileService.uploadLogo(file);
      this.logoUrl.set(result.logoUrl);
      this.toast.success('Logo uploaded.');
    } catch {
      this.toast.error('Could not upload logo — use a PNG or JPEG under 2 MB.');
    } finally {
      this.uploadingLogo.set(false);
    }
  }

  async deleteLogo(): Promise<void> {
    this.deletingLogo.set(true);
    try {
      await this.complianceProfileService.deleteLogo();
      this.logoUrl.set(null);
      this.toast.success('Logo removed.');
    } catch {
      this.toast.error('Could not remove the logo.');
    } finally {
      this.deletingLogo.set(false);
    }
  }

  private extractErrorMessage(err: unknown): string | null {
    if (err instanceof HttpErrorResponse && typeof err.error?.error === 'string') return err.error.error;
    return null;
  }

  async save(): Promise<void> {
    this.saving.set(true);
    try {
      await this.complianceProfileService.update({
        pan: this.form.pan.trim() || null,
        tan: this.form.tan.trim() || null,
        cin: this.form.cin.trim() || null,
        gstin: this.form.gstin.trim() || null,
        pfEstablishmentCode: this.form.pfEstablishmentCode.trim() || null,
        esiEmployerCode: this.form.esiEmployerCode.trim() || null,
        authorizedSignatory: this.form.authorizedSignatory.trim() || null,
        authorizedSignatoryDesignation: this.form.authorizedSignatoryDesignation.trim() || null,
        registeredAddress: this.form.registeredAddress.trim() || null,
        defaultGstPct: this.form.defaultGstPct,
      });
      this.snapshot = { ...this.form };
      this.editing.set(false);
      this.toast.success('Compliance profile saved.');
    } catch (err) {
      this.toast.error(this.extractErrorMessage(err) ?? 'Could not save the compliance profile.');
    } finally {
      this.saving.set(false);
    }
  }
}
