import { Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { Drawer } from './components/drawer/drawer';
import { NavigationRouteViewModel } from './services/current-user/viewmodels/navigation-route-viewmodel';
import { NavigationService } from './services/navigation-service';
import { ThemeSwitcher } from './services/theme-switcher/theme-switcher';

@Component({
  selector: 'app-root',
  imports: [Drawer, RouterOutlet],
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly navigationService = inject(NavigationService);
  private readonly router = inject(Router);
  private readonly themeSwitcher = inject(ThemeSwitcher);

  protected readonly title = signal('unified-platform');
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
