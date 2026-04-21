import { DatePipe, DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ColDef, GridOptions } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { DateRangePicker } from 'app/components/date-range-picker/date-range-picker';
import { Icon } from 'app/components/icon/icon';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { InAppNotificationService } from 'app/services/inapp-notification/inapp-notification.service';
import { NotificationViewModel } from 'app/services/notifications/notification.viewmodel';
import { NotificationsService } from 'app/services/notifications/notifications.service';
import { endOfWeek, isSameDay, startOfWeek } from 'date-fns';
import { NotificationsNavBar } from '../components/notifications-nav-bar';
import {
  ReadActionCellRenderer,
  ReadActionCellRendererParams,
} from '../components/read-action-cell-renderer';

@Component({
  selector: 'app-notifications-index',
  imports: [
    Button,
    Card,
    DatePipe,
    DateRangePicker,
    DecimalPipe,
    Icon,
    NotificationsNavBar,
    PageComponent,
    Table,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page>
      <ng-template #navBar>
        <app-notifications-nav-bar [isAdmin]="isNavigationAdmin()" [showAllNotifications]="false" />
      </ng-template>

      <div class="flex h-full flex-auto flex-col gap-4">
        <app-card
          class="flex flex-auto flex-col"
          classes="flex flex-auto flex-col"
          bodyClasses="flex flex-auto flex-col">
          <div class="flex items-center justify-between">
            <div class="flex items-center gap-4">
              @if (filterDay()) {
                <div class="badge gap-2 badge-lg badge-primary">
                  {{ filterDay() | date: 'MMM d, y' }}
                  <button (click)="clearFilter()" class="hover:text-primary-content">
                    <app-icon iconCode="close" [size]="16" />
                  </button>
                </div>
              }
            </div>
            <app-date-range-picker
              [startDate]="startDate()"
              [endDate]="endDate()"
              (dateRangeSelected)="onDateRangeSelected($event)" />
          </div>
          @if (isLoading()) {
            <div class="flex h-64 items-center justify-center">
              <span class="loading loading-spinner text-primary"></span>
            </div>
          } @else if (filteredNotifications().length > 0) {
            <app-table
              class="flex flex-auto flex-col"
              [rowData]="filteredNotifications()"
              [columnDefs]="columnDefs()"
              [gridOptions]="gridOptions"
              [fullScreen]="true" />

            <div class="mt-4 flex justify-between">
              <div class="flex flex-wrap items-center gap-4 border-t border-base-200 text-sm">
                <div class="font-semibold text-base-content/70">
                  Total: {{ notificationSummary().total | number }}
                </div>
                <div class="flex flex-wrap gap-2">
                  @for (item of notificationSummary().typeBreakdown; track item[0]) {
                    <div class="badge gap-1 badge-ghost">
                      <span class="font-medium text-base-content/60">{{ item[0] }}:</span>
                      <span>{{ item[1] | number }}</span>
                    </div>
                  }
                </div>
              </div>
              <div>
                <app-button
                  icon="refresh"
                  text="Refresh"
                  size="Small"
                  (click)="fetchNotifications()" />
              </div>
            </div>
          } @else {
            <div
              class="flex h-64 flex-col items-center justify-center gap-2 rounded-lg border-2 border-dashed border-base-content/10 bg-base-200/30">
              <app-icon iconCode="notifications_off" [size]="64" class="text-base-content/20" />
              <div class="text-center">
                <h3 class="text-lg font-medium text-base-content/70">No Notifications</h3>
                <p class="text-sm text-base-content/50">
                  No notifications found for the selected date range.
                </p>
              </div>
            </div>
          }
        </app-card>
      </div>
    </app-page>
  `,
})
export class NotificationsIndex {
  private readonly inAppNotificationService = inject(InAppNotificationService);
  private readonly notificationsService = inject(NotificationsService);
  private readonly currentUserService = inject(CurrentUserService);

  private readonly table = viewChild(Table);
  private readonly user = toSignal(this.currentUserService.getUser());

  readonly startDate = signal<Date>(startOfWeek(new Date()));
  readonly endDate = signal<Date>(endOfWeek(new Date()));
  readonly allNotifications = signal<NotificationViewModel[]>([]);
  readonly isLoading = signal<boolean>(false);
  readonly filterDay = signal<Date | null>(null);

  readonly filteredNotifications = computed(() => {
    const day = this.filterDay();
    if (!day) return this.allNotifications();
    return this.allNotifications().filter((n) => isSameDay(new Date(n.createdUtc), day));
  });

  readonly notificationSummary = computed(() => {
    const notifications = this.filteredNotifications();
    const total = notifications.length;
    const typeBreakdown = notifications.reduce(
      (acc, n) => {
        acc[n.type] = (acc[n.type] || 0) + 1;
        return acc;
      },
      {} as Record<string, number>,
    );

    return { total, typeBreakdown: Object.entries(typeBreakdown) };
  });

  readonly isNavigationAdmin = computed(
    () => this.user()?.claims.includes('NAVIGATIONROUTE_ADMIN') ?? false,
  );

  protected readonly gridOptions: GridOptions = {
    getRowId: (params) => params.data.id.toString(),
  };

  protected markAsRead(id: number): void {
    this.inAppNotificationService.markAsRead(id).subscribe(() => {
      const notifications = this.allNotifications();
      const notification = notifications.find((n) => n.id === id);

      if (notification) {
        const updatedNotification = {
          ...notification,
          readTimeUtc: Date.now(),
        };

        this.allNotifications.update((prev) =>
          prev.map((n) => (n.id === id ? updatedNotification : n)),
        );

        this.table()?.api?.applyTransaction({ update: [updatedNotification] });
      }
    });
  }

  private readonly dateComparator = (
    filterLocalDateAtMidnight: Date,
    cellValue: Date | undefined,
  ): number => {
    if (!cellValue) return -1;

    const cellDateAtMidnight = new Date(
      cellValue.getFullYear(),
      cellValue.getMonth(),
      cellValue.getDate(),
    );

    if (filterLocalDateAtMidnight.getTime() === cellDateAtMidnight.getTime()) {
      return 0;
    }

    if (cellDateAtMidnight < filterLocalDateAtMidnight) {
      return -1;
    }

    return 1;
  };

  protected readonly columnDefs = computed<ColDef<NotificationViewModel>[]>(() => {
    return [
      {
        headerName: 'Actions',
        width: 140,
        pinned: 'right',
        cellStyle: { display: 'flex', 'align-items': 'center', 'justify-content': 'center' },
        cellRenderer: ReadActionCellRenderer,
        cellRendererParams: {
          onMarkAsRead: (id: number) => this.markAsRead(id),
        } as ReadActionCellRendererParams,
      },
      { field: 'type', headerName: 'Type', width: 80 },
      { field: 'subject', headerName: 'Subject', width: 200 },
      { field: 'body', headerName: 'Body', flex: 1, width: 200 },
      {
        headerName: 'Read',
        width: 160,
        filter: 'agDateColumnFilter',
        filterParams: {
          comparator: this.dateComparator,
        },
        valueGetter: (params) =>
          params.data?.readTimeUtc ? new Date(params.data.readTimeUtc) : undefined,
        valueFormatter: (params) => (params.value ? params.value.toLocaleString() : 'Unread'),
      },
      {
        headerName: 'Sent',
        width: 160,
        filter: 'agDateColumnFilter',
        filterParams: {
          comparator: this.dateComparator,
        },
        valueGetter: (params) =>
          params.data?.sentTimeUtc ? new Date(params.data.sentTimeUtc) : undefined,
        valueFormatter: (params) => (params.value ? params.value.toLocaleString() : ''),
      },
    ];
  });

  constructor() {
    effect(() => {
      this.fetchNotifications();
    });
  }

  protected onDateRangeSelected(event: { startDate: Date; endDate: Date }): void {
    this.startDate.set(event.startDate);
    this.endDate.set(event.endDate);
    this.filterDay.set(null);
  }

  protected onDaySelected(day: Date): void {
    this.filterDay.set(day);
  }

  protected clearFilter(): void {
    this.filterDay.set(null);
  }

  protected fetchNotifications(): void {
    const startMs = this.startDate().getTime();
    const endMs = this.endDate().getTime();

    this.isLoading.set(true);
    this.allNotifications.set([]);
    this.filterDay.set(null);

    this.notificationsService.getNotifications(startMs, endMs).subscribe({
      next: (data) => {
        this.allNotifications.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        console.error('Error fetching notifications', err);
        this.isLoading.set(false);
      },
    });
  }
}
