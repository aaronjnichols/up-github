import { Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { Drawer } from './components/drawer/drawer';
import { UserNavItemViewModel } from './services/current-user/viewmodels/user-nav-items-viewmodel';
import { NavigationService } from './services/navigation-service';

@Component({
  selector: 'app-root',
  imports: [Drawer, RouterOutlet],
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly navigationService = inject(NavigationService);
  private readonly router = inject(Router);

  protected readonly title = signal('unified-platform');
  sidenavOpen = signal(false);
  iframeUrl = signal<string>('');
  navItems = signal<UserNavItemViewModel[]>([]);

  ngOnInit() {
    document.documentElement.setAttribute(
      'data-theme',
      localStorage.getItem('data-theme') ??
        (window.matchMedia('(prefers-color-scheme:dark)').matches ? 'business' : 'corporate'),
    );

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
