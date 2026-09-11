import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BrandLogoComponent } from '../../shared/components/brand-logo.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { HumanizeStatusPipe } from '../../shared/pipes/humanize-status.pipe';
import { CareersPage, CareersService } from './careers.service';

@Component({
  selector: 'app-careers',
  standalone: true,
  imports: [RouterLink, BrandLogoComponent, CardComponent, EmptyStateComponent, HumanizeStatusPipe, IconComponent, SkeletonComponent],
  templateUrl: './careers.component.html',
})
export class CareersComponent implements OnInit {
  private readonly careersService = inject(CareersService);
  private readonly route = inject(ActivatedRoute);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;

  loading = signal(true);
  notFound = signal(false);
  page = signal<CareersPage | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      this.page.set(await this.careersService.getCareersPage(this.organisationId));
    } catch {
      this.notFound.set(true);
    } finally {
      this.loading.set(false);
    }
  }
}
