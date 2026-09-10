import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Designation, DesignationService } from './designation.service';

@Component({
  selector: 'app-designations',
  standalone: true,
  imports: [RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './designations.component.html',
})
export class DesignationsComponent implements OnInit {
  private readonly designationService = inject(DesignationService);

  designations = signal<Designation[]>([]);
  loading = signal(true);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.designations.set(await this.designationService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
