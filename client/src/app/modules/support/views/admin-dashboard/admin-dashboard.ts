import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { ColDef } from 'ag-grid-enterprise';
import { Card } from 'app/components/card/card';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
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
  imports: [Card, PageComponent, SupportNavBar, Table, TrendingPanel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page>
      <ng-template #navBar>
        <app-support-nav-bar [isAdmin]="isAdmin()" />
      </ng-template>
      <div class="space-y-3">
        <div class="grid gap-2 lg:grid-cols-[3fr_2fr]">
          <app-card title="Recent Errors (Application Insights)">
            <app-table
              [columnDefs]="applicationInsightsErrorColumnDefs"
              [rowData]="applicationInsightsErrors()" />
          </app-card>
          <app-card title="Recent Usage Events">
            <app-table [columnDefs]="pageUsageColumnDefs" [rowData]="pageUsageEvents()" />
          </app-card>
        </div>
        <app-card title="Recent Issues (Custom Logs)">
          <app-table [columnDefs]="breakingLogColumnDefs" [rowData]="breakingLogs()" />
        </app-card>
        <div class="mt-3 grid gap-6">
          <app-trending-panel [showViewAll]="false" />
        </div>
      </div>
    </app-page>
  `,
})
export class AdminDashboard implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly errorCodeLookupService = inject(ErrorCodeLookupService);
  private readonly trendingErrorsService = inject(TrendingErrorsService);

  protected readonly isAdmin = signal(false);
  protected readonly articles = signal<SupportArticleListDto[]>([]);
  protected readonly mappings = signal<ErrorCodeMappingDto[]>([]);
  protected readonly applicationInsightsErrors = signal<RecentApplicationInsightsErrorDto[]>([]);
  protected readonly breakingLogs = signal<RecentBreakingClientLogDto[]>([]);
  protected readonly pageUsageEvents = signal<RecentPageUsageEventDto[]>([]);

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
        headerName: 'Message',
        field: 'message',
        flex: 2,
        minWidth: 250,
      },
      {
        headerName: 'Username',
        field: 'username',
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
      headerName: 'Username',
      field: 'username',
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
      minWidth: 110,
    },
    {
      headerName: 'Message',
      field: 'logMessage',
      flex: 2,
      minWidth: 300,
    },
    {
      headerName: 'Source',
      field: 'source',
      minWidth: 180,
    },
    {
      headerName: 'User',
      field: 'userName',
      minWidth: 140,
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

      if (this.isAdmin()) {
        this.loadDashboardData();
      }
    });
  }

  private loadDashboardData(): void {
    this.errorCodeLookupService.getAllMappings(false).subscribe({
      next: (mappings) => {
        this.mappings.set(mappings);
      },
      error: (error) => {
        console.error('Failed to load mappings:', error);
      },
    });

    this.trendingErrorsService.getMostRecentBreakingLogs().subscribe({
      next: (logs) => {
        this.breakingLogs.set(logs);
      },
      error: (error) => {
        console.error('Failed to load custom logs:', error);
        this.breakingLogs.set([]);
      },
    });

    this.trendingErrorsService.getMostRecentDiagnostics().subscribe({
      next: (diagnostics) => {
        this.applicationInsightsErrors.set(diagnostics.applicationInsightsErrors);
        this.pageUsageEvents.set(diagnostics.pageUsageEvents);
      },
      error: (error) => {
        console.error('Failed to load diagnostics:', error);
        this.applicationInsightsErrors.set([]);
        this.pageUsageEvents.set([]);
      },
    });
  }

  protected formatDateTime(value: string | number): string {
    return new Date(value).toLocaleString();
  }
}
