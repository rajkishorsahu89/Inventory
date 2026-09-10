import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Department, DepartmentService } from './department.service';

@Component({
  selector: 'app-departments',
  standalone: true,
  imports: [RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './departments.component.html',
})
export class DepartmentsComponent implements OnInit {
  private readonly departmentService = inject(DepartmentService);

  departments = signal<Department[]>([]);
  loading = signal(true);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.departments.set(await this.departmentService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
