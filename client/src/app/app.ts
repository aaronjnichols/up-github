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
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { NavigationRouteViewModel } from 'app/services/current-user/viewmodels/navigation-route-viewmodel';
import { InAppNotificationService } from 'app/services/inapp-notification/inapp-notification.service';
import { NavigationService } from 'app/services/navigation-service';
import { LongTaskMonitorService } from 'app/services/telemetry/long-task-monitor-service';
import { RouteTelemetryService } from 'app/services/telemetry/route-telemetry-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { TelemetryDevHarnessService } from 'app/services/telemetry/telemetry-dev-harness-service';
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
  private readonly applicationInsightsService = inject(ApplicationInsightsService);
  private readonly browserService = inject(BrowserService);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly navigationService = inject(NavigationService);
  private readonly longTaskMonitorService = inject(LongTaskMonitorService);
  private readonly routeTelemetryService = inject(RouteTelemetryService);
  private readonly router = inject(Router);
  private readonly telemetryDevHarnessService = inject(TelemetryDevHarnessService);
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly themeSwitcher = inject(ThemeSwitcher);
  private readonly inAppNotificationService = inject(InAppNotificationService);
  private readonly notificationSignalR = inject(NotificationSignalRService);

  sidenavOpen = signal(false);
  iframeUrl = signal<string>('');
  navItems = signal<NavigationRouteViewModel[]>([]);

  ngOnInit() {
    this.applicationInsightsService.initialize();
    this.routeTelemetryService.initialize();
    this.longTaskMonitorService.initialize();
    this.telemetryDevHarnessService.initialize();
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
      next: (user) => {
        this.applicationInsightsService.setAuthenticatedUser(user.id, user.name);
        this.inAppNotificationService.startPolling();
        this.notificationSignalR.connect();
      },
      error: () => undefined,
    });
  }

  ngOnDestroy() {
    this.inAppNotificationService.stopPolling();
    this.notificationSignalR.disconnect();
    this.telemetryDevHarnessService.dispose();
  }

  navigateToRoute(code: string) {
    const navItem = this.navItems().find((item) => item.routeCode === code);

    this.telemetryContextService.recordAction('click', `Selected navigation item ${code}`);

    if (navItem?.requiredBrowser) {
      const browser = this.browserService.getCurrentBrowser();

      if (browser !== navItem.requiredBrowser) {
        this.telemetryContextService.recordAction('system', `Blocked navigation to ${code}`);
        this.router.navigate(['unsupported-browser']);
        return;
      }
    }

    this.router.navigate([this.navigationService.lookUpRoute(code)]);
  }
}
