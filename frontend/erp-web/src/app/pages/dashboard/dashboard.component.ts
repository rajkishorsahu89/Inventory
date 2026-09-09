import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { CardComponent } from '../../shared/components/card.component';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [RouterLink, CardComponent],
  templateUrl: './dashboard.component.html',
})
export class DashboardComponent {
  protected readonly auth = inject(AuthService);
}
