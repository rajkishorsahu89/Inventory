import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { SelectComponent } from '../../../shared/components/select.component';
import { ToastService } from '../../../core/toast/toast.service';
import { AssetService } from './asset.service';

export const ASSET_CATEGORY_OPTIONS = [
  { value: 'Laptop', label: 'Laptop' },
  { value: 'Mobile', label: 'Mobile' },
  { value: 'SimCard', label: 'SIM card' },
  { value: 'IdCard', label: 'ID card' },
  { value: 'Monitor', label: 'Monitor' },
  { value: 'Other', label: 'Other' },
];

export const ASSET_CONDITION_OPTIONS = [
  { value: 'New', label: 'New' },
  { value: 'Good', label: 'Good' },
  { value: 'Fair', label: 'Fair' },
  { value: 'Damaged', label: 'Damaged' },
];

@Component({
  selector: 'app-asset-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './asset-form.component.html',
})
export class AssetFormComponent {
  private readonly assetService = inject(AssetService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Assets', routerLink: '/hr/assets' }, { label: 'New Asset' }];
  readonly categoryOptions = ASSET_CATEGORY_OPTIONS;
  readonly conditionOptions = ASSET_CONDITION_OPTIONS;

  saving = signal(false);
  error = signal('');

  form = { assetTag: '', name: '', category: 'Laptop', serialNumber: '', condition: 'New' };

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.assetService.create({
        assetTag: this.form.assetTag.trim(),
        name: this.form.name.trim(),
        category: this.form.category,
        serialNumber: this.form.serialNumber.trim() || null,
        condition: this.form.condition,
      });
      this.toast.success(`${this.form.name} added.`);
      await this.router.navigate(['/hr/assets']);
    } catch {
      this.error.set('Could not add this asset — the asset tag may already be in use.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/hr/assets']);
  }
}
