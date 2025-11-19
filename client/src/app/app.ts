import { Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { Drawer } from './components/drawer/drawer';
import { NavigationRouteViewModel } from './services/current-user/viewmodels/navigation-route-viewmodel';
import { NavigationService } from './services/navigation-service';
import { ThemeSwitcher } from './services/theme-switcher/theme-switcher';

@Component({
  selector: 'app-root',
  imports: [Drawer, RouterOutlet],
  template: `
    <div class="grid grid-cols-[56px_1fr] min-h-0">
      <app-drawer
        [navItems]="navItems()"
        (selected)="navigateToRoute($event)"
        class="z-20 w-14 shrink-0"
      />
      <div class="flex flex-col min-h-0">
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
