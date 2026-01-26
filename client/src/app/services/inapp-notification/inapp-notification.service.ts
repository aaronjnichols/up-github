import { HttpClient } from '@angular/common/http';
import { inject, Injectable, OnDestroy, signal } from '@angular/core';
import { ToastService } from 'app/components/toast/toast.service';
import { environment } from 'environments/environment';
import { InAppNotificationViewModel } from './inapp-notification.viewmodel';

@Injectable({
  providedIn: 'root',
})
export class InAppNotificationService implements OnDestroy {
  private readonly http = inject(HttpClient);
  private readonly toastService = inject(ToastService);

  private readonly POLL_INTERVAL_MS = 30000;
  private readonly displayedNotificationIds = new Set<number>();
  private pollingIntervalId: number | null = null;

  readonly unreadCount = signal<number>(0);

  startPolling(): void {
    if (this.pollingIntervalId !== null) {
      return;
    }
    this.poll();
    this.pollingIntervalId = window.setInterval(() => {
      this.poll();
    }, this.POLL_INTERVAL_MS);
  }

  stopPolling(): void {
    if (this.pollingIntervalId !== null) {
      clearInterval(this.pollingIntervalId);
      this.pollingIntervalId = null;
    }
  }

  ngOnDestroy(): void {
    this.stopPolling();
  }

  refreshUnreadCount(): void {
    this.http.get<number>(`${environment.apiUrl}/notifications/inapp/unread-count`).subscribe({
      next: (count) => this.unreadCount.set(count),
      error: (err) => console.error('Failed to fetch unread count', err),
    });
  }

  private poll(): void {
    this.fetchAndDisplay();
    this.refreshUnreadCount();
  }

  private fetchAndDisplay(): void {
    this.http
      .get<InAppNotificationViewModel[]>(`${environment.apiUrl}/notifications/inapp`)
      .subscribe({
        next: (notifications) => {
          notifications.forEach((n) => this.displayAsToast(n));
        },
        error: (err) => console.error('Failed to fetch notifications', err),
      });
  }

  private displayAsToast(notification: InAppNotificationViewModel): void {
    if (this.displayedNotificationIds.has(notification.id)) {
      return;
    }
    this.displayedNotificationIds.add(notification.id);

    this.toastService[notification.toastType](notification.title, notification.body, {
      action: {
        label: 'Mark as Read',
        onClick: () => this.markAsRead(notification.id),
      },
      duration: 10000,
    });
  }

  private markAsRead(id: number): void {
    this.http.put(`${environment.apiUrl}/notifications/inapp/${id}/read`, {}).subscribe({
      next: () => {
        this.unreadCount.update((count) => Math.max(0, count - 1));
      },
    });
  }
}
