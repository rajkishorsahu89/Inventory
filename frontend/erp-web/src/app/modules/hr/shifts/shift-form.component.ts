import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { ToastService } from '../../../core/toast/toast.service';
import { ShiftService } from './shift.service';

@Component({
  selector: 'app-shift-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent],
  templateUrl: './shift-form.component.html',
})
export class ShiftFormComponent {
  private readonly shiftService = inject(ShiftService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Shifts', routerLink: '/hr/shifts' }, { label: 'New Shift' }];

  saving = signal(false);
  error = signal('');

  form = { name: '', startTime: '09:00', endTime: '18:00', graceMinutes: 15 };

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.shiftService.create({
        name: this.form.name.trim(),
        startTime: `${this.form.startTime}:00`,
        endTime: `${this.form.endTime}:00`,
        graceMinutes: Number(this.form.graceMinutes),
      });
      this.toast.success(`${this.form.name} added.`);
      await this.router.navigate(['/hr/shifts']);
    } catch {
      this.error.set('Could not add this shift — the name may already exist.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/hr/shifts']);
  }
}
