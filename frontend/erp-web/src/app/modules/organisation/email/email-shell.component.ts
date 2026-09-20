import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

// Thin wrapper so /organisation/email's child routes (Communications, Email
// Queue, Email Accounts, Email Templates) have somewhere to render — the
// submenu for them lives in the main sidebar (see ModuleNavItem.children in
// module-registry.ts), not duplicated here.
@Component({
  selector: 'app-email-shell',
  standalone: true,
  imports: [RouterOutlet],
  templateUrl: './email-shell.component.html',
})
export class EmailShellComponent {}
