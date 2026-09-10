import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { ToastService } from '../../../core/toast/toast.service';
import { BranchService } from './branch.service';

@Component({
  selector: 'app-branch-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent],
  templateUrl: './branch-form.component.html',
})
export class BranchFormComponent {
  private readonly branchService = inject(BranchService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Branches', routerLink: '/hr/branches' }, { label: 'New Branch' }];

  saving = signal(false);
  error = signal('');

  form = { name: '' };

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.branchService.create(this.form);
      this.toast.success(`${this.form.name} added.`);
      await this.router.navigate(['/hr/branches']);
    } catch {
      this.error.set('Could not add this branch — it may already exist.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/hr/branches']);
  }
}
