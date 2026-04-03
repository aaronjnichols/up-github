import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { JSONContent } from '@tiptap/core';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { ChartMetricViewModel, DataPointViewModel } from 'app/modules/dataDashboards/viewmodels';
import * as echarts from 'echarts';

import { Icon } from 'app/components/icon/icon';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';

type DarkModeColors = {
  textColor: string;
  borderColor: string;
  axisLineColor: string;
  tooltipBackgroundColor: string;
};

@Component({
  selector: 'app-chart-preview',
  template: `
    <div class="flex h-full w-full flex-col overflow-visible">
      <div class="px-4 pb-0">
        @if (content()) {
          <div class="mb-2">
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

      <div class="relative w-full flex-1" style="min-height: 300px;">
        <div
          #chartContainer
          class="absolute inset-0 h-full w-full"
          [class.bg-base-100]="!backgroundColor()"
          [ngClass]="containerBgClasses()"
          [style.background-color]="
            !backgroundColor()?.startsWith('bg-') ? backgroundColor() : ''
          "></div>

        @if (showNoDataOverlay() && chartDataPoints() === 0 && metrics().length > 0) {
          <div
            class="absolute inset-0 z-50 flex items-center justify-center bg-base-200/20 backdrop-blur-[1px]">
            <div class="rounded-lg border border-base-300 bg-base-100/90 p-6 text-center shadow-xl">
              <div
                class="mb-2 flex justify-center"
                [class.text-base-content/50]="!textColor()"
                [class]="textColor()?.startsWith('text-') ? textColor() : ''"
                [style.color]="!textColor()?.startsWith('text-') ? textColor() : ''">
                <app-icon iconCode="query_stats" class="text-4xl opacity-20" />
              </div>
              <p
                class="text-lg font-medium"
                [class.text-base-content/70]="!textColor()"
                [class]="textColor()?.startsWith('text-') ? textColor() : ''"
                [style.color]="!textColor()?.startsWith('text-') ? textColor() : ''">
                No Data for Selected Date Range
              </p>
              <p class="mt-1 text-sm text-base-content/40">
                Try adjusting your filters or timeframe
              </p>
            </div>
          </div>
        }
      </div>
    </div>
  `,
  imports: [CommonModule, Icon, RichTextEditor],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChartPreviewComponent {
  private readonly themeSwitcher = inject(ThemeSwitcher);

  /** Chart visualization type used to build the ECharts series configuration. */
  readonly chartType = input<string>('bar');
  /** Optional rich text content rendered above the chart area. */
  readonly content = input<string | JSONContent | null>(null);
  /** Metric bindings used to map data points and chart series. */
  readonly metrics = input<ChartMetricViewModel[]>([]);
  /** Lookup of metric id to display name. */
  readonly metricNames = input<Map<number, string>>(new Map());
  /** Lookup of metric id to unit-of-measure label. */
  readonly unitOfMeasures = input<Map<number, string>>(new Map());
  /** Raw data points used for chart rendering and aggregation. */
  readonly dataPoints = input<DataPointViewModel[]>([]);
  /** Aggregation strategy used when rendering pie charts. */
  readonly pieAggregationStrategy = input<'sum' | 'average' | 'latest' | 'first'>('average');
  /** Controls whether the pie aggregation label is shown above the chart. */
  readonly showPieAggregationStrategy = input<boolean>(true);

  /** Lower bound of the gauge axis range. */
  readonly gaugeMin = input<number>(0);
  /** Upper bound of the gauge axis range. */
  readonly gaugeMax = input<number>(100);
  /** Aggregation strategy used when rendering gauge charts. */
  readonly gaugeAggregationStrategy = input<'sum' | 'average' | 'latest' | 'first'>('latest');

  /** Background color token or raw CSS color for the chart container. */
  readonly backgroundColor = input<string | undefined>();
  /** Text/label color token or raw CSS color used by chart typography. */
  readonly textColor = input<string | undefined>();
  /** Line/border color token or raw CSS color used by chart strokes. */
  readonly lineColor = input<string | undefined>();

  /** Controls whether the no-data overlay is shown when no chart points exist. */
  readonly showNoDataOverlay = input<boolean>(true);

  readonly chartContainer = viewChild<ElementRef>('chartContainer');

  private readonly chartInstance = signal<echarts.ECharts | null>(null);

  protected readonly chartDataPoints = computed(() => {
    const dataPoints = this.dataPoints();
    const metrics = this.metrics();
    if (metrics.length === 0) return 0;
    return dataPoints.filter((dp) => metrics.some((m) => m.metricId === dp.metricId)).length;
  });

  protected readonly containerBgClasses = computed(() => {
    const bg = this.backgroundColor();
    return bg?.startsWith('bg-') ? { [bg]: true } : {};
  });

  protected readonly parsedContent = computed((): JSONContent => {
    const raw = this.content();
    return this.parseJsonContent(raw);
  });

  private previousTheme = '';

  constructor() {
    effect(() => {
      this.chartType();
      this.content();
      this.metrics();
      this.metricNames();
      this.unitOfMeasures();
      this.dataPoints();
      this.backgroundColor();
      this.textColor();
      this.lineColor();
      this.chartContainer();
      this.gaugeMin();
      this.gaugeMax();
      this.gaugeAggregationStrategy();
      this.showPieAggregationStrategy();
      this.showNoDataOverlay();

      const currentTheme = this.themeSwitcher.selectedTheme();
      if (this.previousTheme && this.previousTheme !== currentTheme) {
        const chart = this.chartInstance();
        if (chart) {
          chart.dispose();
          this.chartInstance.set(null);
        }
      }
      this.previousTheme = currentTheme;
      this.renderChart();
    });
  }

  private parseJsonContent(raw: string | JSONContent | null | undefined): JSONContent {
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
          content: [
            {
              type: 'text',
              text: typeof raw === 'string' ? raw : String(raw),
            },
          ],
        },
      ],
    };
  }

  private isDarkMode(): boolean {
    return this.themeSwitcher.selectedTheme() === 'dark';
  }

  private getDarkModeColors(): DarkModeColors {
    const isDark = this.isDarkMode();
    const textColor = this.textColor();
    const lineColor = this.lineColor();

    const resolvedTextColor = this.resolveColor(textColor, isDark ? '#e4e4e7' : '#000000');
    const resolvedLineColor = this.resolveColor(lineColor, isDark ? '#52525b' : '#9ca3af');

    // Determine if the text color is light or dark to provide a contrasting tooltip background
    const isLightText = this.isColorLight(resolvedTextColor);
    const tooltipBg = isLightText
      ? 'rgba(24, 24, 27, 0.95)' // Dark background for light text
      : 'rgba(255, 255, 255, 0.95)'; // Light background for dark text

    return {
      textColor: resolvedTextColor,
      borderColor: resolvedLineColor,
      axisLineColor: resolvedLineColor,
      tooltipBackgroundColor: tooltipBg,
    };
  }

  private isColorLight(color: string): boolean {
    // Basic luminance check
    let r = 0,
      g = 0,
      b = 0;

    if (color.startsWith('#')) {
      if (color.length === 4) {
        r = parseInt(color[1] + color[1], 16);
        g = parseInt(color[2] + color[2], 16);
        b = parseInt(color[3] + color[3], 16);
      } else {
        r = parseInt(color.substring(1, 3), 16);
        g = parseInt(color.substring(3, 5), 16);
        b = parseInt(color.substring(5, 7), 16);
      }
    } else if (color.startsWith('rgb')) {
      const match = color.match(/\d+/g);
      if (match) {
        r = parseInt(match[0]);
        g = parseInt(match[1]);
        b = parseInt(match[2]);
      }
    } else {
      // Named colors or other formats, assume light for safety or return based on common dark colors
      const darkColors = ['black', 'darkblue', 'darkgreen', 'navy', 'purple'];
      if (darkColors.includes(color.toLowerCase())) return false;
      return true;
    }

    const luminance = (0.299 * r + 0.587 * g + 0.114 * b) / 255;
    return luminance > 0.5;
  }

  private renderChart(): void {
    const containerRef = this.chartContainer();
    if (!containerRef) {
      return;
    }

    const container = containerRef.nativeElement;
    const clientWidth = container.clientWidth;
    const clientHeight = container.clientHeight;

    if (clientWidth === 0 || clientHeight === 0) {
      setTimeout(() => this.renderChart(), 100);
      return;
    }

    let chart = this.chartInstance();

    if (!chart) {
      chart = echarts.init(container, null, { renderer: 'canvas' });
      this.chartInstance.set(chart);
    } else {
      chart.resize();
    }

    const option = this.getChartOption();
    chart.setOption(option, true);
  }

  private getChartOption(): echarts.EChartsOption {
    const chartType = this.chartType()?.toLowerCase() || 'bar';
    const metrics = this.metrics();
    const metricNames = this.metricNames();
    const unitOfMeasures = this.unitOfMeasures();
    const dataPoints = this.dataPoints();
    const darkMode = this.getDarkModeColors();
    const backgroundColor = this.resolveColor(this.backgroundColor(), 'transparent');

    const chartData =
      this.chartDataPoints() > 0 ? dataPoints : this.getSampleDataPoints(metrics || []);

    if (chartType === 'gauge') {
      const gaugeValue =
        metrics.length > 0 && chartData.length > 0
          ? this.aggregateGaugeData(chartData.filter((dp) => dp.metricId === metrics[0].metricId))
          : 0;

      const metricName =
        metrics.length > 0 ? metricNames.get(metrics[0].metricId) || 'Gauge' : 'Gauge';
      const unitOfMeasure =
        metrics.length > 0 ? unitOfMeasures.get(metrics[0].metricId) : undefined;
      const gaugeColor =
        metrics.length > 0 ? this.resolveColor(metrics[0].color, darkMode.textColor) : '#3B82F6';

      return {
        backgroundColor,
        tooltip: {
          trigger: 'item' as const,
          confine: false,
          appendToBody: true,
          backgroundColor: darkMode.tooltipBackgroundColor,
          textStyle: {
            color: darkMode.textColor,
          },
          borderColor: darkMode.borderColor,
        },
        series: [
          {
            type: 'gauge',
            min: this.gaugeMin(),
            max: this.gaugeMax(),
            startAngle: 210,
            endAngle: -30,
            radius: '80%',
            center: ['50%', '50%'],
            progress: {
              show: true,
              width: 14,
              itemStyle: {
                color: gaugeColor,
              },
            },
            axisLine: {
              lineStyle: {
                width: 14,
                color: [[1, darkMode.borderColor + '33']], // 20% opacity for track
              },
            },
            axisTick: {
              show: true,
              distance: 15,
              splitNumber: 5,
              lineStyle: {
                color: darkMode.textColor,
                opacity: 0.3,
              },
            },
            splitLine: {
              show: true,
              distance: 15,
              length: 10,
              lineStyle: {
                color: darkMode.textColor,
                opacity: 0.5,
              },
            },
            axisLabel: {
              color: darkMode.textColor,
              distance: 25,
              fontSize: 10,
            },
            title: {
              offsetCenter: [0, '100%'],
              color: darkMode.textColor,
              fontSize: 14,
              show: false,
            },
            detail: {
              show: true,
              valueAnimation: true,
              formatter: (value: number) => {
                const uomLabel = unitOfMeasure ? `\n{unit|${unitOfMeasure}}` : '';
                return `{value|${value}}${uomLabel}`;
              },
              rich: {
                value: {
                  fontSize: 24,
                  fontWeight: 'bold',
                  color: darkMode.textColor,
                  padding: [10, 0, 0, 0],
                },
                unit: {
                  fontSize: 12,
                  color: darkMode.textColor,
                  opacity: 0.6,
                  padding: [5, 0, 0, 0],
                },
              },
              offsetCenter: [0, '60%'],
            },
            pointer: {
              itemStyle: {
                color: gaugeColor,
              },
              width: 6,
            },
            data: [
              {
                value: gaugeValue,
                name: metricName,
              },
            ],
          },
        ],
      } as echarts.EChartsOption;
    }

    const effectiveMetrics = metrics.length > 0 ? metrics : this.getPlaceholderMetrics();

    const metricLabels = effectiveMetrics.map((m) => {
      const metricName = metricNames.get(m.metricId) || `Metric ${m.metricId}`;
      const unitOfMeasure = unitOfMeasures.get(m.metricId);
      return this.getMetricLabel(metricName, unitOfMeasure);
    });
    const legendSelected = Object.fromEntries(
      effectiveMetrics.map((metric, index) => [
        metricLabels[index],
        metric.isVisibleByDefault !== false,
      ]),
    );
    const colors = ['#3B82F6', '#FBBF24', '#34D399', '#F87171', '#A78BFA', '#FB7185'];

    const effectiveDataPoints =
      this.chartDataPoints() > 0 ? chartData : this.getSampleDataPoints(effectiveMetrics);

    const allDates = [...new Set(effectiveDataPoints.map((dp) => dp.entryDateUtc))].sort(
      (a, b) => a - b,
    );
    const xAxisData =
      allDates.length > 0
        ? allDates.map((timestamp) => new Date(timestamp).toLocaleDateString())
        : [];

    const seriesData = effectiveMetrics.map((metric, index) => {
      const metricDataPoints = effectiveDataPoints.filter((dp) => dp.metricId === metric.metricId);

      let data: (number | null)[];
      if (metricDataPoints.length > 0 && allDates.length > 0) {
        data = allDates.map((date) => {
          const point = metricDataPoints.find((dp) => dp.entryDateUtc === date);
          return point ? point.numericValue : null;
        });
      } else {
        data = [];
      }

      const baseType = chartType === 'mixed' ? 'bar' : chartType;
      const specificCharType = chartType === 'mixed' ? metric.chartType || baseType : baseType;
      const yAxisIndex = metric.yAxisId === 'right' ? 1 : 0;
      const resolvedColor = this.resolveColor(metric.color, colors[index % colors.length]);

      const series: Record<string, unknown> = {
        name: metricLabels[index],
        data: data,
        type:
          specificCharType === 'pie' || specificCharType === 'scatter'
            ? specificCharType
            : specificCharType || 'bar',
        yAxisIndex: yAxisIndex,
        itemStyle: {
          color: resolvedColor,
        },
      };

      if (specificCharType === 'line') {
        series['smooth'] = true;
        series['connectNulls'] = true;
        series['lineStyle'] = {
          color: resolvedColor,
        };
        series['emphasis'] = {
          lineStyle: {
            width: 3,
            color: resolvedColor,
          },
        };
      } else {
        series['emphasis'] = {
          itemStyle: {
            color: resolvedColor,
          },
        };
      }

      return series;
    });

    if (chartType === 'pie') {
      const pieData = effectiveMetrics.map((m, index) => {
        const metricDataPoints = effectiveDataPoints.filter((dp) => dp.metricId === m.metricId);
        const aggregatedValue = this.aggregatePieData(metricDataPoints);
        const itemColor = this.resolveColor(m.color, colors[index % colors.length]);
        const unitOfMeasure = unitOfMeasures.get(m.metricId);
        return {
          value: aggregatedValue || 50,
          name: metricNames.get(m.metricId) || `Metric ${m.metricId}`,
          unitOfMeasure: unitOfMeasure ?? '',
          itemStyle: {
            color: itemColor,
          },
          emphasis: {
            itemStyle: {
              color: itemColor,
              shadowBlur: 10,
              shadowOffsetX: 0,
              shadowColor: 'rgba(0, 0, 0, 0.5)',
            },
          },
        };
      });

      return {
        backgroundColor,
        title: this.showPieAggregationStrategy()
          ? [
              {
                text: this.getPieAggregationLabel(),
                left: 'center',
                top: 25,
                textStyle: {
                  fontSize: 12,
                  color: darkMode.textColor,
                  opacity: 0.6,
                },
              },
            ]
          : undefined,
        tooltip: {
          trigger: 'item' as const,
          confine: false,
          appendToBody: true,
          backgroundColor: darkMode.tooltipBackgroundColor,
          textStyle: {
            color: darkMode.textColor,
          },
          borderColor: darkMode.borderColor,
          formatter: (params: {
            seriesName: string;
            marker: string;
            name: string;
            value: number | string;
            data?: { unitOfMeasure?: string };
          }) => {
            const unitOfMeasure = params.data?.unitOfMeasure?.trim() ?? '';
            const unitSuffix = unitOfMeasure ? ` (${unitOfMeasure})` : '';
            return `${params.seriesName}<br/>${params.marker}${params.name} ${params.value}${unitSuffix}`;
          },
        },
        legend: {
          show: false,
          orient: 'vertical' as const,
          left: 'left',
          textStyle: {
            color: darkMode.textColor,
          },
        },
        series: [
          {
            name: 'Distribution',
            type: 'pie',
            radius: '50%',
            data: pieData,
            label: {
              show: true,
              formatter: '{b}',
              color: darkMode.textColor,
              fontSize: 12,
              textBorderWidth: 0,
              textBorderColor: 'transparent',
              textShadowBlur: 0,
              textShadowColor: 'transparent',
            },
            labelLine: {
              lineStyle: {
                color: darkMode.textColor,
              },
            },
            emphasis: {
              label: {
                show: true,
                formatter: '{b}',
                color: darkMode.textColor,
                fontSize: 12,
                textBorderWidth: 0,
                textBorderColor: 'transparent',
                textShadowBlur: 0,
                textShadowColor: 'transparent',
              },
            },
          },
        ],
      } as echarts.EChartsOption;
    }

    const leftAxisMetrics = effectiveMetrics.filter((m) => m.yAxisId !== 'right');
    const rightAxisMetrics = effectiveMetrics.filter((m) => m.yAxisId === 'right');

    const leftAxisLabel = this.getAxisLabel(leftAxisMetrics);
    const rightAxisLabel = this.getAxisLabel(rightAxisMetrics);

    const hasLeftAxis = leftAxisMetrics.length > 0;
    const hasRightAxis = rightAxisMetrics.length > 0;
    const shouldAlignTicks = hasLeftAxis && hasRightAxis;

    const commonOption = {
      backgroundColor,
      tooltip: {
        trigger: (chartType === 'scatter' ? 'item' : 'axis') as 'item' | 'axis',
        confine: false,
        appendToBody: true,
        backgroundColor: darkMode.tooltipBackgroundColor,
        textStyle: {
          color: darkMode.textColor,
        },
        borderColor: darkMode.borderColor,
      },
      legend: {
        top: 8,
        data: metricLabels,
        selected: legendSelected,
        textStyle: {
          color: darkMode.textColor,
        },
      },
      grid: {
        left: 30,
        right: 30,
        bottom: 40,
        top: 88,
        containLabel: true,
      },
      xAxis: {
        type: chartType === 'scatter' ? 'value' : ('category' as 'value' | 'category'),
        data: chartType === 'scatter' ? undefined : xAxisData,
        name: chartType === 'scatter' ? 'Value' : 'Entry Date',
        nameLocation: 'middle',
        nameGap: 30,
        nameTextStyle: {
          color: darkMode.textColor,
          fontSize: 12,
        },
        axisLabel: {
          color: darkMode.textColor,
        },
        axisLine: {
          lineStyle: {
            color: darkMode.axisLineColor,
          },
        },
        splitLine: {
          lineStyle: {
            color: darkMode.borderColor,
          },
        },
      },
      yAxis: [
        {
          type: 'value',
          position: 'left',
          alignTicks: shouldAlignTicks,
          name: leftAxisLabel,
          nameLocation: 'middle',
          nameGap: 40,
          nameTextStyle: {
            color: darkMode.textColor,
            fontSize: 12,
          },
          axisLabel: {
            color: darkMode.textColor,
          },
          axisLine: {
            lineStyle: {
              color: darkMode.axisLineColor,
            },
          },
          splitLine: {
            lineStyle: {
              color: darkMode.borderColor,
            },
          },
        },
        {
          type: 'value',
          show: hasRightAxis,
          position: 'right',
          alignTicks: shouldAlignTicks,
          name: rightAxisLabel,
          nameLocation: 'middle',
          nameGap: 40,
          nameTextStyle: {
            color: darkMode.textColor,
            fontSize: 12,
          },
          axisLabel: {
            color: darkMode.textColor,
          },
          axisLine: {
            show: true,
            lineStyle: {
              color: darkMode.axisLineColor,
            },
          },
          splitLine: {
            lineStyle: {
              color: darkMode.borderColor,
            },
          },
        },
      ] as echarts.YAXisComponentOption[],
      series: seriesData,
    };

    return commonOption as echarts.EChartsOption;
  }

  private extractPlainText(content: string | JSONContent): string {
    if (typeof content === 'string') {
      return content;
    }

    const extractTextFromNode = (node: JSONContent): string => {
      if (node.type === 'text') {
        return node.text || '';
      }

      if (node.content && Array.isArray(node.content)) {
        return node.content.map((child: JSONContent) => extractTextFromNode(child)).join('');
      }

      return '';
    };

    return extractTextFromNode(content);
  }

  private resolveColor(color: string | null | undefined, fallback: string): string {
    if (!color) return fallback;

    if (
      color.startsWith('text-') ||
      color.startsWith('bg-') ||
      color.startsWith('border-') ||
      color.startsWith('var(--')
    ) {
      const container = this.chartContainer()?.nativeElement;
      if (container) {
        const temp = document.createElement('div');
        temp.style.position = 'absolute';
        temp.style.visibility = 'hidden';
        temp.style.pointerEvents = 'none';

        if (color.startsWith('var(--')) {
          const varName = color.substring(4, color.length - 1);
          const resolved = getComputedStyle(container).getPropertyValue(varName).trim();
          if (resolved) return resolved;
        } else {
          const isBorderClass = color.startsWith('border-');
          if (isBorderClass) {
            temp.className = color.replace('border-', 'bg-');
            container.appendChild(temp);
            const resolvedFromBg = getComputedStyle(temp).backgroundColor;
            if (
              resolvedFromBg &&
              resolvedFromBg !== 'rgba(0, 0, 0, 0)' &&
              resolvedFromBg !== 'transparent'
            ) {
              container.removeChild(temp);
              return resolvedFromBg;
            }
            container.removeChild(temp);
            temp.className = '';
            temp.style.borderStyle = 'solid';
            temp.style.borderWidth = '1px';
          }

          temp.className = color;
          container.appendChild(temp);
          const computed = getComputedStyle(temp);

          let resolved = '';
          if (color.startsWith('text-')) {
            resolved = computed.color;
          } else if (isBorderClass) {
            resolved = computed.borderTopColor;
          } else {
            resolved = computed.backgroundColor;
          }

          container.removeChild(temp);
          if (resolved && resolved !== 'rgba(0, 0, 0, 0)' && resolved !== 'transparent') {
            return resolved;
          }
        }
      }
    }

    return color;
  }

  private aggregatePieData(metricDataPoints: DataPointViewModel[]): number {
    const validPoints = metricDataPoints.filter((dp) => dp.numericValue !== null);
    if (validPoints.length === 0) return 0;
    const strategy = this.pieAggregationStrategy();
    const roundToTwoDecimals = (value: number): number => Math.round(value * 100) / 100;
    switch (strategy) {
      case 'average': {
        const sum = validPoints.reduce((acc, dp) => acc + (dp.numericValue as number), 0);
        return roundToTwoDecimals(sum / validPoints.length);
      }
      case 'latest': {
        const sorted = [...validPoints].sort((a, b) => b.entryDateUtc - a.entryDateUtc);
        return roundToTwoDecimals(sorted[0]?.numericValue ?? 0);
      }
      case 'first': {
        const sortedAsc = [...validPoints].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
        return roundToTwoDecimals(sortedAsc[0]?.numericValue ?? 0);
      }
      case 'sum':
      default:
        return roundToTwoDecimals(
          validPoints.reduce((acc, dp) => acc + (dp.numericValue as number), 0),
        );
    }
  }

  private aggregateGaugeData(metricDataPoints: DataPointViewModel[]): number {
    const validPoints = metricDataPoints.filter((dp) => dp.numericValue !== null);
    if (validPoints.length === 0) return 0;
    const strategy = this.gaugeAggregationStrategy();
    const roundToTwoDecimals = (value: number): number => Math.round(value * 100) / 100;
    switch (strategy) {
      case 'average': {
        const sum = validPoints.reduce((acc, dp) => acc + (dp.numericValue as number), 0);
        return roundToTwoDecimals(sum / validPoints.length);
      }
      case 'latest': {
        const sorted = [...validPoints].sort((a, b) => b.entryDateUtc - a.entryDateUtc);
        return roundToTwoDecimals(sorted[0]?.numericValue ?? 0);
      }
      case 'first': {
        const sortedAsc = [...validPoints].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
        return roundToTwoDecimals(sortedAsc[0]?.numericValue ?? 0);
      }
      case 'sum':
      default:
        return roundToTwoDecimals(
          validPoints.reduce((acc, dp) => acc + (dp.numericValue as number), 0),
        );
    }
  }

  private getPieAggregationLabel(): string {
    const strategy = this.pieAggregationStrategy();
    const labelMap: Record<string, string> = {
      sum: 'Sum',
      average: 'Average',
      latest: 'Latest',
      first: 'First',
    };
    return labelMap[strategy] || 'Average';
  }

  private getAxisLabel(metrics: ChartMetricViewModel[]): string {
    if (metrics.length === 0) return '';
    const uomIds = [...new Set(metrics.map((m) => m.metricId))].map((id) =>
      this.unitOfMeasures().get(id),
    );
    const uniqueUoms = [...new Set(uomIds.filter(Boolean))];
    return uniqueUoms.length === 1 ? (uniqueUoms[0] as string) : 'Value';
  }

  private getMetricLabel(metricName: string, unitOfMeasure: string | undefined): string {
    if (!unitOfMeasure) {
      return metricName;
    }
    const normalizedName = metricName.trim().toLowerCase();
    const normalizedUnit = unitOfMeasure.trim().toLowerCase();
    if (normalizedName.endsWith(`(${normalizedUnit})`)) {
      return metricName;
    }
    return `${metricName} (${unitOfMeasure})`;
  }

  private getPlaceholderMetrics(): ChartMetricViewModel[] {
    return [
      {
        id: 0,
        chartId: 0,
        metricId: -1,
        displayOrder: 0,
        isVisibleByDefault: true,
        color: '#3B82F6',
        chartType: 'bar',
        yAxisId: 'left',
        createdUtc: Date.now(),
        createdBy: 'system',
        modifiedUtc: Date.now(),
        modifiedBy: 'system',
      },
    ];
  }

  private getSampleDataPoints(metrics: ChartMetricViewModel[]): DataPointViewModel[] {
    const points: DataPointViewModel[] = [];
    const now = Date.now();
    const day = 24 * 60 * 60 * 1000;

    const targetMetrics = metrics.length > 0 ? metrics : this.getPlaceholderMetrics();

    targetMetrics.forEach((m) => {
      for (let i = 5; i >= 0; i--) {
        points.push({
          id: 0,
          metricId: m.metricId,
          valueTypeId: 0,
          numericValue: 30 + Math.floor(Math.random() * 40),
          textValue: null,
          entryDateUtc: now - i * day,
          createdUtc: now,
          createdBy: 'system',
          modifiedUtc: now,
          modifiedBy: 'system',
        });
      }
    });

    return points;
  }
}
