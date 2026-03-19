import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  BrowserDynamicTestingModule,
  platformBrowserDynamicTesting,
} from '@angular/platform-browser-dynamic/testing';
import { NotificationsView } from './notifications-view';

try {
  TestBed.initTestEnvironment(BrowserDynamicTestingModule, platformBrowserDynamicTesting());
} catch {
}

describe('NotificationsView', () => {
  let component: NotificationsView;
  let fixture: ComponentFixture<NotificationsView>;

  beforeEach(async () => {
    vi.spyOn(Date, 'now').mockReturnValue(1_739_146_800_000);

    await TestBed.configureTestingModule({
      imports: [NotificationsView],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(NotificationsView);
    component = fixture.componentInstance;
    component.setNotifications([
      {
        id: 1,
        type: 'Info',
        subject: 'alpha',
        createdUtc: Date.UTC(2025, 1, 3, 13, 0, 0),
        readTimeUtc: null,
      },
      {
        id: 2,
        type: 'Warning',
        subject: 'beta',
        createdUtc: Date.UTC(2025, 1, 3, 21, 0, 0),
        readTimeUtc: null,
      },
      {
        id: 3,
        type: 'Error',
        subject: 'gamma',
        createdUtc: Date.UTC(2025, 1, 4, 9, 0, 0),
        readTimeUtc: null,
      },
    ]);
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    TestBed.resetTestingModule();
  });

  it('filters notifications by calendar day', () => {
    component.selectDay(new Date(Date.UTC(2025, 1, 3, 18, 0, 0)));
    fixture.detectChanges();

    expect(component.filteredNotifications().map((notification) => notification.id)).toEqual([1, 2]);
  });

  it('builds the summary from the filtered notifications', () => {
    component.selectDay(new Date(Date.UTC(2025, 1, 3, 18, 0, 0)));
    fixture.detectChanges();

    expect(component.notificationSummary()).toEqual({
      total: 2,
      typeBreakdown: {
        Info: 1,
        Warning: 1,
      },
    });
  });

  it('marks a notification as read using the current timestamp', () => {
    component.markAsRead(2);
    fixture.detectChanges();

    const updated = component.allNotifications().find((notification) => notification.id === 2);
    expect(updated?.readTimeUtc).toBe(1_739_146_800_000);
  });
});
