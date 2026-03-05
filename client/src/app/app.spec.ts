import { provideZonelessChangeDetection, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from 'app/app';
import { RolesService } from 'app/modules/roles/services';
import { BrowserService } from 'app/services/browser-service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { InAppNotificationService } from 'app/services/inapp-notification/inapp-notification.service';
import { NavigationService } from 'app/services/navigation-service';
import { NotificationSignalRService } from 'app/services/signalr/notification-signalr.service';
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
  });
});
