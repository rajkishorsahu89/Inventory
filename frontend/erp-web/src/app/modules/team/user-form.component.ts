import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { InputComponent } from '../../shared/components/input.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SelectComponent, SelectOption } from '../../shared/components/select.component';
import { ToastService } from '../../core/toast/toast.service';
import { UsersService } from './users.service';

const ROLE_OPTIONS: SelectOption[] = [
  { value: 'Employee', label: 'Employee — self service only' },
  { value: 'Admin', label: 'Admin — full access' },
];

@Component({
  selector: 'app-user-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent, SelectComponent],
  templateUrl: './user-form.component.html',
})
export class UserFormComponent {
  private readonly usersService = inject(UsersService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Team', routerLink: '/team/users' }, { label: 'Invite User' }];
  readonly roleOptions = ROLE_OPTIONS;

  saving = signal(false);
  error = signal('');

  form = { email: '', firstName: '', lastName: '', password: '', role: 'Employee' };

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.usersService.invite(this.form);
      this.toast.success(`Invited ${this.form.firstName} ${this.form.lastName} as ${this.form.role}.`);
      await this.router.navigate(['/team/users']);
    } catch {
      this.error.set('Could not invite this user — the email may already be in use, or the password is too short.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/team/users']);
  }
}
