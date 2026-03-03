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
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { InAppNotificationService } from 'app/services/inapp-notification/inapp-notification.service';
import { NavigationService } from 'app/services/navigation-service';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';
import { BrowserService } from './services/browser-service';
import { NotificationSignalRService } from './services/signalr/notification-signalr.service';

@Component({
  selector: 'app-root',
  imports: [Drawer, RouterOutlet, ToastContainer],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="grid h-screen min-h-0 grid-cols-[56px_1fr]">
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
  private readonly browserService = inject(BrowserService);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly navigationService = inject(NavigationService);
  private readonly router = inject(Router);
  private readonly themeSwitcher = inject(ThemeSwitcher);
  private readonly inAppNotificationService = inject(InAppNotificationService);
  private readonly notificationSignalR = inject(NotificationSignalRService);

  sidenavOpen = signal(false);
  iframeUrl = signal<string>('');
  navItems = signal<NavigationRouteViewModel[]>([]);

  ngOnInit() {
    this.themeSwitcher.init();
    this.navigationService.getNavItems().subscribe({
      next: (navItems) => {
        const vision = navItems.find((item) => item.routeCode === 'vision');
        if (vision) {
          vision.requiredBrowser = 'Edge';
        }
        this.navItems.set(navItems);
      },
    });
    this.currentUserService.getUser().subscribe({
      next: () => {
        this.inAppNotificationService.startPolling();
        this.notificationSignalR.connect();
      },
      error: () => undefined,
    });
  }

  ngOnDestroy() {
    this.inAppNotificationService.stopPolling();
    this.notificationSignalR.disconnect();
  }

  navigateToRoute(code: string) {
    const navItem = this.navItems().find((item) => item.routeCode === code);

    if (navItem?.requiredBrowser) {
      const browser = this.browserService.getCurrentBrowser();

      if (browser !== navItem.requiredBrowser) {
        this.router.navigate(['unsupported-browser']);
        return;
      }
    }

    this.router.navigate([this.navigationService.lookUpRoute(code)]);
  }
}
