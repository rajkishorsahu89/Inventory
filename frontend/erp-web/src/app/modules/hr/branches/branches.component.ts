import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../../shared/components/button.component';
import { CardComponent } from '../../../shared/components/card.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { IconComponent } from '../../../shared/components/icon.component';
import { SkeletonComponent } from '../../../shared/components/skeleton.component';
import { Branch, BranchService } from './branch.service';

@Component({
  selector: 'app-branches',
  standalone: true,
  imports: [RouterLink, ButtonComponent, CardComponent, EmptyStateComponent, IconComponent, SkeletonComponent],
  templateUrl: './branches.component.html',
})
export class BranchesComponent implements OnInit {
  private readonly branchService = inject(BranchService);

  branches = signal<Branch[]>([]);
  loading = signal(true);

  async ngOnInit(): Promise<void> {
    this.loading.set(true);
    try {
      this.branches.set(await this.branchService.getAll());
    } finally {
      this.loading.set(false);
    }
  }
}
