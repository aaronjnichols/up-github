import { HttpClient } from '@angular/common/http';
import { inject, Injectable, OnDestroy, signal } from '@angular/core';
import { ToastService } from 'app/components/toast/toast.service';
import { environment } from 'environments/environment';
import { Observable, tap } from 'rxjs';
import { InAppNotificationViewModel } from './inapp-notification.viewmodel';

@Injectable({
  providedIn: 'root',
})
export class InAppNotificationService implements OnDestroy {
  private readonly http = inject(HttpClient);
  private readonly toastService = inject(ToastService);

  private readonly displayedNotificationIds = new Set<number>();
  private isStarted = false;

  readonly unreadCount = signal<number>(0);

  startPolling(): void {
    if (this.isStarted) {
      return;
    }
    this.isStarted = true;
    this.syncNotifications();
  }

  stopPolling(): void {
    this.isStarted = false;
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

  syncNotifications(): void {
    if (!this.isStarted) {
      return;
    }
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
        onClick: () => {
          this.markAsRead(notification.id).subscribe();
        },
      },
      duration: 10000,
    });
  }

  markAsRead(id: number): Observable<void> {
    return this.http.put<void>(`${environment.apiUrl}/notifications/inapp/${id}/read`, {}).pipe(
      tap(() => {
        this.unreadCount.update((count) => Math.max(0, count - 1));
      }),
    );
  }
}
