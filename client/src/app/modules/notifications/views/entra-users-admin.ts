import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import {
  ColDef,
  GridApi,
  GridOptions,
  GridReadyEvent,
  ValueFormatterParams,
} from 'ag-grid-enterprise';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { ToastService } from 'app/components/toast/toast.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { EntraUserViewModel } from 'app/services/notifications/notification.viewmodel';
import { NotificationsService } from 'app/services/notifications/notifications.service';
import { EntraUserAvatarCellRenderer } from '../components/entra-user-avatar-cell-renderer';
import {
  EntraUserRefreshCellRenderer,
  EntraUserRefreshCellRendererParams,
} from '../components/entra-user-refresh-cell-renderer';
import { NotificationsNavBar } from '../components/notifications-nav-bar';

@Component({
  selector: 'app-entra-users-admin',
  imports: [
    Button,
    Card,
    DecimalPipe,
    FormsModule,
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
          <div class="mb-4 flex items-center justify-between">
            <div class="flex items-center gap-3">
              <h2 class="text-lg font-semibold text-base-content">Entra Users</h2>
              @if (!isLoading()) {
                <div class="badge badge-ghost">{{ users().length | number }} users</div>
              }
            </div>
            <div class="flex items-center gap-2">
              <input
                type="text"
                placeholder="Quick filter..."
                class="input-bordered input input-sm w-64"
                [ngModel]="quickFilter()"
                (ngModelChange)="onQuickFilterChange($event)" />
              <app-button
                icon="refresh"
                text="Reload"
                size="Small"
                [disabled]="isLoading()"
                (click)="fetchUsers()" />
            </div>
          </div>

          @if (isLoading()) {
            <div class="flex h-64 items-center justify-center">
              <span class="loading loading-spinner text-primary"></span>
            </div>
          } @else if (users().length > 0) {
            <app-table
              class="flex flex-auto flex-col"
              [rowData]="users()"
              [columnDefs]="columnDefs"
              [gridOptions]="gridOptions"
              [fullScreen]="true"
              (gridReadyEvent)="onGridReady($event)" />
          } @else {
            <div
              class="flex h-64 flex-col items-center justify-center gap-2 rounded-lg border-2 border-dashed border-base-content/10 bg-base-200/30">
              <app-icon iconCode="group" [size]="64" class="text-base-content/20" />
              <div class="text-center">
                <h3 class="text-lg font-medium text-base-content/70">No Users</h3>
                <p class="text-sm text-base-content/50">No Entra users found in the system.</p>
              </div>
            </div>
          }
        </app-card>
      </div>
    </app-page>
  `,
})
export class EntraUsersAdmin {
  private readonly notificationsService = inject(NotificationsService);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly toastService = inject(ToastService);

  private readonly user = toSignal(this.currentUserService.getUser());

  readonly users = signal<EntraUserViewModel[]>([]);
  readonly isLoading = signal(false);
  readonly quickFilter = signal('');
  private readonly refreshingUserIds = signal<Set<number>>(new Set());
  private gridApi: GridApi | null = null;

  protected readonly isNavigationAdmin = computed(
    () => this.user()?.claims.includes('NAVIGATIONROUTE_ADMIN') ?? false,
  );

  protected readonly gridOptions: GridOptions = {
    getRowId: (params) => params.data.id.toString(),
  };

  protected readonly columnDefs: ColDef<EntraUserViewModel>[] = [
    {
      headerName: '',
      colId: 'avatar',
      width: 72,
      minWidth: 72,
      maxWidth: 72,
      flex: 0,
      resizable: false,
      sortable: false,
      filter: false,
      pinned: 'left',
      cellClass: 'flex items-center justify-center',
      cellRenderer: EntraUserAvatarCellRenderer,
    },
    {
      headerName: '',
      colId: 'refresh',
      width: 64,
      minWidth: 64,
      maxWidth: 64,
      flex: 0,
      resizable: false,
      sortable: false,
      filter: false,
      pinned: 'right',
      cellClass: 'flex items-center justify-center',
      cellRenderer: EntraUserRefreshCellRenderer,
      cellRendererParams: {
        isRefreshing: (id: number) => this.refreshingUserIds().has(id),
        onRefresh: (user: EntraUserViewModel) => this.refreshUser(user),
      } as EntraUserRefreshCellRendererParams,
    },
    { field: 'displayName', headerName: 'Display Name', width: 200, minWidth: 160 },
    { field: 'email', headerName: 'Email', width: 250, minWidth: 220 },
    { field: 'jobTitle', headerName: 'Job Title', width: 180, minWidth: 180 },
    { field: 'department', headerName: 'Department', width: 150, minWidth: 160 },
    { field: 'officeLocation', headerName: 'Office', width: 150, minWidth: 150 },
    { field: 'userPrincipalName', headerName: 'UPN', width: 250, minWidth: 220 },
    {
      field: 'lastSyncedUtc',
      headerName: 'Last Synced',
      width: 180,
      minWidth: 170,
      valueFormatter: (params: ValueFormatterParams<EntraUserViewModel>) =>
        params.value && params.value > 0 ? new Date(params.value).toLocaleString() : 'Never',
    },
    {
      field: 'createdUtc',
      headerName: 'Created',
      width: 180,
      minWidth: 170,
      valueFormatter: (params: ValueFormatterParams<EntraUserViewModel>) =>
        params.value ? new Date(params.value).toLocaleString() : '',
    },
  ];

  constructor() {
    this.fetchUsers();
  }

  protected onGridReady(event: GridReadyEvent): void {
    this.gridApi = event.api;
  }

  protected onQuickFilterChange(value: string): void {
    this.quickFilter.set(value);
    this.gridApi?.setGridOption('quickFilterText', value);
  }

  protected fetchUsers(): void {
    this.isLoading.set(true);
    this.users.set([]);

    this.notificationsService.getEntraUsers().subscribe({
      next: (data) => {
        this.users.set(data);
        this.isLoading.set(false);
      },
      error: (err: unknown) => {
        console.error('Error fetching Entra users', err);
        this.toastService.error('Failed to load Entra users');
        this.isLoading.set(false);
      },
    });
  }

  private refreshUser(user: EntraUserViewModel): void {
    this.refreshingUserIds.update((ids) => new Set([...ids, user.id]));
    this.refreshRefreshActionCell(user.id);

    this.notificationsService.refreshEntraUser(user.id).subscribe({
      next: () => {
        this.toastService.success(`Refreshed ${user.displayName}`);
        this.refreshingUserIds.update((ids) => {
          const next = new Set(ids);
          next.delete(user.id);
          return next;
        });
        this.refreshRefreshActionCell(user.id);
        this.notificationsService.getEntraUsers().subscribe({
          next: (data) => this.users.set(data),
        });
      },
      error: (err: unknown) => {
        console.error('Error refreshing user', err);
        this.toastService.error(`Failed to refresh ${user.displayName}`);
        this.refreshingUserIds.update((ids) => {
          const next = new Set(ids);
          next.delete(user.id);
          return next;
        });
        this.refreshRefreshActionCell(user.id);
      },
    });
  }

  private refreshRefreshActionCell(userId: number): void {
    const rowNode = this.gridApi?.getRowNode(userId.toString());
    if (!rowNode || !this.gridApi) return;
    this.gridApi.refreshCells({
      rowNodes: [rowNode],
      columns: ['refresh'],
      force: true,
    });
  }
}
