import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { IconComponent } from '../../../shared/components/icon.component';
import { ORGANIZATION_SECTION } from '../../../core/modules/module-registry';

@Component({
  selector: 'app-framework',
  standalone: true,
  imports: [RouterLink, IconComponent],
  templateUrl: './framework.component.html',
})
export class FrameworkComponent {
  private readonly router = inject(Router);

  // Same destinations as the Organization sidebar, just presented as a tile
  // grid — a jumping-off point for every org-administration screen, Email
  // among them, in one place.
  readonly tiles = ORGANIZATION_SECTION.navItems;

  close(): void {
    this.router.navigate(['/desktop']);
  }
}
