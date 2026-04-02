import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { PageComponent } from 'app/components/page/page';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { EMPTY, forkJoin } from 'rxjs';
import { catchError, finalize, tap } from 'rxjs/operators';
import {
  CategoryViewModel,
  ChartTypeViewModel,
  DashboardViewModel,
  DataPointViewModel,
  MetricViewModel,
  UnitOfMeasureViewModel,
  ValueTypeViewModel,
} from '../../dataDashboards/viewmodels';
import {
  EsgCategoryManagementComponent,
  EsgDashboardManagementComponent,
  EsgDashboardNavBar,
  EsgDataPointManagementComponent,
  EsgMetricManagementComponent,
  EsgValueTypeManagementComponent,
} from '../components';

type AdminTab = 'dataPoints' | 'categories' | 'metrics' | 'valueTypes' | 'dashboards';

@Component({
  selector: 'app-esg-dashboard-admin',
  imports: [
    PageComponent,
    EsgDashboardNavBar,
    EsgCategoryManagementComponent,
    EsgMetricManagementComponent,
    EsgValueTypeManagementComponent,
    EsgDataPointManagementComponent,
    EsgDashboardManagementComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page>
      <ng-template #navBar>
        <app-esg-dashboard-nav-bar [isAdmin]="isAdmin()" />
      </ng-template>
      @if (!isAdmin()) {
        <div class="alert alert-error">
          <span>You do not have permission to access this page.</span>
        </div>
      } @else {
        <div class="flex h-full flex-auto flex-col p-6">
          <div class="tabs-box mb-6 tabs">
            <button
              class="tab"
              [class.tab-active]="activeTab() === 'dashboards'"
              (click)="activeTab.set('dashboards')">
              Dashboards
            </button>
            <button
              class="tab"
              [class.tab-active]="activeTab() === 'dataPoints'"
              (click)="activeTab.set('dataPoints')">
              Data Points
            </button>
            <button
              class="tab"
              [class.tab-active]="activeTab() === 'categories'"
              (click)="activeTab.set('categories')">
              Categories
            </button>
            <button
              class="tab"
              [class.tab-active]="activeTab() === 'metrics'"
              (click)="activeTab.set('metrics')">
              Metrics
            </button>
            <!-- <button
              class="tab"
              [class.tab-active]="activeTab() === 'valueTypes'"
              (click)="activeTab.set('valueTypes')"
            >
              Value Types
            </button> -->
          </div>
          @switch (activeTab()) {
            @case ('dashboards') {
              <app-esg-dashboard-management
                [dashboards]="dashboards()"
                [metrics]="metrics()"
                [unitOfMeasures]="unitOfMeasures()"
                [dataPoints]="dataPoints()"
                [chartTypes]="chartTypes()"
                (refresh)="loadData()" />
            }
            @case ('dataPoints') {
              <app-esg-data-point-management
                [dataPoints]="dataPoints()"
                [metrics]="metrics()"
                [valueTypes]="valueTypes()"
                [unitOfMeasures]="unitOfMeasures()"
                [categories]="categories()"
                (refresh)="loadData()" />
            }
            @case ('categories') {
              <app-esg-category-management [categories]="categories()" (refresh)="loadData()" />
            }
            @case ('metrics') {
              <app-esg-metric-management
                [metrics]="metrics()"
                [categories]="categories()"
                [unitOfMeasures]="unitOfMeasures()"
                (refresh)="loadData()" />
            }
            @case ('valueTypes') {
              <app-esg-value-type-management [valueTypes]="valueTypes()" (refresh)="loadData()" />
            }
          }
        </div>
      }
    </app-page>
  `,
})
export class EsgDashboardAdminView implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly dataDashboardService = inject(DataDashboardService);
  private readonly telemetryContextService = inject(TelemetryContextService);

  protected readonly isAdmin = signal(false);
  protected readonly activeTab = signal<AdminTab>('dashboards');
  protected readonly categories = signal<CategoryViewModel[]>([]);
  protected readonly metrics = signal<MetricViewModel[]>([]);
  protected readonly valueTypes = signal<ValueTypeViewModel[]>([]);
  protected readonly unitOfMeasures = signal<UnitOfMeasureViewModel[]>([]);
  protected readonly dataPoints = signal<DataPointViewModel[]>([]);
  protected readonly dashboards = signal<DashboardViewModel[]>([]);
  protected readonly chartTypes = signal<ChartTypeViewModel[]>([]);
  protected readonly isLoading = signal(true);

  ngOnInit(): void {
    this.telemetryContextService.recordAction('submit', 'Loaded ESG Dashboard Admin View');
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('ESGDASHBOARD_ADMIN'));
      if (this.isAdmin()) {
        this.loadData();
      }
    });
  }

  protected loadData(): void {
    this.telemetryContextService.setOperationContext('EsgDashboard.Admin.LoadData', 'esgDashboard');
    this.telemetryContextService.recordAction('submit', 'Loaded ESG Dashboard Admin Data');
    this.isLoading.set(true);
    forkJoin([
      this.dataDashboardService.getCategories('ESG'),
      this.dataDashboardService.getMetrics('ESG'),
      this.dataDashboardService.getValueTypes('ESG'),
      this.dataDashboardService.getUnitOfMeasures(),
      this.dataDashboardService.getDataPoints('ESG'),
      this.dataDashboardService.getDashboards('ESG', true),
      this.dataDashboardService.getChartTypes(),
    ])
      .pipe(
        tap(
          ([
            categories,
            metrics,
            valueTypes,
            unitOfMeasures,
            dataPoints,
            dashboards,
            chartTypes,
          ]) => {
            this.categories.set(categories || []);
            this.metrics.set(metrics || []);
            this.valueTypes.set(valueTypes || []);
            this.unitOfMeasures.set(unitOfMeasures || []);
            this.dataPoints.set(dataPoints || []);
            this.dashboards.set(dashboards || []);

            const supportedTypes = ['bar', 'line', 'pie', 'scatter', 'mixed', 'gauge'];
            const filteredTypes = (chartTypes || []).filter((ct) => {
              const code = ct.code.trim().toLowerCase();
              return supportedTypes.some((t) => code.includes(t));
            });
            this.chartTypes.set(filteredTypes);
          },
        ),
        catchError((error) => {
          console.error('Failed to load admin data', error);
          return EMPTY;
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }
}
