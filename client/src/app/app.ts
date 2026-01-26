import {
  ChangeDetectionStrategy,
  Component,
  inject,
  OnDestroy,
  OnInit,
  signal,
} from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { Drawer } from 'app/components/drawer/drawer';
import { ToastContainer } from 'app/components/toast/toast-container';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { InAppNotificationService } from 'app/services/inapp-notification/inapp-notification.service';
import { NavigationService } from 'app/services/navigation-service';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';

@Component({
  selector: 'app-root',
  imports: [Drawer, RouterOutlet, ToastContainer],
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
    <app-toast-container />
  `,
})
export class App implements OnInit, OnDestroy {
  private readonly navigationService = inject(NavigationService);
  private readonly router = inject(Router);
  private readonly themeSwitcher = inject(ThemeSwitcher);
  private readonly inAppNotificationService = inject(InAppNotificationService);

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
    this.inAppNotificationService.startPolling();
  }

  ngOnDestroy() {
    this.inAppNotificationService.stopPolling();
  }

  navigateToRoute(code: string) {
    this.router.navigate([this.navigationService.lookUpRoute(code)]);
  }
}
