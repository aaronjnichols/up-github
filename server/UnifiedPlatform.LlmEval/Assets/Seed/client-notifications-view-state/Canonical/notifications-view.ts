import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { NotificationViewModel } from './notification.viewmodel';

@Component({
  selector: 'app-notifications-view',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="flex flex-col gap-4">
      <header class="flex items-center justify-between">
        <div class="font-semibold">Notifications</div>
        @if (filterDay()) {
          <button type="button" data-testid="clear-filter" (click)="clearFilter()">Clear</button>
        }
      </header>

      <div data-testid="total">{{ notificationSummary().total }}</div>

      <ul class="flex flex-col gap-2">
        @for (notification of filteredNotifications(); track notification.id) {
          <li class="flex items-center gap-2">
            <span>{{ notification.subject }}</span>
            @if (!notification.readTimeUtc) {
              <button
                type="button"
                [attr.data-testid]="'mark-read-' + notification.id"
                (click)="markAsRead(notification.id)">
                Mark as read
              </button>
            }
          </li>
        }
      </ul>
    </section>
  `,
})
export class NotificationsView {
  readonly allNotifications = signal<NotificationViewModel[]>([]);
  readonly filterDay = signal<Date | null>(null);

  readonly filteredNotifications = computed(() => {
    const day = this.filterDay();
    if (!day) {
      return this.allNotifications();
    }

    return this.allNotifications().filter((notification) => {
      const createdAt = new Date(notification.createdUtc);
      return (
        createdAt.getUTCFullYear() === day.getUTCFullYear() &&
        createdAt.getUTCMonth() === day.getUTCMonth() &&
        createdAt.getUTCDate() === day.getUTCDate()
      );
    });
  });

  readonly notificationSummary = computed(() => {
    const notifications = this.filteredNotifications();
    const typeBreakdown = notifications.reduce(
      (accumulator, notification) => {
        accumulator[notification.type] = (accumulator[notification.type] ?? 0) + 1;
        return accumulator;
      },
      {} as Record<string, number>,
    );

    return {
      total: notifications.length,
      typeBreakdown,
    };
  });

  setNotifications(notifications: NotificationViewModel[]): void {
    this.allNotifications.set(notifications);
  }

  selectDay(day: Date): void {
    this.filterDay.set(day);
  }

  clearFilter(): void {
    this.filterDay.set(null);
  }

  markAsRead(notificationId: number): void {
    this.allNotifications.update((notifications) =>
      notifications.map((notification) =>
        notification.id === notificationId
          ? {
              ...notification,
              readTimeUtc: Date.now(),
            }
          : notification,
      ),
    );
  }
}
