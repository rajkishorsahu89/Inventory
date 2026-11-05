import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BrandLogoComponent } from '../../shared/components/brand-logo.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { CandidateAuthService } from './candidate-auth.service';
import { CareersService } from './careers.service';

@Component({
  selector: 'app-careers-login',
  standalone: true,
  imports: [FormsModule, RouterLink, BrandLogoComponent, ButtonComponent, CardComponent, IconComponent, InputComponent],
  templateUrl: './careers-login.component.html',
})
export class CareersLoginComponent implements OnInit {
  private readonly candidateAuth = inject(CandidateAuthService);
  private readonly careersService = inject(CareersService);
  private readonly route = inject(ActivatedRoute);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;
  readonly currentYear = new Date().getFullYear();

  organisationName = signal('');
  logoUrl = signal<string | null>(null);
  email = '';
  sending = signal(false);
  sent = signal(false);

  async ngOnInit(): Promise<void> {
    try {
      const page = await this.careersService.getCareersPage(this.organisationId);
      this.organisationName.set(page.organisationName);
      this.logoUrl.set(page.logoUrl);
    } catch { /* silently ignore — header just won't show org name */ }
  }

  async send(): Promise<void> {
    if (!this.email.trim()) return;

    this.sending.set(true);
    try {
      await this.candidateAuth.requestLoginLink(this.organisationId, this.email.trim());
      this.sent.set(true);
    } finally {
      this.sending.set(false);
    }
  }
}
