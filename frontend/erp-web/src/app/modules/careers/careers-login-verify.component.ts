import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { BrandLogoComponent } from '../../shared/components/brand-logo.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { CandidateAuthService } from './candidate-auth.service';
import { CareersService } from './careers.service';

@Component({
  selector: 'app-careers-login-verify',
  standalone: true,
  imports: [RouterLink, BrandLogoComponent, ButtonComponent, CardComponent, IconComponent, SkeletonComponent],
  templateUrl: './careers-login-verify.component.html',
})
export class CareersLoginVerifyComponent implements OnInit {
  private readonly candidateAuth = inject(CandidateAuthService);
  private readonly careersService = inject(CareersService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;
  readonly currentYear = new Date().getFullYear();

  organisationName = signal('');
  logoUrl = signal<string | null>(null);
  verifying = signal(true);
  failed = signal(false);

  async ngOnInit(): Promise<void> {
    this.careersService.getCareersPage(this.organisationId)
      .then(p => { this.organisationName.set(p.organisationName); this.logoUrl.set(p.logoUrl); })
      .catch(() => {});

    const token = this.route.snapshot.queryParamMap.get('token');
    if (!token) {
      this.verifying.set(false);
      this.failed.set(true);
      return;
    }

    try {
      await this.candidateAuth.verifyLoginToken(this.organisationId, token);
      await this.router.navigate(['/careers', this.organisationId, 'portal']);
    } catch {
      this.verifying.set(false);
      this.failed.set(true);
    }
  }
}
