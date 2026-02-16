import { DatePipe, DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  ViewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ColDef, GridOptions, ValueFormatterParams, ValueGetterParams } from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { DateRangePicker } from 'app/components/date-range-picker/date-range-picker';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { Table } from 'app/components/table/table';
import { TextArea } from 'app/components/textarea/textarea';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { NotificationFullViewModel } from 'app/services/notifications/notification.viewmodel';
import { NotificationsService } from 'app/services/notifications/notifications.service';
import { endOfWeek, isSameDay, startOfWeek } from 'date-fns';
import { NotificationsChart } from '../components/notifications-chart';
import { NotificationsNavBar } from '../components/notifications-nav-bar';

@Component({
  selector: 'app-notifications-admin',
  imports: [
    Button,
    Card,
    DatePipe,
    DateRangePicker,
    DecimalPipe,
    DropDown,
    Icon,
    InputText,
    Modal,
    NotificationsChart,
    NotificationsNavBar,
    PageComponent,
    ReactiveFormsModule,
    RichTextEditor,
    Table,
    TextArea,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page>
      <ng-template #navBar>
        <app-notifications-nav-bar [isAdmin]="isNavigationAdmin()" [showAllNotifications]="true">
          <app-button
            icon="add"
            text="Add"
            size="Small"
            color="Primary"
            (click)="showCreateModal.set(true)" />
        </app-notifications-nav-bar>
      </ng-template>

      <div class="flex h-full flex-auto flex-col gap-4">
        <app-card>
          <app-notifications-chart
            [notifications]="allNotifications()"
            [startDate]="startDate()"
            [endDate]="endDate()"
            (daySelected)="onDaySelected($event)" />
        </app-card>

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

      <app-modal
        [(visible)]="showCreateModal"
        title="Create New Notification"
        width="Large"
        (closed)="onModalClosed()">
        @if (showCreateModal()) {
          <form [formGroup]="createForm" class="flex flex-col gap-4">
            <app-dropdown
              label="Channel"
              [items]="channelOptions"
              [selectedItem]="selectedChannel()"
              (selectionChange)="onChannelChange($event)">
              <ng-template #selected let-item>
                <span>{{ item.label }}</span>
              </ng-template>
              <ng-template #item let-item>
                <div class="flex items-center gap-2 p-2">
                  <span>{{ item.label }}</span>
                </div>
              </ng-template>
            </app-dropdown>

            <app-input-text
              label="Recipient (Username/Email)"
              [formControl]="createForm.controls.recipient"
              placeholder="e.g. user@example.com" />

            <app-input-text label="Subject" [formControl]="createForm.controls.title" />

            @if (selectedChannel().value === 'Email') {
              <app-rich-text-editor
                #richTextEditor
                label="Body"
                [formControl]="createForm.controls.body" />
            } @else {
              <app-textarea label="Body" [formControl]="createForm.controls.body" />
            }

            <div class="grid grid-cols-2 gap-4">
              <app-dropdown
                label="Priority"
                [items]="priorityOptions"
                [selectedItem]="selectedPriority()"
                (selectionChange)="onPriorityChange($event)">
                <ng-template #selected let-item>
                  <span>{{ item.label }}</span>
                </ng-template>
                <ng-template #item let-item>
                  <div class="flex items-center gap-2 p-2">
                    <span>{{ item.label }}</span>
                  </div>
                </ng-template>
              </app-dropdown>

              @if (selectedChannel().value === 'InApp') {
                <app-dropdown
                  label="In-App Level"
                  [items]="notificationLevelOptions"
                  [selectedItem]="selectedLevel()"
                  (selectionChange)="onLevelChange($event)">
                  <ng-template #selected let-item>
                    <span>{{ item.label }}</span>
                  </ng-template>
                  <ng-template #item let-item>
                    <div class="flex items-center gap-2 p-2">
                      <span>{{ item.label }}</span>
                    </div>
                  </ng-template>
                </app-dropdown>
              }
            </div>
          </form>

          <ng-template #footer>
            <div class="flex justify-end gap-2">
              <app-button text="Cancel" color="Default" (click)="showCreateModal.set(false)" />
              <app-button
                text="Create"
                color="Primary"
                [disabled]="createForm.invalid || isSaving()"
                (click)="createNotification()" />
            </div>
          </ng-template>
        }
      </app-modal>
    </app-page>
  `,
})
export class NotificationsAdmin {
  private readonly notificationsService = inject(NotificationsService);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly toastService = inject(ToastService);
  @ViewChild('richTextEditor') protected readonly richTextEditor?: RichTextEditor;

  private readonly user = toSignal(this.currentUserService.getUser());

  readonly startDate = signal<Date>(startOfWeek(new Date()));
  readonly endDate = signal<Date>(endOfWeek(new Date()));
  readonly allNotifications = signal<NotificationFullViewModel[]>([]);
  readonly isLoading = signal<boolean>(false);
  readonly filterDay = signal<Date | null>(null);

  readonly showCreateModal = signal(false);
  readonly isSaving = signal(false);

  protected readonly channelOptions = [
    { label: 'In-App', value: 'InApp' },
    { label: 'Email', value: 'Email' },
  ];

  protected readonly notificationLevelOptions = [
    { label: 'Info', value: 0 },
    { label: 'Success', value: 1 },
    { label: 'Warning', value: 2 },
    { label: 'Error', value: 3 },
  ];

  protected readonly priorityOptions = [
    { label: 'Normal', value: 0 },
    { label: 'High', value: 1 },
    { label: 'Critical', value: 2 },
  ];

  readonly selectedChannel = signal(this.channelOptions[0]);
  readonly selectedLevel = signal(this.notificationLevelOptions[0]);
  readonly selectedPriority = signal(this.priorityOptions[0]);

  protected readonly createForm = new FormGroup({
    recipient: new FormControl('', { validators: [Validators.required], nonNullable: true }),
    title: new FormControl('', { validators: [Validators.required], nonNullable: true }),
    body: new FormControl('', { validators: [Validators.required], nonNullable: true }),
  });

  readonly filteredNotifications = computed(() => {
    const day = this.filterDay();
    if (!day) return this.allNotifications();
    return this.allNotifications().filter((n: NotificationFullViewModel) =>
      isSameDay(new Date(n.createdUtc), day),
    );
  });

  readonly notificationSummary = computed(() => {
    const notifications = this.filteredNotifications();
    const total = notifications.length;
    const typeBreakdown = notifications.reduce(
      (acc: Record<string, number>, n: NotificationFullViewModel) => {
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

  protected readonly columnDefs = computed<ColDef<NotificationFullViewModel>[]>(() => {
    return [
      { field: 'type', headerName: 'Type', width: 80 },
      {
        field: 'senderIdentifier',
        headerName: 'Sender',
        width: 150,
      },
      { field: 'recipient', headerName: 'Recipient', width: 200 },
      { field: 'subject', headerName: 'Subject', width: 200 },
      { field: 'isHtml', headerName: 'HTML', width: 80 },
      { field: 'body', headerName: 'Body', flex: 1, width: 200 },
      { field: 'status', headerName: 'Status', width: 100 },
      { field: 'errorMessage', headerName: 'Error Message', flex: 1, minWidth: 200 },
      {
        headerName: 'Read',
        width: 160,
        filter: 'agDateColumnFilter',
        filterParams: {
          comparator: this.dateComparator,
        },
        valueGetter: (params: ValueGetterParams<NotificationFullViewModel>) =>
          params.data?.readTimeUtc ? new Date(params.data.readTimeUtc) : undefined,
        valueFormatter: (params: ValueFormatterParams<NotificationFullViewModel>) =>
          params.value ? (params.value as Date).toLocaleString() : 'Unread',
      },
      {
        headerName: 'Created',
        width: 160,
        filter: 'agDateColumnFilter',
        filterParams: {
          comparator: this.dateComparator,
        },
        valueGetter: (params: ValueGetterParams<NotificationFullViewModel>) =>
          params.data?.createdUtc ? new Date(params.data.createdUtc) : undefined,
        valueFormatter: (params: ValueFormatterParams<NotificationFullViewModel>) =>
          params.value ? (params.value as Date).toLocaleString() : '',
      },
      {
        headerName: 'Sent',
        width: 160,
        filter: 'agDateColumnFilter',
        filterParams: {
          comparator: this.dateComparator,
        },
        valueGetter: (params: ValueGetterParams<NotificationFullViewModel>) =>
          params.data?.sentTimeUtc ? new Date(params.data.sentTimeUtc) : undefined,
        valueFormatter: (params: ValueFormatterParams<NotificationFullViewModel>) =>
          params.value ? (params.value as Date).toLocaleString() : '',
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

  protected onChannelChange(option: { label: string; value: string }): void {
    this.selectedChannel.set(option);
  }

  protected onLevelChange(option: { label: string; value: number }): void {
    this.selectedLevel.set(option);
  }

  protected onPriorityChange(option: { label: string; value: number }): void {
    this.selectedPriority.set(option);
  }

  protected onModalClosed(): void {
    this.createForm.reset();
    this.selectedChannel.set(this.channelOptions[0]);
    this.selectedLevel.set(this.notificationLevelOptions[0]);
    this.selectedPriority.set(this.priorityOptions[0]);
  }

  protected createNotification(): void {
    if (this.createForm.invalid) return;

    this.isSaving.set(true);
    const formValue = this.createForm.getRawValue();
    let body = formValue.body;

    if (this.selectedChannel().value === 'Email' && this.richTextEditor) {
      body = this.richTextEditor.getHTML();
    }

    this.notificationsService
      .createNotification({
        recipient: formValue.recipient,
        title: formValue.title,
        body: body,
        channel: this.selectedChannel().value,
        type: this.selectedLevel().value,
        priority: this.selectedPriority().value,
        isHtml: this.selectedChannel().value === 'Email',
      })
      .subscribe({
        next: () => {
          this.isSaving.set(false);
          this.showCreateModal.set(false);
          this.toastService.success('Notification created successfully');
          this.fetchNotifications();
        },
        error: (err: unknown) => {
          this.isSaving.set(false);
          this.toastService.error('Failed to create notification');
          console.error('Error creating notification', err);
        },
      });
  }

  protected fetchNotifications(): void {
    const startMs = this.startDate().getTime();
    const endMs = this.endDate().getTime();

    this.isLoading.set(true);
    this.allNotifications.set([]);
    this.filterDay.set(null);

    this.notificationsService.getAllNotifications(startMs, endMs).subscribe({
      next: (data: NotificationFullViewModel[]) => {
        this.allNotifications.set(data);
        this.isLoading.set(false);
      },
      error: (err: unknown) => {
        console.error('Error fetching notifications', err);
        this.isLoading.set(false);
      },
    });
  }
}
