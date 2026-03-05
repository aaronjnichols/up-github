import { inject, Injectable, OnDestroy } from '@angular/core';
import { InAppNotificationService } from 'app/services/inapp-notification/inapp-notification.service';
import { SignalRService } from './signalr.service';

type NotificationEvent = {
  title: string;
  message?: string;
  type: 'success' | 'error' | 'warning' | 'info';
  timestamp: number;
};

@Injectable({ providedIn: 'root' })
export class NotificationSignalRService implements OnDestroy {
  private readonly inAppNotificationService = inject(InAppNotificationService);
  private readonly signalR = inject(SignalRService);
  private unsubscribeNotificationsReceived: (() => void) | null = null;
  private isConnected = false;

  async connect(): Promise<void> {
    if (this.isConnected) {
      return;
    }
    await this.signalR.connect();
    this.setupEventHandlers();
    this.isConnected = true;
  }

  disconnect(): void {
    this.unsubscribeNotificationsReceived?.();
    this.unsubscribeNotificationsReceived = null;
    this.isConnected = false;
  }

  private setupEventHandlers(): void {
    this.unsubscribeNotificationsReceived = this.signalR.on<NotificationEvent>(
      'Notifications_Received',
      () => {
        this.inAppNotificationService.syncNotifications();
      },
    );
  }

  ngOnDestroy(): void {
    this.disconnect();
  }
}
