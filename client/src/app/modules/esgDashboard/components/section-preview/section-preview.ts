import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { JSONContent } from '@tiptap/core';
import { Button } from 'app/components/button/button';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import {
  CardViewModel,
  ChartMetricViewModel,
  ChartTypeViewModel,
  ChartViewModel,
  DataPointViewModel,
  DateOptionViewModel,
  SectionViewModel,
  TableViewModel,
} from '../../../dataDashboards/viewmodels';
import {
  isDateRangeWithinRange,
  resolveDateOption,
  ResolvedDateRange,
} from '../../utils/date-option-resolver';
import { CardPreviewComponent } from '../card-preview/card-preview';
import { ChartPreviewComponent } from '../chart-preview/chart-preview';
import { DateOptionDropdownComponent } from '../date-option-dropdown/date-option-dropdown';
import { TablePreviewComponent } from '../table-preview/table-preview';

@Component({
  selector: 'app-section-preview',
  imports: [
    Button,
    Card,
    CardPreviewComponent,
    ChartPreviewComponent,
    CommonModule,
    Icon,
    RichTextEditor,
    TablePreviewComponent,
    DateOptionDropdownComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col' },
  template: `
    <div
      class="min-h-16"
      [class]="containerClasses()"
      [style.border-style]="section().borderStyle || 'solid'">
      @if (section().content || section().isCollapsible) {
        <div class="grid min-h-8 grid-cols-[minmax(0,1fr)_auto_minmax(0,1fr)] items-center gap-4">
          <div></div>
          <div class="min-w-0 px-4 text-center">
            @if (section().content) {
              <div [class]="contentClass()">
                <app-rich-text-editor
                  [value]="parsedContent()"
                  [readOnly]="true"
                  [showToolbarInReadonly]="false"
                  [showFooter]="false"
                  [noPadding]="true"
                  [disableContrastHighlight]="true"
                  [minHeight]="0"
                  class="block" />
              </div>
            }
          </div>
          <div
            class="flex items-center gap-4 self-start justify-self-end"
            [class.pr-12]="section().isCollapsible">
            @if (showSectionDatePicker()) {
              <div class="w-48">
                <app-date-option-dropdown
                  [options]="availableSectionDateOptions()"
                  [disabled]="isSectionDatePickerDisabled()"
                  [controlSize]="40"
                  [placeholder]="sectionDatePickerPlaceholder()"
                  (selectionChange)="onDateRangeChange($event)" />
              </div>
            }
            @if (section().isCollapsible) {
              <button type="button" [class]="buttonClass()" (click)="toggleCollapse()">
                <app-icon
                  iconCode="expand_more"
                  class="transition-transform duration-300"
                  [class.rotate-180]="!isCollapsed()" />
              </button>
            }
          </div>
        </div>
      }

      @if (!isCollapsed()) {
        <div [class]="'grid gap-4 ' + gridColumnsClass()">
          @for (
            item of sectionItems();
            track item.id + '-' + (isChart(item) ? 'chart' : isTable(item) ? 'table' : 'card')
          ) {
            @if (item.columnOffset > 0) {
              <div [class]="getOffsetSpacerClass(item)"></div>
            }

            @if (isChart(item)) {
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
                    [dataPoints]="effectiveDataPoints()"
                    [gaugeMin]="
                      (getGaugeConfig(item) || { min: 0, max: 100, aggregationStrategy: 'latest' })
                        .min
                    "
                    [gaugeMax]="
                      (getGaugeConfig(item) || { min: 0, max: 100, aggregationStrategy: 'latest' })
                        .max
                    "
                    [gaugeAggregationStrategy]="
                      (getGaugeConfig(item) || { min: 0, max: 100, aggregationStrategy: 'latest' })
                        .aggregationStrategy
                    "
                    [pieAggregationStrategy]="
                      (getGaugeConfig(item) || { min: 0, max: 100, aggregationStrategy: 'latest' })
                        .aggregationStrategy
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
                      (click)="chartDownload.emit(item)" />
                  </div>
                </app-card>
              </div>
            } @else if (isTable(item)) {
              <div [class]="getColumnClasses(item)">
                <app-table-preview
                  [content]="item.content"
                  [metricId]="item.metricId"
                  [dataPoints]="effectiveDataPoints()"
                  [columns]="item.columns ?? []"
                  [backgroundColor]="item.backgroundColor ?? 'transparent'"
                  [borderStyle]="item.borderStyle ?? 'solid'"
                  [borderColor]="item.borderColor ?? 'border-base-content'"
                  [showBorder]="item.showBorder" />
              </div>
            } @else {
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
                  (download)="cardDownload.emit(item)" />
              </div>
            }
          }
        </div>
      }
    </div>
  `,
})
export class SectionPreviewComponent {
  readonly section = input.required<SectionViewModel>();
  /** Cards assigned to this section for preview rendering. */
  readonly cards = input<CardViewModel[]>([]);
  /** Charts assigned to this section for preview rendering. */
  readonly charts = input<ChartViewModel[]>([]);
  /** Tables assigned to this section for preview rendering. */
  readonly tables = input<TableViewModel[]>([]);
  /** Chart type metadata used to resolve chart labels and behavior. */
  readonly chartTypes = input<ChartTypeViewModel[]>([]);
  /** Card type metadata used to determine card rendering mode. */
  readonly cardTypes = input<{ id: number; isMetric: boolean }[]>([]);
  /** Metric bindings for charts in this section preview. */
  readonly chartMetrics = input<ChartMetricViewModel[]>([]);
  readonly cardAggregations = input<Map<number, string>>(new Map());
  /** Raw data points used by cards and charts in this section preview. */
  readonly dataPoints = input<DataPointViewModel[]>([]);
  readonly metricNamesMap = input<Map<number, string>>(new Map());
  readonly unitOfMeasuresMap = input<Map<number, string>>(new Map());
  readonly dashboardRange = input<ResolvedDateRange | null>(null);

  /** Emitted when the section collapsed/expanded state changes. */
  readonly collapseChange = output<boolean>();
  /** Emitted when a card download action is requested. */
  readonly cardDownload = output<CardViewModel>();
  /** Emitted when a chart download action is requested. */
  readonly chartDownload = output<ChartViewModel>();

  private readonly dataDashboardService = inject(DataDashboardService);

  protected readonly isCollapsed = signal(false);
  protected readonly rawSectionDateOptions = signal<DateOptionViewModel[]>([]);
  protected readonly selectedSectionDateOption = signal<DateOptionViewModel | null>(null);
  protected readonly sectionDataPoints = signal<DataPointViewModel[] | null>(null);

  protected readonly effectiveDataPoints = computed(() => {
    return this.sectionDataPoints() || this.dataPoints();
  });

  protected readonly availableSectionDateOptions = computed(() => {
    const sectionDateOptions = this.rawSectionDateOptions();
    const dashboardRange = this.dashboardRange();
    if (!this.section().constrainDateOptionsToDashboardRange || dashboardRange === null) {
      return sectionDateOptions;
    }

    return sectionDateOptions.filter((option) =>
      isDateRangeWithinRange(resolveDateOption(option), dashboardRange),
    );
  });

  protected readonly showSectionDatePicker = computed(
    () => this.rawSectionDateOptions().length > 0,
  );

  protected readonly isSectionDatePickerDisabled = computed(() => {
    if (!this.section().constrainDateOptionsToDashboardRange) {
      return false;
    }

    return (
      this.rawSectionDateOptions().length > 0 && this.availableSectionDateOptions().length === 0
    );
  });

  protected readonly sectionDatePickerPlaceholder = computed(() => {
    if (this.isSectionDatePickerDisabled()) {
      return 'No options in dashboard range';
    }

    return 'Select date range...';
  });

  protected readonly parsedContent = computed((): JSONContent => {
    const raw = this.section().content;
    if (!raw) return { type: 'doc', content: [] };

    if (typeof raw === 'object') {
      return raw as JSONContent;
    }

    try {
      const parsed = JSON.parse(raw);
      if (typeof parsed === 'object' && parsed !== null) {
        return parsed as JSONContent;
      }
    } catch {
      // Not JSON, treat as plain text
    }

    return {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [{ type: 'text', text: raw }],
        },
      ],
    };
  });

  protected readonly sectionItems = computed(() => {
    const sectionCards = this.cards().filter((c) => c.sectionId === this.section().id);
    const sectionCharts = this.charts().filter((c) => c.sectionId === this.section().id);
    const sectionTables = this.tables().filter((c) => c.sectionId === this.section().id);
    return [...sectionCharts, ...sectionCards, ...sectionTables].sort(
      (a, b) => a.displayOrder - b.displayOrder,
    );
  });

  protected readonly containerClasses = computed(() => {
    const section = this.section();
    const bg = section.backgroundColor || 'bg-base-100';
    const border =
      section.showBorder !== false ? `border ${section.borderColor || 'border-base-content'}` : '';
    const padding = section.padding || 'p-4';
    return `relative rounded-lg ${bg} ${border} ${padding}`;
  });

  protected readonly contentClass = computed(() => {
    const section = this.section();
    return [section.textColor || 'text-base-content'].join(' ');
  });

  protected readonly buttonClass = computed(() => {
    const section = this.section();
    const color = section.textColor || 'text-base-content';
    const isCollapsed = this.isCollapsed();

    return [
      'absolute top-4 right-4 z-10 flex h-8 w-8 cursor-pointer items-center justify-center rounded-full transition-all duration-300 active:scale-90 hover:bg-current/10',
      color,
      isCollapsed ? '' : 'bg-current/5',
    ].join(' ');
  });

  protected readonly gridColumnsClass = computed(() => {
    const columnCount = this.section().columnCount || 2;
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
      this.isCollapsed.set(this.section().isCollapsedByDefault);
    });

    effect(() => {
      const id = this.section().id;
      if (id <= 0) {
        this.rawSectionDateOptions.set([]);
        return;
      }

      const subscription = this.dataDashboardService
        .getDateOptionsBySection(id)
        .subscribe((options: DateOptionViewModel[]) => {
          this.rawSectionDateOptions.set(options || []);
        });

      return () => subscription.unsubscribe();
    });

    effect(() => {
      const availableOptions = this.availableSectionDateOptions();
      const selectedOption = this.selectedSectionDateOption();

      if (availableOptions.length === 0) {
        if (selectedOption !== null) {
          this.selectedSectionDateOption.set(null);
        }
        return;
      }

      const selectedOptionStillValid =
        selectedOption !== null &&
        availableOptions.some((option) => option.id === selectedOption.id);
      if (selectedOptionStillValid) {
        return;
      }

      const nextOption = availableOptions.find((option) => option.isDefault) || availableOptions[0];
      this.selectedSectionDateOption.set(nextOption);
    });

    effect(() => {
      if (this.isSectionDatePickerDisabled() || this.rawSectionDateOptions().length === 0) {
        this.selectedSectionDateOption.set(null);
        this.sectionDataPoints.set(null);
      }
    });
  }

  protected onDateRangeChange(range: ResolvedDateRange): void {
    const selectedOption =
      this.availableSectionDateOptions().find((option) => {
        const resolvedRange = resolveDateOption(option);
        return (
          resolvedRange.startDate.getTime() === range.startDate.getTime() &&
          resolvedRange.endDate.getTime() === range.endDate.getTime()
        );
      }) || null;

    this.selectedSectionDateOption.set(selectedOption);
    this.loadSectionDataPoints(range);
  }

  private loadSectionDataPoints(range: ResolvedDateRange): void {
    this.dataDashboardService
      .getDataPoints('ESG', range.startDate, range.endDate)
      .subscribe((dataPoints: DataPointViewModel[]) => {
        this.sectionDataPoints.set(dataPoints);
      });
  }

  protected toggleCollapse(): void {
    if (!this.section().isCollapsible) return;
    this.isCollapsed.update((v) => !v);
    this.collapseChange.emit(this.isCollapsed());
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

  protected getColumnClasses(item: ChartViewModel | CardViewModel | TableViewModel): string {
    const isChart = 'chartTypeId' in item;
    const isCard = 'cardTypeId' in item;
    const maxColumns = this.getContainerColumnCount();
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
    const maxColumns = this.getContainerColumnCount();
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

  private getContainerColumnCount(): number {
    return Math.min(Math.max(this.section().columnCount || 2, 1), 6);
  }

  protected getChartTypeCode(chartTypeId: number): string {
    const chartType = this.chartTypes().find((ct) => ct.id === chartTypeId);
    if (!chartType) return 'bar';
    const code = chartType.code.toLowerCase().trim();

    if (code.includes('bar')) return 'bar';
    if (code.includes('line')) return 'line';
    if (code.includes('pie')) return 'pie';
    if (code.includes('scatter')) return 'scatter';
    if (code.includes('mixed')) return 'mixed';
    if (code.includes('gauge')) return 'gauge';

    return 'bar';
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
    return this.effectiveDataPoints().filter((dp) => dp.metricId === metricId);
  }

  protected getChartMetrics(chartId: number): ChartMetricViewModel[] {
    return this.chartMetrics()
      .filter((cm) => cm.chartId === chartId)
      .sort((a, b) => a.displayOrder - b.displayOrder);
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
