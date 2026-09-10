import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Subscription, filter } from 'rxjs';
import { AuthService } from '../core/auth/auth.service';
import { EntitledModulesStore } from '../core/modules/entitled-modules.store';
import { findModuleForUrl, MODULE_TONE_CLASSES, ModuleDef, ModuleNavItem, ORGANIZATION_SECTION } from '../core/modules/module-registry';
import { ThemeService } from '../core/theme/theme.service';
import { ToastService } from '../core/toast/toast.service';
import { IconComponent } from '../shared/components/icon.component';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, IconComponent],
  templateUrl: './shell.component.html',
})
export class ShellComponent implements OnInit, OnDestroy {
  protected readonly auth = inject(AuthService);
  protected readonly theme = inject(ThemeService);
  protected readonly entitledModules = inject(EntitledModulesStore);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly routerSub: Subscription;

  private readonly currentUrl = signal(this.router.url);
  protected readonly currentModule = computed(() => findModuleForUrl(this.currentUrl()));
  protected readonly toneClasses = MODULE_TONE_CLASSES;
  protected readonly organizationSection = ORGANIZATION_SECTION;

  profileMenuOpen = signal(false);
  switcherOpen = signal(false);

  constructor() {
    this.routerSub = this.router.events
      .pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd))
      .subscribe((event) => this.currentUrl.set(event.urlAfterRedirects));
  }

  async ngOnInit(): Promise<void> {
    try {
      await this.entitledModules.ensureLoaded();
    } catch {
      this.toast.error('Could not load your modules — check your connection and refresh.');
    }
  }

  ngOnDestroy(): void {
    this.routerSub.unsubscribe();
  }

  toggleSwitcher(): void {
    this.switcherOpen.update((open) => !open);
  }

  closeSwitcher(): void {
    this.switcherOpen.set(false);
  }

  goHome(): void {
    this.closeSwitcher();
    this.router.navigate(['/dashboard']);
  }

  goToModule(module: ModuleDef): void {
    this.closeSwitcher();
    this.router.navigate([module.homeRoute]);
  }

  goToOrganization(): void {
    this.closeSwitcher();
    this.router.navigate([ORGANIZATION_SECTION.homeRoute]);
  }

  // Organization's Department/Designation/Holiday items point into HR's data, so
  // they're hidden (rather than shown as a dead link) for an org without HR —
  // MODULES entries have no requiresModule set, so this is a no-op for them.
  visibleNavItems(items: ModuleNavItem[]): ModuleNavItem[] {
    return items.filter(
      (item) => !item.requiresModule || this.entitledModules.modules().some((m) => m.code === item.requiresModule),
    );
  }

  moduleIconClasses(module: ModuleDef): string {
    return `flex size-8 shrink-0 items-center justify-center rounded-lg text-white ${MODULE_TONE_CLASSES[module.tone]}`;
  }

  toggleProfileMenu(): void {
    this.profileMenuOpen.update((open) => !open);
  }

  closeProfileMenu(): void {
    this.profileMenuOpen.set(false);
  }

  // No profile/settings page exists yet — surfacing that honestly rather than
  // linking somewhere that 404s or silently doing nothing.
  openSettings(): void {
    this.toast.info('Profile settings are not built yet.');
    this.closeProfileMenu();
  }

  logout(): void {
    this.auth.logout();
    this.closeProfileMenu();
    this.closeSwitcher();
    this.router.navigate(['/signup']);
  }
}
