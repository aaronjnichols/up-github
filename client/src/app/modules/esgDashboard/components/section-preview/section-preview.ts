import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  input,
  output,
  signal,
} from '@angular/core';
import { JSONContent } from '@tiptap/core';
import { Card } from 'app/components/card/card';
import { Icon } from 'app/components/icon/icon';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import {
  CardViewModel,
  ChartMetricViewModel,
  ChartTypeViewModel,
  ChartViewModel,
  DataPointViewModel,
  SectionViewModel,
} from '../../../dataDashboards/viewmodels';
import { CardPreviewComponent } from '../card-preview/card-preview';
import { ChartPreviewComponent } from '../chart-preview/chart-preview';

@Component({
  selector: 'app-section-preview',
  imports: [Card, CardPreviewComponent, ChartPreviewComponent, CommonModule, Icon, RichTextEditor],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col' },
  template: `
    <div [class]="containerClasses()" [style.border-style]="section().borderStyle || 'solid'">
      @if (section().title || section().isCollapsible) {
        <div class="flex items-center justify-between" [class.mb-4]="!isCollapsed()">
          <div class="flex-1 px-4 pr-16">
            @if (section().title) {
              <div [class]="titleClass()">
                <app-rich-text-editor
                  [value]="parsedTitle()"
                  [readOnly]="true"
                  [showToolbarInReadonly]="false"
                  [showFooter]="false"
                  [noPadding]="true"
                  [minHeight]="0"
                  class="block" />
              </div>
            }
            @if (section().description && !isCollapsed()) {
              <div [class]="descriptionClass()">
                <app-rich-text-editor
                  [value]="parsedDescription()"
                  [readOnly]="true"
                  [showToolbarInReadonly]="false"
                  [showFooter]="false"
                  [noPadding]="true"
                  [minHeight]="0"
                  class="block" />
              </div>
            }
          </div>
          @if (section().isCollapsible) {
            <button type="button" [class]="buttonClass()" (click)="toggleCollapse()">
              <app-icon
                iconCode="expand_more"
                class="transition-transform duration-300"
                [class.rotate-180]="!isCollapsed()" />
            </button>
          }
        </div>
      }

      @if (!isCollapsed()) {
        <div [class]="'grid gap-4 ' + gridColumnsClass()">
          @for (item of sectionItems(); track item.id + '-' + (isChart(item) ? 'chart' : 'card')) {
            @if (item.columnOffset > 0) {
              <div [class]="getOffsetSpacerClass(item)"></div>
            }

            @if (isChart(item)) {
              <div [class]="getColumnClasses(item)">
                <app-card
                  classes="h-full"
                  [backgroundColor]="getChartStyle(item).backgroundColor"
                  [textColor]="getChartStyle(item).textColor"
                  [borderColor]="getChartStyle(item).lineColor"
                  [bordered]="getChartStyle(item).showBorder ?? false"
                  [borderStyle]="getChartStyle(item).borderStyle">
                  <app-chart-preview
                    [chartType]="getChartTypeCode(item.chartTypeId)"
                    [title]="item.title"
                    [description]="item.description || ''"
                    [metrics]="getChartMetrics(item.id)"
                    [metricNames]="metricNamesMap()"
                    [unitOfMeasures]="unitOfMeasuresMap()"
                    [dataPoints]="dataPoints()"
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
                    [backgroundColor]="getChartStyle(item).backgroundColor"
                    [textColor]="getChartStyle(item).textColor"
                    [lineColor]="getChartStyle(item).lineColor" />
                </app-card>
              </div>
            } @else {
              <div [class]="getColumnClasses(item)">
                <app-card-preview
                  [title]="item.title"
                  [description]="item.description"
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
                  [suffix]="item.suffix || null" />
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
  readonly cards = input<CardViewModel[]>([]);
  readonly charts = input<ChartViewModel[]>([]);
  readonly chartTypes = input<ChartTypeViewModel[]>([]);
  readonly cardTypes = input<{ id: number; isMetric: boolean }[]>([]);
  readonly chartMetrics = input<ChartMetricViewModel[]>([]);
  readonly cardAggregations = input<Map<number, string>>(new Map());
  readonly dataPoints = input<DataPointViewModel[]>([]);
  readonly metricNamesMap = input<Map<number, string>>(new Map());
  readonly unitOfMeasuresMap = input<Map<number, string>>(new Map());

  readonly collapseChange = output<boolean>();

  protected readonly isCollapsed = signal(false);

  protected readonly parsedTitle = computed((): JSONContent => {
    const raw = this.section().title;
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

  protected readonly parsedDescription = computed((): JSONContent => {
    const raw = this.section().description;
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
    return [...sectionCharts, ...sectionCards].sort((a, b) => a.displayOrder - b.displayOrder);
  });

  protected readonly containerClasses = computed(() => {
    const section = this.section();
    const bg = section.backgroundColor || 'bg-base-100';
    const border =
      section.showBorder !== false ? `border ${section.borderColor || 'border-base-content'}` : '';
    const padding = section.padding || 'p-4';
    return `relative rounded-lg ${bg} ${border} ${padding}`;
  });

  protected readonly titleClass = computed(() => {
    const section = this.section();
    return [
      'font-semibold',
      section.titleSize || 'text-lg',
      section.titleJustify || 'text-left',
      section.textColor || 'text-base-content',
    ].join(' ');
  });

  protected readonly descriptionClass = computed(() => {
    const section = this.section();
    const size = section.descriptionSize || 'text-base';
    const justify = section.descriptionJustify || 'text-left';
    const color = section.textColor || 'text-base-content';

    const classes = ['mt-1', size, justify];

    if (color === 'text-base-content') {
      classes.push('text-base-content/70');
    } else {
      classes.push(color, 'opacity-70');
    }

    return classes.join(' ');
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
  }

  protected toggleCollapse(): void {
    if (!this.section().isCollapsible) return;
    this.isCollapsed.update((v) => !v);
    this.collapseChange.emit(this.isCollapsed());
  }

  protected isChart(item: ChartViewModel | CardViewModel): item is ChartViewModel {
    return 'chartTypeId' in item;
  }

  protected isCard(item: SectionViewModel | ChartViewModel | CardViewModel): item is CardViewModel {
    return 'cardTypeId' in item;
  }

  protected getColumnClasses(item: ChartViewModel | CardViewModel): string {
    const isChart = 'chartTypeId' in item;
    const columnSpan = isChart ? item.columnSpan : (item as CardViewModel).columnSpan;
    const classes: string[] = [];

    if (columnSpan && columnSpan > 1) {
      const lgSpanClasses: Record<number, string> = {
        2: 'lg:col-span-2',
        3: 'lg:col-span-3',
        4: 'lg:col-span-4',
        5: 'lg:col-span-5',
        6: 'lg:col-span-6',
      };
      if (lgSpanClasses[columnSpan]) {
        classes.push(lgSpanClasses[columnSpan]);
      }

      // Also add md: spans (capped at 2 since md is usually grid-cols-2)
      if (columnSpan >= 2) {
        classes.push('md:col-span-2');
      }
    }

    return classes.join(' ');
  }

  protected getOffsetSpacerClass(item: ChartViewModel | CardViewModel | SectionViewModel): string {
    const offset = item.columnOffset;
    if (!offset || offset <= 0) return 'hidden';

    // Same breakpoints as getColumnClasses
    const offsetClasses: Record<number, string> = {
      1: 'md:col-span-1 lg:col-span-1',
      2: 'md:col-span-2 lg:col-span-2',
      3: 'md:col-span-3 lg:col-span-3',
      4: 'md:col-span-4 lg:col-span-4',
      5: 'md:col-span-5 lg:col-span-5',
    };

    return `hidden md:block ${offsetClasses[offset] || ''}`;
  }

  protected getChartTypeCode(chartTypeId: number): string {
    const chartType = this.chartTypes().find((ct) => ct.id === chartTypeId);
    if (!chartType) return 'bar';
    const code = chartType.code.toLowerCase().trim();
    if (['bar', 'line', 'pie', 'scatter', 'mixed', 'gauge'].includes(code)) return code;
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
    return this.dataPoints().filter((dp) => dp.metricId === metricId);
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
