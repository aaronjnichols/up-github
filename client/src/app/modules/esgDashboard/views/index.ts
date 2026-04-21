import { CommonModule } from '@angular/common';
import { Component, computed, effect, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { DatePicker } from 'app/components/date-picker/date-picker';
import { PageComponent } from 'app/components/page/page';
import { TiptapUtils } from 'app/components/rich-text-editor/tiptap-utils';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { forkJoin, Observable, of } from 'rxjs';
import { catchError, finalize, switchMap } from 'rxjs/operators';
import {
  CardAggregationViewModel,
  CardTypeViewModel,
  CardViewModel,
  ChartMetricViewModel,
  ChartTypeViewModel,
  ChartViewModel,
  DashboardViewModel,
  DataPointViewModel,
  DateOptionViewModel,
  MetricViewModel,
  SectionViewModel,
  TableViewModel,
  UnitOfMeasureViewModel,
} from '../../dataDashboards/viewmodels';
import { CardPreviewComponent } from '../components/card-preview/card-preview';
import { ChartPreviewComponent } from '../components/chart-preview/chart-preview';
import { DateOptionDropdownComponent } from '../components/date-option-dropdown/date-option-dropdown';
import { EsgDashboardNavBar } from '../components/nav-bar';
import { SectionPreviewComponent } from '../components/section-preview/section-preview';
import { TablePreviewComponent } from '../components/table-preview/table-preview';
import { parseDateOnly, ResolvedDateRange } from '../utils/date-option-resolver';

@Component({
  selector: 'app-esg-dashboard',
  imports: [
    Button,
    Card,
    CardPreviewComponent,
    ChartPreviewComponent,
    CommonModule,
    DatePicker,
    EsgDashboardNavBar,
    PageComponent,
    RouterLink,
    SectionPreviewComponent,
    TablePreviewComponent,
    DateOptionDropdownComponent,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-esg-dashboard-nav-bar [isAdmin]="isAdmin()" />
      </ng-template>
      <div class="p-8">
        <div class="mx-auto flex max-w-7xl flex-col gap-4">
          @if (isLoading()) {
            <div class="flex items-center justify-center py-12">
              <span class="loading loading-lg loading-spinner"></span>
            </div>
          } @else if (dashboards().length === 0) {
            <app-card>
              <div class="text-center">
                <h3 class="mb-4 text-xl font-semibold">No Dashboards Available</h3>
                <p class="mb-6 text-base-content/70">
                  There are no dashboards configured yet.
                  @if (isAdmin()) {
                    Visit the Admin page to create your first dashboard.
                  } @else {
                    Contact an administrator to create dashboards.
                  }
                </p>
                @if (isAdmin()) {
                  <a [routerLink]="['/corporate-sustainability-dashboard/admin']">
                    <app-button text="Go to Admin" color="Primary" />
                  </a>
                }
              </div>
            </app-card>
          } @else {
            <div class="tabs-box tabs shadow-none">
              @for (dashboard of dashboards(); track dashboard.id) {
                <button
                  class="tab"
                  [class.tab-active]="selectedDashboardId() === dashboard.id"
                  (click)="selectDashboard(dashboard.id)">
                  {{ dashboard.name }}
                </button>
              }
            </div>

            @if (selectedDashboard()) {
              @if (dashboardDateOptions().length > 0) {
                <div class="flex justify-end pt-2">
                  <div class="w-full max-w-xs">
                    <label
                      for="dashboard-date-range"
                      class="mb-1 block text-xs font-medium opacity-60"
                      >Date Range</label
                    >
                    <app-date-option-dropdown
                      id="dashboard-date-range"
                      [options]="dashboardDateOptions()"
                      (selectionChange)="onDateRangeChange($event)" />
                  </div>
                </div>
              } @else if (selectedDashboard()?.showDateRangePicker) {
                <div class="grid grid-cols-2 gap-4 md:grid-cols-4">
                  <div class="md:col-start-3">
                    <label for="startDate" class="mb-2 block text-sm font-medium">Start Date</label>
                    <app-date-picker id="startDate" [(value)]="selectedStartDate" />
                  </div>
                  <div class="md:col-start-4">
                    <label for="endDate" class="mb-2 block text-sm font-medium">End Date</label>
                    <app-date-picker id="endDate" [(value)]="selectedEndDate" />
                  </div>
                </div>
              }
              @if (isLoadingCharts()) {
                <div class="flex items-center justify-center py-12">
                  <span class="loading loading-lg loading-spinner"></span>
                </div>
              } @else if (allDashboardContent().length === 0) {
                <app-card>
                  <div class="text-center">
                    <h4 class="mb-4 text-lg font-semibold">No Items Configured</h4>
                    <p class="mb-6 text-base-content/70">
                      This dashboard doesn't have any charts or cards yet.
                      @if (isAdmin()) {
                        Visit the Admin page to add items to this dashboard.
                      }
                    </p>
                    @if (isAdmin()) {
                      <a [routerLink]="['/corporate-sustainability-dashboard/admin']">
                        <app-button text="Go to Admin" color="Primary" />
                      </a>
                    }
                  </div>
                </app-card>
              } @else {
                <div [class]="'grid gap-6 ' + gridColumnsClass()">
                  @for (
                    item of allDashboardContent();
                    track item.id +
                      '-' +
                      (isSection(item)
                        ? 'section'
                        : isChart(item)
                          ? 'chart'
                          : isTable(item)
                            ? 'table'
                            : 'card')
                  ) {
                    @if (!isSection(item) && item.columnOffset > 0) {
                      <div [class]="getOffsetSpacerClass(item)"></div>
                    }

                    @if (isSection(item)) {
                      <div class="col-span-full">
                        <app-section-preview
                          [section]="item"
                          [cards]="cards()"
                          [charts]="charts()"
                          [tables]="tables()"
                          [chartTypes]="chartTypes()"
                          [cardTypes]="cardTypes()"
                          [chartMetrics]="chartMetrics()"
                          [cardAggregations]="cardAggregations()"
                          [dataPoints]="dataPoints()"
                          [dashboardRange]="sectionDashboardRange()"
                          [metricNamesMap]="metricNamesMap()"
                          [unitOfMeasuresMap]="unitOfMeasuresMap()"
                          (cardDownload)="downloadCardCsv($event)"
                          (chartDownload)="downloadChartCsv($event)" />
                      </div>
                    } @else if (isTable(item)) {
                      <div [class]="getColumnClasses(item)">
                        <app-table-preview
                          [content]="item.content"
                          [metricId]="item.metricId"
                          [dataPoints]="dataPoints()"
                          [columns]="item.columns ?? []"
                          [backgroundColor]="item.backgroundColor || 'bg-base-100'"
                          [borderStyle]="item.borderStyle ?? 'solid'"
                          [borderColor]="item.borderColor ?? 'border-base-content'"
                          [showBorder]="item.showBorder" />
                      </div>
                    } @else if (isChart(item)) {
                      <div [class]="getColumnClasses(item)">
                        <app-card
                          classes="relative h-full"
                          [hoverable]="false"
                          [shadowed]="false"
                          [backgroundColor]="getChartStyle(item).backgroundColor"
                          [textColor]="getChartStyle(item).textColor"
                          [borderColor]="getChartStyle(item).lineColor"
                          [bordered]="getChartStyle(item).showBorder ?? false"
                          [borderStyle]="getChartStyle(item).borderStyle">
                          <app-chart-preview
                            [chartType]="getChartTypeCode(item.chartTypeId)"
                            [content]="item.content"
                            [metrics]="getChartMetrics(item.id)"
                            [metricNames]="metricNamesMap()"
                            [unitOfMeasures]="unitOfMeasuresMap()"
                            [dataPoints]="dataPoints()"
                            [gaugeMin]="
                              (
                                getGaugeConfig(item) || {
                                  min: 0,
                                  max: 100,
                                  aggregationStrategy: 'latest',
                                }
                              ).min
                            "
                            [gaugeMax]="
                              (
                                getGaugeConfig(item) || {
                                  min: 0,
                                  max: 100,
                                  aggregationStrategy: 'latest',
                                }
                              ).max
                            "
                            [gaugeAggregationStrategy]="
                              (
                                getGaugeConfig(item) || {
                                  min: 0,
                                  max: 100,
                                  aggregationStrategy: 'latest',
                                }
                              ).aggregationStrategy
                            "
                            [pieAggregationStrategy]="
                              (
                                getGaugeConfig(item) || {
                                  min: 0,
                                  max: 100,
                                  aggregationStrategy: 'latest',
                                }
                              ).aggregationStrategy
                            "
                            [showPieAggregationStrategy]="getPieShowAggregationStrategy(item)"
                            [backgroundColor]="getChartStyle(item).backgroundColor"
                            [textColor]="getChartStyle(item).textColor"
                            [lineColor]="getChartStyle(item).lineColor" />
                          <div class="absolute right-1 bottom-1 z-10">
                            <app-button
                              color="Ghost"
                              icon="download"
                              text=""
                              size="ExtraSmall"
                              shape="Circle"
                              title="Download CSV"
                              classes="opacity-60 hover:opacity-95"
                              (click)="downloadChartCsv(item)" />
                          </div>
                        </app-card>
                      </div>
                    } @else if (isCard(item)) {
                      <div [class]="getColumnClasses(item)">
                        <app-card-preview
                          [isMetric]="getIsMetric(item.cardTypeId)"
                          [content]="item.content ?? null"
                          [aggregationStrategy]="getCardAggregationStrategy(item.id)"
                          [showAggregationStrategy]="item.showAggregationStrategy ?? true"
                          [dataPoints]="getCardDataPoints(item.metricId)"
                          [backgroundColor]="item.backgroundColor || 'bg-base-100'"
                          [borderStyle]="item.borderStyle || 'solid'"
                          [borderColor]="item.borderColor || 'border-base-content'"
                          [showBorder]="item.showBorder ?? true"
                          [prefix]="item.prefix || null"
                          [suffix]="item.suffix || null"
                          [metricTextSize]="item.metricTextSize || 'text-4xl'"
                          [metricTextColor]="item.metricTextColor || 'text-base-content'"
                          [metricContentJustify]="item.metricContentJustify"
                          [roundEnabled]="item.roundEnabled ?? false"
                          [roundMode]="item.roundMode ?? null"
                          [roundDecimalPlaces]="item.roundDecimalPlaces ?? null"
                          [showDownload]="getIsMetric(item.cardTypeId)"
                          (download)="downloadCardCsv(item)" />
                      </div>
                    }
                  }
                </div>
              }
            }
          }
        </div>
      </div>
    </app-page>
  `,
})
export class EsgDashboardIndex implements OnInit {
  private readonly currentUserService = inject(CurrentUserService);
  private readonly dataDashboardService = inject(DataDashboardService);
  private readonly telemetryContextService = inject(TelemetryContextService);

  protected readonly isAdmin = signal(false);
  protected readonly isLoading = signal(true);
  protected readonly isLoadingCharts = signal(false);
  protected readonly dashboards = signal<DashboardViewModel[]>([]);
  protected readonly selectedDashboardId = signal<number | null>(null);
  protected readonly charts = signal<ChartViewModel[]>([]);
  protected readonly cards = signal<CardViewModel[]>([]);
  protected readonly tables = signal<TableViewModel[]>([]);
  protected readonly sections = signal<SectionViewModel[]>([]);
  protected readonly dashboardDateOptions = signal<DateOptionViewModel[]>([]);
  protected readonly cardAggregations = signal<Map<number, string>>(new Map());
  protected readonly chartTypes = signal<ChartTypeViewModel[]>([]);
  protected readonly cardTypes = signal<CardTypeViewModel[]>([]);
  protected readonly chartMetrics = signal<ChartMetricViewModel[]>([]);
  protected readonly metrics = signal<MetricViewModel[]>([]);
  protected readonly unitOfMeasures = signal<UnitOfMeasureViewModel[]>([]);
  protected readonly dataPoints = signal<DataPointViewModel[]>([]);
  protected readonly selectedStartDate = signal<string>(
    this.formatDateToISO(this.getDefaultStartDate()),
  );
  protected readonly selectedEndDate = signal<string>(
    this.formatDateToISO(this.getDefaultEndDate()),
  );

  protected readonly selectedDashboard = computed(() => {
    const id = this.selectedDashboardId();
    return this.dashboards().find((d) => d.id === id) || null;
  });

  protected readonly activeDashboardRange = computed<ResolvedDateRange>(() => ({
    startDate: parseDateOnly(this.selectedStartDate()),
    endDate: parseDateOnly(this.selectedEndDate()),
  }));

  protected readonly sectionDashboardRange = computed<ResolvedDateRange | null>(() => {
    if (this.dashboardDateOptions().length > 0 || this.selectedDashboard()?.showDateRangePicker) {
      return this.activeDashboardRange();
    }

    return null;
  });

  protected readonly dashboardItems = computed(() => {
    const charts = this.charts();
    const cards = this.cards();
    const tables = this.tables();
    return [...charts, ...cards, ...tables].sort((a, b) => a.displayOrder - b.displayOrder);
  });

  protected readonly allDashboardContent = computed(() => {
    const charts = this.charts();
    const cards = this.cards();
    const tables = this.tables();
    const sections = this.sections();
    const rootLevelCharts = charts.filter((c) => c.sectionId === null);
    const rootLevelCards = cards.filter((c) => c.sectionId === null);
    const rootLevelTables = tables.filter((t) => t.sectionId === null);
    const allContent = [...rootLevelCharts, ...rootLevelCards, ...rootLevelTables, ...sections];
    return allContent.sort((a, b) => a.displayOrder - b.displayOrder);
  });

  protected readonly metricNamesMap = computed(() => {
    const map = new Map<number, string>();
    this.metrics().forEach((m) => map.set(m.id, m.name));
    return map;
  });

  protected readonly unitOfMeasuresMap = computed(() => {
    const unitOfMeasuresById = new Map(this.unitOfMeasures().map((u) => [u.id, u.name]));
    const map = new Map<number, string>();
    this.metrics().forEach((m) => {
      const unitName =
        m.unitOfMeasureId != null ? unitOfMeasuresById.get(m.unitOfMeasureId) : undefined;
      if (unitName) {
        map.set(m.id, unitName);
      }
    });
    return map;
  });

  protected readonly gridColumnsClass = computed(() => {
    const columnCount = this.selectedDashboard()?.columnCount || 2;
    const gridClasses: Record<number, string> = {
      1: 'grid-cols-1',
      2: 'grid-cols-1 md:grid-cols-2 lg:grid-cols-2',
      3: 'grid-cols-1 md:grid-cols-2 lg:grid-cols-3',
      4: 'grid-cols-1 md:grid-cols-2 lg:grid-cols-4',
      5: 'grid-cols-1 md:grid-cols-2 lg:grid-cols-5',
      6: 'grid-cols-1 md:grid-cols-2 lg:grid-cols-6',
    };
    return gridClasses[columnCount] || 'grid-cols-1 md:grid-cols-2 lg:grid-cols-2';
  });

  constructor() {
    effect(() => {
      const startDate = this.selectedStartDate();
      const endDate = this.selectedEndDate();
      this.dataDashboardService
        .getDataPoints('ESG', parseDateOnly(startDate), parseDateOnly(endDate))
        .subscribe((dataPoints) => {
          this.dataPoints.set(dataPoints);
        });
    });
  }

  ngOnInit() {
    this.telemetryContextService.recordAction('submit', 'Loaded ESG Dashboard View');
    this.currentUserService.getUser().subscribe((user) => {
      this.isAdmin.set(user.claims.includes('ESGDASHBOARD_ADMIN'));
      this.loadDashboards();
    });
  }

  protected loadDashboards(): void {
    this.telemetryContextService.setOperationContext(
      'EsgDashboard.Dashboard.LoadAll',
      'esgDashboard',
    );
    this.telemetryContextService.recordAction('submit', 'Loaded ESG Dashboards');
    this.isLoading.set(true);
    forkJoin([
      this.dataDashboardService.getDashboards('ESG'),
      this.dataDashboardService.getChartTypes(),
      this.dataDashboardService.getCardTypes(),
      this.dataDashboardService.getMetrics('ESG'),
      this.dataDashboardService.getUnitOfMeasures(),
      this.dataDashboardService.getDataPoints(
        'ESG',
        this.getDefaultStartDate(),
        this.getDefaultEndDate(),
      ),
    ])
      .pipe(
        catchError((error) => {
          console.error('Failed to load dashboards', error);
          return of([[], [], [], [], [], []]);
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe(([dashboards, chartTypes, cardTypes, metrics, unitOfMeasures, dataPoints]) => {
        this.dashboards.set([...dashboards].sort((a, b) => a.displayOrder - b.displayOrder));
        this.chartTypes.set(chartTypes);
        this.cardTypes.set(cardTypes);
        this.metrics.set(metrics);
        this.unitOfMeasures.set(unitOfMeasures);
        this.dataPoints.set(dataPoints);

        if (this.dashboards().length > 0) {
          this.selectedDashboardId.set(this.dashboards()[0].id);
          this.loadDashboardItems(this.dashboards()[0].id);
        }
      });
  }

  protected loadDashboardItems(dashboardId: number): void {
    this.telemetryContextService.setOperationContext(
      'EsgDashboard.Dashboard.LoadItems',
      'esgDashboard',
    );
    this.telemetryContextService.recordAction('submit', 'Loaded ESG Dashboard Items');
    this.isLoadingCharts.set(true);
    forkJoin({
      charts: this.dataDashboardService
        .getChartsByDashboard(dashboardId)
        .pipe(catchError(() => of([]))),
      cards: this.dataDashboardService
        .getCardsByDashboard(dashboardId)
        .pipe(catchError(() => of([]))),
      tables: this.dataDashboardService
        .getTablesByDashboard(dashboardId)
        .pipe(catchError(() => of([]))),
      sections: this.dataDashboardService
        .getSectionsByDashboard(dashboardId)
        .pipe(catchError(() => of([]))),
      dateOptions: this.dataDashboardService
        .getDateOptionsByDashboard(dashboardId)
        .pipe(catchError(() => of([]))),
    })
      .pipe(
        switchMap(({ charts, cards, tables, sections, dateOptions }) => {
          const sortedCharts = (charts || []).sort((a, b) => a.displayOrder - b.displayOrder);
          const sortedCards = (cards || []).sort((a, b) => a.displayOrder - b.displayOrder);
          const sortedTables = (tables || []).sort((a, b) => a.displayOrder - b.displayOrder);
          const sortedSections = (sections || []).sort((a, b) => a.displayOrder - b.displayOrder);
          this.charts.set(sortedCharts);
          this.cards.set(sortedCards);
          this.tables.set(sortedTables);
          this.sections.set(sortedSections);
          this.dashboardDateOptions.set(dateOptions || []);

          const requests: Observable<ChartMetricViewModel[] | CardAggregationViewModel | null>[] =
            [];

          if (sortedCharts.length > 0) {
            const metricRequests = sortedCharts.map((chart) =>
              this.dataDashboardService.getChartMetrics(chart.id).pipe(catchError(() => of([]))),
            );
            requests.push(...metricRequests);
          }

          if (sortedCards.length > 0) {
            const aggregationRequests = sortedCards.map((card) =>
              this.dataDashboardService
                .getCardAggregation(card.id)
                .pipe(catchError(() => of(null))),
            );
            requests.push(...aggregationRequests);
          }

          if (requests.length === 0) {
            return of([]);
          }

          return forkJoin(requests);
        }),
        catchError((error) => {
          console.error('Failed to load dashboard items', error);
          return of([]);
        }),
        finalize(() => this.isLoadingCharts.set(false)),
      )
      .subscribe((results) => {
        const cards = this.cards();
        const chartCount = this.charts().length;
        const chartMetrics = results.slice(0, chartCount) as ChartMetricViewModel[][];
        const cardAggregations = results.slice(chartCount) as (CardAggregationViewModel | null)[];

        this.chartMetrics.set(chartMetrics.flat());

        const aggregationMap = new Map<number, string>();
        cards.forEach((card, index) => {
          const aggregation = cardAggregations[index];
          if (aggregation && aggregation.aggregationType) {
            aggregationMap.set(card.id, aggregation.aggregationType);
          }
        });
        this.cardAggregations.set(aggregationMap);
      });
  }

  protected selectDashboard(dashboardId: number): void {
    this.telemetryContextService.recordAction('click', 'Selected ESG Dashboard');
    this.selectedDashboardId.set(dashboardId);
    this.dashboardDateOptions.set([]); // Reset date options until loaded
    this.loadDashboardItems(dashboardId);
  }

  protected onDateRangeChange(range: ResolvedDateRange): void {
    this.telemetryContextService.recordAction('apply-filter', 'Updated ESG Dashboard Date Range');
    this.selectedStartDate.set(this.formatDateToISO(range.startDate));
    this.selectedEndDate.set(this.formatDateToISO(range.endDate));
  }

  protected getChartTypeCode(chartTypeId: number): string {
    const chartType = this.chartTypes().find((ct) => ct.id === chartTypeId);
    if (!chartType) return 'bar';

    const code = chartType.code.toLowerCase().trim();
    if (code === 'bar') return 'bar';
    if (code === 'line') return 'line';
    if (code === 'pie') return 'pie';
    if (code === 'scatter') return 'scatter';
    if (code === 'mixed') return 'mixed';
    if (code === 'gauge') return 'gauge';

    return 'bar';
  }

  protected isChart(item: ChartViewModel | CardViewModel | TableViewModel): item is ChartViewModel {
    return 'chartTypeId' in item;
  }

  protected isCard(
    item: SectionViewModel | ChartViewModel | CardViewModel | TableViewModel,
  ): item is CardViewModel {
    return 'cardTypeId' in item;
  }

  protected isTable(
    item: SectionViewModel | ChartViewModel | CardViewModel | TableViewModel,
  ): item is TableViewModel {
    return !('columnCount' in item) && !('chartTypeId' in item) && !('cardTypeId' in item);
  }

  protected isSection(
    item: SectionViewModel | ChartViewModel | CardViewModel | TableViewModel,
  ): item is SectionViewModel {
    return 'columnCount' in item && 'isCollapsible' in item;
  }

  protected getColumnClasses(item: ChartViewModel | CardViewModel | TableViewModel): string {
    const isChart = 'chartTypeId' in item;
    const isCard = 'cardTypeId' in item;
    const maxColumns = this.getDashboardColumnCount();
    const columnSpan = isChart
      ? (item as ChartViewModel).columnSpan
      : isCard
        ? (item as CardViewModel).columnSpan
        : (item as TableViewModel).columnSpan;
    const effectiveColumnSpan = Math.min(Math.max(columnSpan || 1, 1), maxColumns);
    const classes: string[] = [];

    if (effectiveColumnSpan > 1) {
      const lgSpanClasses: Record<number, string> = {
        2: 'lg:col-span-2',
        3: 'lg:col-span-3',
        4: 'lg:col-span-4',
        5: 'lg:col-span-5',
        6: 'lg:col-span-6',
      };
      if (lgSpanClasses[effectiveColumnSpan]) {
        classes.push(lgSpanClasses[effectiveColumnSpan]);
      }

      const effectiveMdSpan = Math.min(effectiveColumnSpan, 2);
      if (effectiveMdSpan === 2) {
        classes.push('md:col-span-2');
      }
    }

    return classes.join(' ');
  }

  protected getOffsetSpacerClass(
    item: ChartViewModel | CardViewModel | SectionViewModel | TableViewModel,
  ): string {
    const maxColumns = this.getDashboardColumnCount();
    const offset = Math.min(Math.max(item.columnOffset || 0, 0), Math.max(maxColumns - 1, 0));
    if (offset <= 0) return 'hidden';

    const offsetClasses: Record<number, string> = {
      1: 'md:col-span-1 lg:col-span-1',
      2: 'md:col-span-2 lg:col-span-2',
      3: 'md:col-span-3 lg:col-span-3',
      4: 'md:col-span-4 lg:col-span-4',
      5: 'md:col-span-5 lg:col-span-5',
    };

    return `hidden md:block ${offsetClasses[offset] || ''}`;
  }

  private getDashboardColumnCount(): number {
    return Math.min(Math.max(this.selectedDashboard()?.columnCount || 2, 1), 6);
  }

  protected getCardTypeCode(cardTypeId: number): string {
    const type = this.cardTypes().find((t) => t.id === cardTypeId);
    return type ? type.code : '';
  }

  protected getCardTypeName(cardTypeId: number): string {
    const type = this.cardTypes().find((t) => t.id === cardTypeId);
    return type ? type.name : '';
  }

  protected getIsMetric(cardTypeId: number): boolean {
    const type = this.cardTypes().find((t) => t.id === cardTypeId);
    return type ? type.isMetric : true;
  }

  protected getCardAggregationStrategy(
    cardId: number,
  ): 'sum' | 'average' | 'min' | 'max' | 'count' | 'latest' | 'first' {
    const strategy = this.cardAggregations().get(cardId);
    const validStrategies = ['sum', 'average', 'min', 'max', 'count', 'latest', 'first'];
    return strategy && validStrategies.includes(strategy)
      ? (strategy as 'sum' | 'average' | 'min' | 'max' | 'count' | 'latest' | 'first')
      : 'average';
  }

  protected getCardDataPoints(metricId: number | null): DataPointViewModel[] {
    if (metricId === null) return [];
    return this.dataPoints().filter((dp) => dp.metricId === metricId);
  }

  protected getUnitName(metricId: number | null): string | null {
    if (metricId === null) return null;
    return this.unitOfMeasuresMap().get(metricId) || null;
  }

  protected getChartMetrics(chartId: number): ChartMetricViewModel[] {
    return this.chartMetrics()
      .filter((cm) => cm.chartId === chartId)
      .sort((a, b) => a.displayOrder - b.displayOrder);
  }

  protected downloadChartCsv(chart: ChartViewModel): void {
    if (typeof window === 'undefined') {
      return;
    }
    this.telemetryContextService.setOperationContext(
      'EsgDashboard.Chart.ExportCsv',
      'esgDashboard',
    );
    this.telemetryContextService.recordAction('submit', 'Exported ESG Chart CSV');
    const chartType = this.getChartTypeCode(chart.chartTypeId);
    const chartMetrics = this.getChartMetrics(chart.id);
    const metricNames = this.metricNamesMap();
    const unitOfMeasures = this.unitOfMeasuresMap();
    const metricIds = new Set(chartMetrics.map((m) => m.metricId));
    const chartDataPoints = this.dataPoints().filter((dp) => metricIds.has(dp.metricId));
    let csv: string;
    if (chartType === 'pie') {
      csv = this.buildPieCsv(chartMetrics, chartDataPoints, metricNames, unitOfMeasures);
    } else if (chartType === 'scatter') {
      csv = this.buildScatterCsv(chartDataPoints, metricNames, unitOfMeasures);
    } else {
      csv = this.buildTimeSeriesCsv(chartMetrics, chartDataPoints, metricNames, unitOfMeasures);
    }

    const fileName = this.makeSafeFilename(
      `${chart.title}-${this.selectedStartDate()}-${this.selectedEndDate()}.csv`,
    );
    this.triggerCsvDownload(csv, fileName);
  }

  protected downloadCardCsv(card: CardViewModel): void {
    if (typeof window === 'undefined' || card.metricId === null) {
      return;
    }
    this.telemetryContextService.setOperationContext('EsgDashboard.Card.ExportCsv', 'esgDashboard');
    this.telemetryContextService.recordAction('submit', 'Exported ESG Card CSV');
    const metricNames = this.metricNamesMap();
    const unitOfMeasures = this.unitOfMeasuresMap();
    const cardDataPoints = this.getCardDataPoints(card.metricId);

    const csv = this.buildTimeSeriesCsv(
      [
        {
          metricId: card.metricId,
          displayOrder: 0,
        } as ChartMetricViewModel,
      ],
      cardDataPoints,
      metricNames,
      unitOfMeasures,
    );

    const fileName = this.makeSafeFilename(
      `${card.title}-${this.selectedStartDate()}-${this.selectedEndDate()}.csv`,
    );
    this.triggerCsvDownload(csv, fileName);
  }

  private getDefaultStartDate(): Date {
    const now = new Date();
    const start = new Date(now.getFullYear(), now.getMonth() - 12, 1);
    return start;
  }

  private getDefaultEndDate(): Date {
    const now = new Date();
    const end = new Date(now.getFullYear(), now.getMonth() + 1, 0);
    return end;
  }

  private formatDateToISO(date: Date): string {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private buildTimeSeriesCsv(
    chartMetrics: ChartMetricViewModel[],
    dataPoints: DataPointViewModel[],
    metricNames: Map<number, string>,
    unitOfMeasures: Map<number, string>,
  ): string {
    const metricLabels = chartMetrics.map((m) => {
      const metricName = metricNames.get(m.metricId) || `Metric ${m.metricId}`;
      const unit = unitOfMeasures.get(m.metricId);
      return unit ? `${metricName} (${unit})` : metricName;
    });
    const allDates = [...new Set(dataPoints.map((dp) => dp.entryDateUtc))].sort((a, b) => a - b);
    const valueByMetricAndDate = new Map<string, string>();
    const metricHasTextValues = new Map<number, boolean>();
    for (const dp of dataPoints) {
      const hasTextValue = typeof dp.textValue === 'string' && dp.textValue.trim().length > 0;
      if (hasTextValue) {
        metricHasTextValues.set(dp.metricId, true);
      }
      valueByMetricAndDate.set(`${dp.metricId}:${dp.entryDateUtc}`, this.getCsvDataPointValue(dp));
    }
    const lines: string[] = [];
    lines.push(this.toCsvLine(['Date', ...metricLabels]));

    for (const dateUtcMs of allDates) {
      const dateLabel = this.formatUtcDateOnly(dateUtcMs);
      const rowValues = chartMetrics.map((m) => {
        const value = valueByMetricAndDate.get(`${m.metricId}:${dateUtcMs}`);
        if (value !== undefined) {
          return value;
        }
        return '';
      });
      lines.push(this.toCsvLine([dateLabel, ...rowValues]));
    }
    return lines.join('\r\n');
  }

  private buildScatterCsv(
    dataPoints: DataPointViewModel[],
    metricNames: Map<number, string>,
    unitOfMeasures: Map<number, string>,
  ): string {
    const sorted = [...dataPoints].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
    const lines: string[] = [];
    lines.push(this.toCsvLine(['Metric', 'Unit', 'EntryDate', 'Value']));
    for (const dp of sorted) {
      const metricName = metricNames.get(dp.metricId) || `Metric ${dp.metricId}`;
      const unit = unitOfMeasures.get(dp.metricId) ?? '';
      const entryDate = new Date(dp.entryDateUtc).toISOString();
      lines.push(this.toCsvLine([metricName, unit, entryDate, this.getCsvDataPointValue(dp)]));
    }
    return lines.join('\r\n');
  }

  private buildPieCsv(
    chartMetrics: ChartMetricViewModel[],
    dataPoints: DataPointViewModel[],
    metricNames: Map<number, string>,
    unitOfMeasures: Map<number, string>,
  ): string {
    const displayOrderByMetricId = new Map(chartMetrics.map((m) => [m.metricId, m.displayOrder]));
    const sorted = [...dataPoints].sort((a, b) => {
      const aOrder = displayOrderByMetricId.get(a.metricId) ?? Number.MAX_SAFE_INTEGER;
      const bOrder = displayOrderByMetricId.get(b.metricId) ?? Number.MAX_SAFE_INTEGER;
      if (aOrder !== bOrder) return aOrder - bOrder;
      if (a.metricId !== b.metricId) return a.metricId - b.metricId;
      return a.entryDateUtc - b.entryDateUtc;
    });

    const lines: string[] = [];
    lines.push(this.toCsvLine(['Metric', 'Unit', 'EntryDate', 'Value']));

    for (const dp of sorted) {
      const metricName = metricNames.get(dp.metricId) || `Metric ${dp.metricId}`;
      const unit = unitOfMeasures.get(dp.metricId) ?? '';
      const entryDate = new Date(dp.entryDateUtc).toISOString();
      lines.push(this.toCsvLine([metricName, unit, entryDate, this.getCsvDataPointValue(dp)]));
    }
    return lines.join('\r\n');
  }

  private toCsvLine(values: string[]): string {
    return values.map((value) => this.escapeCsv(value)).join(',');
  }

  private escapeCsv(value: string): string {
    const needsQuotes = /[",\n\r]/.test(value);
    const escaped = value.replace(/"/g, '""');
    return needsQuotes ? `"${escaped}"` : escaped;
  }

  private triggerCsvDownload(csv: string, fileName: string): void {
    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    try {
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = fileName;
      document.body.appendChild(anchor);
      anchor.click();
      anchor.remove();
    } finally {
      URL.revokeObjectURL(url);
    }
  }

  private makeSafeFilename(fileName: string): string {
    const trimmed = fileName.trim();
    const safe = trimmed.replace(/[\\/:*?"<>|]+/g, '-').replace(/\s+/g, ' ');
    return safe.length > 0 ? safe : 'chart-data.csv';
  }

  private formatUtcDateOnly(utcMs: number): string {
    const date = new Date(utcMs);
    const year = date.getUTCFullYear();
    const month = String(date.getUTCMonth() + 1).padStart(2, '0');
    const day = String(date.getUTCDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private getCsvDataPointValue(dataPoint: DataPointViewModel): string {
    if (typeof dataPoint.textValue === 'string' && dataPoint.textValue.trim().length > 0) {
      return TiptapUtils.getPlainText(dataPoint.textValue);
    }
    return dataPoint.numericValue != null ? String(dataPoint.numericValue) : '';
  }

  protected getGaugeConfig(chart: ChartViewModel): {
    min: number;
    max: number;
    aggregationStrategy: 'sum' | 'average' | 'latest' | 'first';
  } | null {
    if (!chart.configurationJson) {
      return null;
    }
    try {
      const config = JSON.parse(chart.configurationJson);
      const min =
        typeof config.min === 'number'
          ? config.min
          : typeof config.min === 'string'
            ? Number(config.min)
            : 0;
      const max =
        typeof config.max === 'number'
          ? config.max
          : typeof config.max === 'string'
            ? Number(config.max)
            : 100;
      const aggregationStrategy = config.aggregationStrategy || 'latest';
      return { min, max, aggregationStrategy };
    } catch {
      return null;
    }
  }

  protected getPieShowAggregationStrategy(chart: ChartViewModel): boolean {
    if (!chart.configurationJson) {
      return true;
    }
    try {
      const config = JSON.parse(chart.configurationJson);
      return config.showPieAggregationStrategy !== false;
    } catch {
      return true;
    }
  }

  protected getChartStyle(chart: ChartViewModel): {
    backgroundColor?: string;
    textColor?: string;
    lineColor?: string;
    showBorder?: boolean;
    borderStyle?: string;
  } {
    if (!chart.configurationJson) return {};
    try {
      const config = JSON.parse(chart.configurationJson);
      return {
        backgroundColor: config.backgroundColor,
        textColor: config.textColor,
        lineColor: config.lineColor,
        showBorder: config.showBorder,
        borderStyle: config.borderStyle,
      };
    } catch {
      return {};
    }
  }
}
