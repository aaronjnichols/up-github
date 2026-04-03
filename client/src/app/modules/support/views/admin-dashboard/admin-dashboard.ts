import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { ColDef, GridOptions } from 'ag-grid-enterprise';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { environment } from 'environments/environment';
import { SupportNavBar } from '../../components/support-nav-bar/support-nav-bar';
import { TrendingPanel } from '../../components/trending-panel/trending-panel';
import { ErrorCodeMappingDto } from '../../models/error-code-mapping.model';
import { SupportArticleListDto, SupportArticleStatus } from '../../models/support-article.model';
import { ErrorCodeLookupService } from '../../services/error-code-lookup-service';
import {
  RecentApplicationInsightsErrorDto,
  RecentBreakingClientLogDto,
  RecentPageUsageEventDto,
  TrendingErrorsService,
} from '../../services/trending-errors-service';

@Component({
  selector: 'app-admin-dashboard',
  imports: [Card, Icon, Modal, PageComponent, SupportNavBar, Table, TrendingPanel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page>
      <ng-template #navBar>
        <app-support-nav-bar />
      </ng-template>
      <div class="space-y-1">
        <app-card title="Recent Errors (Application Insights)">
          <div class="mb-1 flex justify-end">
            <button
              class="btn btn-ghost btn-xs"
              type="button"
              title="Expand table"
              aria-label="Expand table"
              (click)="openFullScreenTable('insights-table')">
              <app-icon iconCode="open_in_full" [size]="18" />
            </button>
          </div>
          <app-table
            id="insights-table"
            [columnDefs]="applicationInsightsErrorColumnDefs"
            [rowData]="applicationInsightsErrors()" />
        </app-card>
        <app-card title="Recent Usage Events">
          <div class="mb-1 flex justify-end">
            <button
              class="btn btn-ghost btn-xs"
              type="button"
              title="Expand table"
              aria-label="Expand table"
              (click)="openFullScreenTable('usage-table')">
              <app-icon iconCode="open_in_full" [size]="18" />
            </button>
          </div>
          <app-table
            id="usage-table"
            [columnDefs]="pageUsageColumnDefs"
            [rowData]="pageUsageEvents()" />
        </app-card>
        <app-card title="Recent Breaking Client Logs">
          <div class="mb-1 flex justify-end">
            <button
              class="btn btn-ghost btn-xs"
              type="button"
              title="Expand table"
              aria-label="Expand table"
              (click)="openFullScreenTable('breaking-table')">
              <app-icon iconCode="open_in_full" [size]="18" />
            </button>
          </div>
          <app-table
            id="breaking-table"
            [columnDefs]="breakingLogColumnDefs"
            [rowData]="breakingLogs()" />
        </app-card>
        <div class="mt-1 grid gap-6">
          <app-trending-panel [showViewAll]="false" [isAdmin]="isAdmin()" />
        </div>
      </div>
    </app-page>

    <app-modal
      [(visible)]="fullScreenVisible"
      [title]="fullScreenTitle()"
      height="Full"
      width="Full"
      (closed)="selectedTable.set(null)">
      @if (selectedTable() !== null) {
        <div class="h-[78vh] min-h-0">
          <app-table
            class="text-sm"
            [rowData]="fullScreenRowData()"
            [columnDefs]="fullScreenColDef()"
            [gridOptions]="denseGridOptions"
            [fullScreen]="true" />
        </div>
      }
    </app-modal>
  `,
})
export class AdminDashboard implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly errorCodeLookupService = inject(ErrorCodeLookupService);
  private readonly telemetryContextService = inject(TelemetryContextService);
  private readonly trendingErrorsService = inject(TrendingErrorsService);

  protected readonly isAdmin = signal(false);
  protected readonly articles = signal<SupportArticleListDto[]>([]);
  protected readonly mappings = signal<ErrorCodeMappingDto[]>([]);
  protected readonly applicationInsightsErrors = signal<RecentApplicationInsightsErrorDto[]>([]);
  protected readonly breakingLogs = signal<RecentBreakingClientLogDto[]>([]);
  protected readonly pageUsageEvents = signal<RecentPageUsageEventDto[]>([]);
  protected readonly fullScreenVisible = signal(false);
  protected readonly selectedTable = signal<
    'insights-table' | 'usage-table' | 'breaking-table' | null
  >(null);

  protected readonly applicationInsightsErrorColumnDefs: ColDef<RecentApplicationInsightsErrorDto>[] =
    [
      {
        headerName: 'Timestamp',
        field: 'timestamp',
        minWidth: 200,
        valueFormatter: (params) => this.formatDateTime(params.value as string),
        sort: 'desc',
      },
      {
        headerName: 'Source',
        field: 'source',
        minWidth: 140,
      },
      {
        headerName: 'Error Code',
        field: 'errorCode',
        minWidth: 100,
      },
      {
        headerName: 'Operation',
        field: 'operationName',
        minWidth: 180,
      },
      {
        headerName: 'Route',
        field: 'normalizedRoute',
        minWidth: 200,
      },
      {
        headerName: 'Trace',
        field: 'traceId',
        minWidth: 180,
      },
      {
        headerName: 'Request',
        field: 'requestId',
        minWidth: 180,
      },
      {
        headerName: 'Message',
        field: 'message',
        flex: 2,
        minWidth: 250,
      },
      {
        headerName: 'User',
        field: 'userDisplay',
        flex: 2,
        minWidth: 200,
      },
    ];

  protected readonly pageUsageColumnDefs: ColDef<RecentPageUsageEventDto>[] = [
    {
      headerName: 'Timestamp',
      field: 'timestamp',
      minWidth: 200,
      valueFormatter: (params) => this.formatDateTime(params.value as string),
      sort: 'desc',
    },
    {
      headerName: 'Event',
      field: 'eventName',
      minWidth: 130,
    },
    {
      headerName: 'User',
      field: 'userDisplay',
      minWidth: 150,
    },
    {
      headerName: 'Page',
      field: 'page',
      flex: 2,
      minWidth: 150,
    },
  ];

  protected readonly breakingLogColumnDefs: ColDef<RecentBreakingClientLogDto>[] = [
    {
      headerName: 'Timestamp',
      field: 'timestampUtc',
      minWidth: 200,
      valueFormatter: (params) => this.formatDateTime(params.value as number),
      sort: 'desc',
    },
    {
      headerName: 'Level',
      field: 'logLevel',
      minWidth: 100,
    },
    {
      headerName: 'Message',
      field: 'logMessage',
      flex: 2,
      minWidth: 300,
    },
    {
      headerName: 'Operation',
      field: 'operationName',
      minWidth: 150,
    },
    {
      headerName: 'Route',
      field: 'normalizedRoute',
      minWidth: 150,
    },
    {
      headerName: 'Error Code',
      field: 'errorCode',
      minWidth: 150,
    },
    {
      headerName: 'Source',
      field: 'source',
      minWidth: 150,
    },
    {
      headerName: 'TraceId',
      field: 'traceId',
      minWidth: 100,
    },
    {
      headerName: 'RequestId',
      field: 'requestId',
      minWidth: 150,
    },
    {
      headerName: 'User',
      field: 'userName',
      minWidth: 150,
    },
  ];

  protected readonly totalArticles = computed(() => this.articles().length);
  protected readonly publishedArticles = computed(
    () => this.articles().filter((a) => a.status === SupportArticleStatus.Published).length,
  );
  protected readonly archivedArticles = computed(
    () => this.articles().filter((a) => a.status === SupportArticleStatus.Archived).length,
  );
  protected readonly totalMappings = computed(() => this.mappings().length);

  ngOnInit(): void {
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('SUPPORT_ADMIN'));
      this.loadDashboardData();
    });
  }

  private loadDashboardData(): void {
    this.telemetryContextService.setOperationContext(
      'Support.Diagnostics.LoadDashboard',
      'support',
    );
    this.telemetryContextService.recordAction('submit', 'Loaded Support Dashboard Diagnostics');
    this.errorCodeLookupService.getAllMappings(false).subscribe({
      next: (mappings) => {
        this.mappings.set(mappings);
      },
      error: (error) => {
        console.error('Failed to load mappings:', error);
      },
    });

    this.trendingErrorsService.getMostRecentDiagnostics().subscribe({
      next: (diagnostics) => {
        this.applicationInsightsErrors.set(diagnostics.applicationInsightsErrors);
        this.breakingLogs.set(diagnostics.breakingClientLogs);
        this.pageUsageEvents.set(diagnostics.pageUsageEvents);
      },
      error: (error) => {
        console.error('Failed to load diagnostics:', error);
        if (this.isDevelopmentEnvironment()) {
          this.applicationInsightsErrors.set([]);
          this.pageUsageEvents.set([]);
          this.trendingErrorsService.getMostRecentBreakingLogs().subscribe({
            next: (logs) => {
              this.breakingLogs.set(logs);
            },
            error: (breakingLogError) => {
              console.error('Failed to load breaking logs:', breakingLogError);
              this.breakingLogs.set([]);
            },
          });
          return;
        }
        this.applicationInsightsErrors.set([]);
        this.breakingLogs.set([]);
        this.pageUsageEvents.set([]);
      },
    });
  }

  private isDevelopmentEnvironment(): boolean {
    return (environment.environmentName ?? '').trim().toLowerCase() === 'development';
  }

  protected formatDateTime(value: string | number): string {
    return new Date(value).toLocaleString();
  }

  protected openFullScreenTable(table: 'insights-table' | 'usage-table' | 'breaking-table'): void {
    this.selectedTable.set(table);
    this.fullScreenVisible.set(true);
  }

  protected readonly fullScreenTitle = computed(() => {
    switch (this.selectedTable()) {
      case 'insights-table':
        return `Application Insights Errors`;
      case 'usage-table':
        return `Page Usage Events`;
      case 'breaking-table':
        return `Breaking Client Logs`;
      default:
        return '';
    }
  });

  protected readonly fullScreenColDef = computed(() => {
    switch (this.selectedTable()) {
      case 'insights-table':
        return this.applicationInsightsErrorColumnDefs as ColDef<unknown>[];
      case 'usage-table':
        return this.pageUsageColumnDefs as ColDef<unknown>[];
      case 'breaking-table':
        return this.breakingLogColumnDefs as ColDef<unknown>[];
      default:
        return [];
    }
  });

  protected readonly fullScreenRowData = computed<unknown[]>(() => {
    switch (this.selectedTable()) {
      case 'insights-table':
        return this.applicationInsightsErrors() as unknown[];
      case 'usage-table':
        return this.pageUsageEvents() as unknown[];
      case 'breaking-table':
        return this.breakingLogs() as unknown[];
      default:
        return [];
    }
  });

  protected readonly denseGridOptions: GridOptions = {
    rowHeight: 36,
    headerHeight: 36,
    groupHeaderHeight: 36,
  };
}
