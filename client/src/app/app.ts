import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { Drawer } from 'app/components/drawer/drawer';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { NavigationService } from 'app/services/navigation-service';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';

@Component({
  selector: 'app-root',
  imports: [Drawer, RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="grid min-h-0 grid-cols-[56px_1fr]">
      <app-drawer
        [navItems]="navItems()"
        (selected)="navigateToRoute($event)"
        class="z-20 w-14 shrink-0" />
      <div class="flex min-h-0 flex-col">
        <router-outlet />
      </div>
    </div>
  `,
})
export class App implements OnInit {
  private readonly navigationService = inject(NavigationService);
  private readonly router = inject(Router);
  private readonly themeSwitcher = inject(ThemeSwitcher);

  sidenavOpen = signal(false);
  iframeUrl = signal<string>('');
  navItems = signal<NavigationRouteViewModel[]>([]);

  ngOnInit() {
    this.themeSwitcher.init();
    this.navigationService.getNavItems().subscribe({
      next: (navItems) => {
        this.navItems.set(navItems);
      },
    });
  }

  navigateToRoute(code: string) {
    this.router.navigate([this.navigationService.lookUpRoute(code)]);
  }
}
