import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from 'app/app';
import { RolesService } from 'app/modules/roles/services';
import { ApplicationInsightsService } from 'app/services/application-insights/application-insights-service';
import { BrowserService } from 'app/services/browser-service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { InAppNotificationService } from 'app/services/inapp-notification/inapp-notification.service';
import { NavigationService } from 'app/services/navigation-service';
import { NotificationSignalRService } from 'app/services/signalr/notification-signalr.service';
import { LongTaskMonitorService } from 'app/services/telemetry/long-task-monitor-service';
import { RouteTelemetryService } from 'app/services/telemetry/route-telemetry-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { TelemetryDevHarnessService } from 'app/services/telemetry/telemetry-dev-harness-service';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';

describe('App', () => {
  let navigationServiceSpy: {
    getNavItems: ReturnType<typeof vi.fn>;
    lookUpRoute: ReturnType<typeof vi.fn>;
  };
  let currentUserServiceSpy: {
    getUser: ReturnType<typeof vi.fn>;
  };
  let inAppNotificationServiceSpy: {
    startPolling: ReturnType<typeof vi.fn>;
    stopPolling: ReturnType<typeof vi.fn>;
    unreadCount: ReturnType<typeof signal<number>>;
  };
  let themeSwitcherSpy: {
    init: ReturnType<typeof vi.fn>;
    selectedTheme: ReturnType<typeof signal<'light' | 'dark'>>;
    setTheme: ReturnType<typeof vi.fn>;
  };
  let rolesServiceSpy: {
    getRoles: ReturnType<typeof vi.fn>;
  };
  let browserServiceSpy: {
    getCurrentBrowser: ReturnType<typeof vi.fn>;
  };
  let notificationSignalRServiceSpy: {
    connect: ReturnType<typeof vi.fn>;
    disconnect: ReturnType<typeof vi.fn>;
  };
  let applicationInsightsServiceSpy: {
    initialize: ReturnType<typeof vi.fn>;
    setAuthenticatedUser: ReturnType<typeof vi.fn>;
  };
  let routeTelemetryServiceSpy: {
    initialize: ReturnType<typeof vi.fn>;
  };
  let longTaskMonitorServiceSpy: {
    initialize: ReturnType<typeof vi.fn>;
  };
  let telemetryDevHarnessServiceSpy: {
    dispose: ReturnType<typeof vi.fn>;
    initialize: ReturnType<typeof vi.fn>;
  };
  let telemetryContextServiceSpy: {
    recordAction: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    navigationServiceSpy = {
      getNavItems: vi.fn().mockReturnValue(of([])),
      lookUpRoute: vi.fn().mockReturnValue('/home'),
    };
    currentUserServiceSpy = {
      getUser: vi.fn().mockReturnValue(of({ name: 'test.user', claims: [] })),
    };
    inAppNotificationServiceSpy = {
      startPolling: vi.fn(),
      stopPolling: vi.fn(),
      unreadCount: signal(0),
    };
    themeSwitcherSpy = {
      init: vi.fn(),
      selectedTheme: signal<'light' | 'dark'>('light'),
      setTheme: vi.fn(),
    };
    rolesServiceSpy = {
      getRoles: vi.fn().mockReturnValue(of([])),
    };
    browserServiceSpy = {
      getCurrentBrowser: vi.fn().mockReturnValue('Chrome'),
    };
    notificationSignalRServiceSpy = {
      connect: vi.fn().mockResolvedValue(undefined),
      disconnect: vi.fn(),
    };
    applicationInsightsServiceSpy = {
      initialize: vi.fn(),
      setAuthenticatedUser: vi.fn(),
    };
    routeTelemetryServiceSpy = {
      initialize: vi.fn(),
    };
    longTaskMonitorServiceSpy = {
      initialize: vi.fn(),
    };
    telemetryDevHarnessServiceSpy = {
      dispose: vi.fn(),
      initialize: vi.fn(),
    };
    telemetryContextServiceSpy = {
      recordAction: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideZonelessChangeDetection(),
        provideRouter([]),
        {
          provide: NavigationService,
          useValue: navigationServiceSpy as unknown as NavigationService,
        },
        {
          provide: CurrentUserService,
          useValue: currentUserServiceSpy as unknown as CurrentUserService,
        },
        {
          provide: InAppNotificationService,
          useValue: inAppNotificationServiceSpy as unknown as InAppNotificationService,
        },
        { provide: ThemeSwitcher, useValue: themeSwitcherSpy as unknown as ThemeSwitcher },
        { provide: RolesService, useValue: rolesServiceSpy as unknown as RolesService },
        { provide: BrowserService, useValue: browserServiceSpy as unknown as BrowserService },
        {
          provide: NotificationSignalRService,
          useValue: notificationSignalRServiceSpy as unknown as NotificationSignalRService,
        },
        {
          provide: ApplicationInsightsService,
          useValue: applicationInsightsServiceSpy as unknown as ApplicationInsightsService,
        },
        {
          provide: RouteTelemetryService,
          useValue: routeTelemetryServiceSpy as unknown as RouteTelemetryService,
        },
        {
          provide: LongTaskMonitorService,
          useValue: longTaskMonitorServiceSpy as unknown as LongTaskMonitorService,
        },
        {
          provide: TelemetryDevHarnessService,
          useValue: telemetryDevHarnessServiceSpy as unknown as TelemetryDevHarnessService,
        },
        {
          provide: TelemetryContextService,
          useValue: telemetryContextServiceSpy as unknown as TelemetryContextService,
        },
      ],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    expect(app).toBeTruthy();
  });

  it('should start notification polling after successful auth check', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;

    app.ngOnInit();

    expect(currentUserServiceSpy.getUser).toHaveBeenCalledTimes(1);
    expect(applicationInsightsServiceSpy.initialize).toHaveBeenCalledTimes(1);
    expect(routeTelemetryServiceSpy.initialize).toHaveBeenCalledTimes(1);
    expect(longTaskMonitorServiceSpy.initialize).toHaveBeenCalledTimes(1);
    expect(telemetryDevHarnessServiceSpy.initialize).toHaveBeenCalledTimes(1);
    expect(applicationInsightsServiceSpy.setAuthenticatedUser).toHaveBeenCalledWith(
      undefined,
      'test.user',
    );
    expect(inAppNotificationServiceSpy.startPolling).toHaveBeenCalledTimes(1);
    expect(notificationSignalRServiceSpy.connect).toHaveBeenCalledTimes(1);
  });

  it('should not start notification polling when auth check fails', () => {
    currentUserServiceSpy.getUser.mockReturnValue(throwError(() => new Error('Auth failed')));
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;

    app.ngOnInit();

    expect(inAppNotificationServiceSpy.startPolling).not.toHaveBeenCalled();
    expect(notificationSignalRServiceSpy.connect).not.toHaveBeenCalled();
  });

  it('should stop notification updates on destroy', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;

    app.ngOnDestroy();

    expect(inAppNotificationServiceSpy.stopPolling).toHaveBeenCalledTimes(1);
    expect(notificationSignalRServiceSpy.disconnect).toHaveBeenCalledTimes(1);
    expect(telemetryDevHarnessServiceSpy.dispose).toHaveBeenCalledTimes(1);
  });
});
