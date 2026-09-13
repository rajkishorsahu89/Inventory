import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { CandidateAuthService } from './candidate-auth.service';

@Component({
  selector: 'app-careers-login-verify',
  standalone: true,
  imports: [RouterLink, ButtonComponent, CardComponent, IconComponent, SkeletonComponent],
  templateUrl: './careers-login-verify.component.html',
})
export class CareersLoginVerifyComponent implements OnInit {
  private readonly candidateAuth = inject(CandidateAuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;

  verifying = signal(true);
  failed = signal(false);

  async ngOnInit(): Promise<void> {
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
