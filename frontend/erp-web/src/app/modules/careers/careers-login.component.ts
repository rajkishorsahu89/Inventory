import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { IconComponent } from '../../shared/components/icon.component';
import { InputComponent } from '../../shared/components/input.component';
import { CandidateAuthService } from './candidate-auth.service';

@Component({
  selector: 'app-careers-login',
  standalone: true,
  imports: [FormsModule, RouterLink, ButtonComponent, CardComponent, IconComponent, InputComponent],
  templateUrl: './careers-login.component.html',
})
export class CareersLoginComponent {
  private readonly candidateAuth = inject(CandidateAuthService);
  private readonly route = inject(ActivatedRoute);

  readonly organisationId = this.route.snapshot.paramMap.get('orgId')!;

  email = '';
  sending = signal(false);
  sent = signal(false);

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
