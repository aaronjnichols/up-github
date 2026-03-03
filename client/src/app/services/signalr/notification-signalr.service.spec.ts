import { TestBed } from '@angular/core/testing';
import { InAppNotificationService } from 'app/services/inapp-notification/inapp-notification.service';
import { vi } from 'vitest';
import { NotificationSignalRService } from './notification-signalr.service';
import { SignalRService } from './signalr.service';

describe('NotificationSignalRService', () => {
  let service: NotificationSignalRService;
  let notificationEventHandler: ((data: unknown) => void) | null;
  let unsubscribeSpy: ReturnType<typeof vi.fn>;
  let signalRServiceMock: {
    connect: ReturnType<typeof vi.fn>;
    on: ReturnType<typeof vi.fn>;
  };
  let inAppNotificationServiceMock: {
    syncNotifications: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    notificationEventHandler = null;
    unsubscribeSpy = vi.fn();
    signalRServiceMock = {
      connect: vi.fn().mockResolvedValue(undefined),
      on: vi.fn().mockImplementation((_event: string, handler: (data: unknown) => void) => {
        notificationEventHandler = handler;
        return unsubscribeSpy;
      }),
    };
    inAppNotificationServiceMock = {
      syncNotifications: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        NotificationSignalRService,
        { provide: SignalRService, useValue: signalRServiceMock as unknown as SignalRService },
        {
          provide: InAppNotificationService,
          useValue: inAppNotificationServiceMock as unknown as InAppNotificationService,
        },
      ],
    });

    service = TestBed.inject(NotificationSignalRService);
  });

  afterEach(() => {
    vi.clearAllMocks();
  });

  it('connect should subscribe to Notifications_Received without immediate sync', async () => {
    await service.connect();

    expect(signalRServiceMock.connect).toHaveBeenCalledTimes(1);
    expect(signalRServiceMock.on).toHaveBeenCalledWith(
      'Notifications_Received',
      expect.any(Function),
    );
    expect(inAppNotificationServiceMock.syncNotifications).not.toHaveBeenCalled();
  });

  it('connect should not subscribe twice when already connected', async () => {
    await service.connect();
    await service.connect();

    expect(signalRServiceMock.connect).toHaveBeenCalledTimes(1);
    expect(signalRServiceMock.on).toHaveBeenCalledTimes(1);
    expect(inAppNotificationServiceMock.syncNotifications).not.toHaveBeenCalled();
  });

  it('should sync notifications when Notifications_Received event is fired', async () => {
    await service.connect();
    inAppNotificationServiceMock.syncNotifications.mockClear();

    notificationEventHandler?.({});

    expect(inAppNotificationServiceMock.syncNotifications).toHaveBeenCalledTimes(1);
  });

  it('disconnect should unsubscribe and allow reconnect', async () => {
    await service.connect();

    service.disconnect();

    expect(unsubscribeSpy).toHaveBeenCalledTimes(1);

    await service.connect();

    expect(signalRServiceMock.connect).toHaveBeenCalledTimes(2);
    expect(signalRServiceMock.on).toHaveBeenCalledTimes(2);
  });
});
