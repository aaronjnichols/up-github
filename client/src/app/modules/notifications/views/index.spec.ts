import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { NO_ERRORS_SCHEMA, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { InAppNotificationService } from 'app/services/inapp-notification/inapp-notification.service';
import { NotificationViewModel } from 'app/services/notifications/notification.viewmodel';
import { NotificationsService } from 'app/services/notifications/notifications.service';
import { of } from 'rxjs';
import { NotificationsIndex } from './index';

describe('NotificationsIndex', () => {
  let component: NotificationsIndex;
  let fixture: ComponentFixture<NotificationsIndex>;

  const notificationsServiceMock = {
    getNotifications: vi.fn(() => of([])),
  };
  const inAppNotificationServiceMock = {
    markAsRead: vi.fn(() => of(void 0)),
  };
  const currentUserServiceMock = {
    getUser: vi.fn(() => of({ id: '1', name: 'Test User', claims: [] })),
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [NotificationsIndex],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        { provide: NotificationsService, useValue: notificationsServiceMock },
        { provide: InAppNotificationService, useValue: inAppNotificationServiceMock },
        { provide: CurrentUserService, useValue: currentUserServiceMock },
      ],
      schemas: [NO_ERRORS_SCHEMA],
    })
      .overrideComponent(NotificationsIndex, {
        set: {
          imports: [],
          template: '',
          schemas: [NO_ERRORS_SCHEMA],
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(NotificationsIndex);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.clearAllMocks();
  });

  it('should mark notifications as read through the in-app notification service', () => {
    const unreadNotification: NotificationViewModel = {
      id: 5,
      type: 'InApp',
      subject: 'Test',
      body: 'Body',
      isHtml: false,
      priority: 0,
      createdUtc: Date.now(),
      createdBy: 'test.user',
      scheduledSendTimeUtc: Date.now(),
      status: 'Sent',
    };
    const access = component as unknown as {
      allNotifications: {
        set: (value: NotificationViewModel[]) => void;
        (): NotificationViewModel[];
      };
      markAsRead: (id: number) => void;
    };
    access.allNotifications.set([unreadNotification]);

    access.markAsRead(5);

    expect(inAppNotificationServiceMock.markAsRead).toHaveBeenCalledWith(5);
    expect(access.allNotifications()[0]?.readTimeUtc).not.toBeNull();
  });
});
