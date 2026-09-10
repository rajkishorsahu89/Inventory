import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Holiday, HolidayService } from './holiday.service';

@Component({
  selector: 'app-holidays',
  standalone: true,
  imports: [DatePipe, RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './holidays.component.html',
})
export class HolidaysComponent implements OnInit {
  private readonly holidayService = inject(HolidayService);

  holidays = signal<Holiday[]>([]);
  loading = signal(true);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.holidays.set(await this.holidayService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
