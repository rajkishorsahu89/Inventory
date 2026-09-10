import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { InputComponent } from '../../../shared/components/input.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { ToastService } from '../../../core/toast/toast.service';
import { HolidayService } from './holiday.service';

@Component({
  selector: 'app-holiday-form',
  standalone: true,
  imports: [FormsModule, ButtonComponent, CardComponent, InputComponent, PageHeaderComponent],
  templateUrl: './holiday-form.component.html',
})
export class HolidayFormComponent {
  private readonly holidayService = inject(HolidayService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly breadcrumbs = [{ label: 'Holidays', routerLink: '/hr/holidays' }, { label: 'New Holiday' }];

  saving = signal(false);
  error = signal('');

  form = { date: '', name: '' };

  async save(): Promise<void> {
    this.saving.set(true);
    this.error.set('');
    try {
      await this.holidayService.add(this.form);
      this.toast.success(`${this.form.name} added.`);
      await this.router.navigate(['/hr/holidays']);
    } catch {
      this.error.set('Could not add this holiday — a holiday may already exist on that date.');
    } finally {
      this.saving.set(false);
    }
  }

  cancel(): void {
    this.router.navigate(['/hr/holidays']);
  }
}
