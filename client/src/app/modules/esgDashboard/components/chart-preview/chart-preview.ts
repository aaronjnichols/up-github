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
    <div class="relative w-full" style="height: 400px;">
      <div
        #chartContainer
        class="h-full w-full"
        [class.bg-base-100]="!backgroundColor()"
        [ngClass]="containerBgClasses()"
        [style.background-color]="
          !backgroundColor()?.startsWith('bg-') ? backgroundColor() : ''
        "></div>

      @if (chartDataPoints() === 0) {
        <div
          class="absolute inset-0 flex items-center justify-center bg-base-200/20 backdrop-blur-[1px]">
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
            <p class="mt-1 text-sm text-base-content/40">Try adjusting your filters or timeframe</p>
          </div>
        </div>
      }
    </div>
  `,
  imports: [CommonModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChartPreviewComponent {
  private readonly themeSwitcher = inject(ThemeSwitcher);

  readonly chartType = input<string>('bar');
  readonly title = input<string | JSONContent>('Chart Preview');
  readonly description = input<string | JSONContent>('');
  readonly metrics = input<ChartMetricViewModel[]>([]);
  readonly metricNames = input<Map<number, string>>(new Map());
  readonly unitOfMeasures = input<Map<number, string>>(new Map());
  readonly dataPoints = input<DataPointViewModel[]>([]);
  readonly pieAggregationStrategy = input<'sum' | 'average' | 'latest' | 'first'>('average');

  readonly gaugeMin = input<number>(0);
  readonly gaugeMax = input<number>(100);
  readonly gaugeAggregationStrategy = input<'sum' | 'average' | 'latest' | 'first'>('latest');

  readonly backgroundColor = input<string | undefined>();
  readonly textColor = input<string | undefined>();
  readonly lineColor = input<string | undefined>();

  readonly chartContainer = viewChild<ElementRef>('chartContainer');

  private readonly chartInstance = signal<echarts.ECharts | null>(null);

  protected readonly chartDataPoints = computed(() => {
    const dataPoints = this.dataPoints();
    const metrics = this.metrics();
    if (metrics.length === 0) return dataPoints.length;
    return dataPoints.filter((dp) => metrics.some((m) => m.metricId === dp.metricId)).length;
  });

  protected readonly containerBgClasses = computed(() => {
    const bg = this.backgroundColor();
    return bg?.startsWith('bg-') ? { [bg]: true } : {};
  });

  private previousTheme = '';

  constructor() {
    effect(() => {
      this.chartType();
      this.title();
      this.description();
      this.metrics();
      this.metricNames();
      this.unitOfMeasures();
      this.dataPoints();
      this.backgroundColor();
      this.textColor();
      this.lineColor();
      this.chartContainer();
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

  private isDarkMode(): boolean {
    return this.themeSwitcher.selectedTheme() === 'dark';
  }

  private getDarkModeColors(): DarkModeColors {
    const isDark = this.isDarkMode();
    const textColor = this.textColor();
    const lineColor = this.lineColor();

    const resolvedTextColor = this.resolveColor(textColor, isDark ? '#e4e4e7' : '#000000');
    const resolvedLineColor = this.resolveColor(lineColor, isDark ? '#52525b' : '#9ca3af');

    return {
      textColor: resolvedTextColor,
      borderColor: resolvedLineColor,
      axisLineColor: resolvedLineColor,
      tooltipBackgroundColor: isDark ? 'rgba(24, 24, 27, 0.9)' : 'rgba(255, 255, 255, 0.95)',
    };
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
      setTimeout(() => this.renderChart(), 50);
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
    const chartType = this.chartType();
    const title = this.extractPlainText(this.title());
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

      const metricName = metricNames.get(metrics[0]?.metricId) || 'Gauge';
      const unitOfMeasure = unitOfMeasures.get(metrics[0]?.metricId);
      const detailFormatter =
        unitOfMeasure && typeof unitOfMeasure === 'string' ? `{value} ${unitOfMeasure}` : '{value}';
      const gaugeColor =
        metrics.length > 0
          ? this.resolveColor(metrics[0].color, darkMode.textColor)
          : darkMode.textColor;

      return {
        backgroundColor,
        title: {
          text: title,
          left: 'center',
          textStyle: {
            fontSize: 14,
            fontWeight: 'normal' as const,
            color: darkMode.textColor,
          },
        },
        tooltip: {
          trigger: 'item' as const,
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
            startAngle: 225,
            endAngle: -45,
            progress: {
              show: true,
              width: 10,
              itemStyle: {
                color: gaugeColor,
              },
            },
            axisLine: {
              lineStyle: {
                width: 10,
                color: [[1, darkMode.borderColor]],
              },
            },
            axisTick: {
              show: true,
              distance: 5,
              splitNumber: 5,
            },
            axisLabel: {
              color: darkMode.textColor,
              distance: 15,
              fontSize: 11,
            },
            title: {
              offsetCenter: [0, '95%'],
              color: darkMode.textColor,
              fontSize: 16,
            },
            detail: {
              show: true,
              valueAnimation: true,
              formatter: detailFormatter,
              color: darkMode.textColor,
              fontSize: 24,
              fontWeight: 'bold',
              offsetCenter: [0, '65%'],
            },
            pointer: {
              itemStyle: {
                color: gaugeColor,
              },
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

    const metricLabels = metrics.map((m) => {
      const metricName = metricNames.get(m.metricId) || `Metric ${m.metricId}`;
      const unitOfMeasure = unitOfMeasures.get(m.metricId);
      return unitOfMeasure ? `${metricName} (${unitOfMeasure})` : metricName;
    });
    const colors = ['#3B82F6', '#FBBF24', '#34D399', '#F87171', '#A78BFA', '#FB7185'];

    const allDates = [...new Set(chartData.map((dp) => dp.entryDateUtc))].sort((a, b) => a - b);
    const xAxisData =
      allDates.length > 0
        ? allDates.map((timestamp) => new Date(timestamp).toLocaleDateString())
        : [];

    const seriesData = metrics.map((metric, index) => {
      const metricDataPoints = chartData.filter((dp) => dp.metricId === metric.metricId);

      let data: number[];
      if (metricDataPoints.length > 0 && allDates.length > 0) {
        data = allDates.map((date) => {
          const point = metricDataPoints.find((dp) => dp.entryDateUtc === date);
          return point ? (point.numericValue ?? 0) : 0;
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
        type: specificCharType,
        yAxisIndex: yAxisIndex,
        itemStyle: {
          color: resolvedColor,
        },
      };

      if (specificCharType === 'line') {
        series['smooth'] = true;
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

    const leftAxisMetrics = metrics.filter((m) => m.yAxisId !== 'right');
    const rightAxisMetrics = metrics.filter((m) => m.yAxisId === 'right');

    const leftAxisLabel = this.getAxisLabel(leftAxisMetrics);
    const rightAxisLabel = this.getAxisLabel(rightAxisMetrics);

    const commonOption = {
      backgroundColor,
      title: {
        text: title,
        left: 'center',
        textStyle: {
          fontSize: 14,
          fontWeight: 'normal' as const,
          color: darkMode.textColor,
        },
      },
      tooltip: {
        trigger: 'axis' as const,
        backgroundColor: darkMode.tooltipBackgroundColor,
        textStyle: {
          color: darkMode.textColor,
        },
        borderColor: darkMode.borderColor,
      },
      legend: {
        top: 30,
        data: metricLabels.length > 0 ? metricLabels : ['Sample Metric'],
        textStyle: {
          color: darkMode.textColor,
        },
      },
      grid: {
        left: 30,
        right: 30,
        bottom: 40,
        top: 80,
        containLabel: true,
      },
      xAxis: {
        type: 'category' as const,
        data: xAxisData,
        name: 'Entry Date',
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
          alignTicks: true,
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
          position: 'right',
          alignTicks: true,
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
      ] as object[],
      series: chartData.length > 0 ? seriesData : [],
    };

    if (chartType === 'pie') {
      const metrics = this.metrics();
      const metricNames = this.metricNames();

      const pieData =
        metrics.length > 0
          ? metrics.map((m, index) => {
              const metricDataPoints = chartData.filter((dp) => dp.metricId === m.metricId);
              const aggregatedValue = this.aggregatePieData(metricDataPoints);
              const itemColor = this.resolveColor(m.color, colors[index % colors.length]);
              return {
                value: aggregatedValue || 50,
                name: metricNames.get(m.metricId) || `Metric ${m.metricId}`,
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
            })
          : [
              { value: 120, name: 'Category A' },
              { value: 200, name: 'Category B' },
              { value: 150, name: 'Category C' },
              { value: 80, name: 'Category D' },
            ];

      return {
        backgroundColor,
        title: [
          {
            text: title,
            left: 'center',
            top: 0,
            textStyle: {
              fontSize: 14,
              fontWeight: 'normal' as const,
              color: darkMode.textColor,
            },
          },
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
        ],
        tooltip: {
          trigger: 'item' as const,
          backgroundColor: darkMode.tooltipBackgroundColor,
          textStyle: {
            color: darkMode.textColor,
          },
          borderColor: darkMode.borderColor,
        },
        legend: {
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
          },
        ],
      } as echarts.EChartsOption;
    }

    if (chartType === 'scatter') {
      const metrics = this.metrics();
      const metricNames = this.metricNames();
      const colors = ['#3B82F6', '#FBBF24', '#34D399', '#F87171', '#A78BFA', '#FB7185'];

      const scatterSeries =
        metrics.length > 0
          ? metrics.map((m, i) => {
              const metricDataPoints = chartData.filter((dp) => dp.metricId === m.metricId);
              const data =
                metricDataPoints.length > 0
                  ? metricDataPoints.map((dp) => [dp.entryDateUtc, dp.numericValue])
                  : [
                      [10 + i * 5, 8 + i * 4],
                      [20 + i * 5, 15 + i * 4],
                      [30 + i * 5, 22 + i * 4],
                      [40 + i * 5, 18 + i * 4],
                      [50 + i * 5, 28 + i * 4],
                    ];

              return {
                name: metricNames.get(m.metricId) || `Metric ${m.metricId}`,
                data: data,
                type: 'scatter',
                symbolSize: 8,
                itemStyle: {
                  color: this.resolveColor(m.color, colors[i % colors.length]),
                },
              };
            })
          : [
              {
                name: 'Metric 1',
                data: [
                  [10, 8],
                  [20, 15],
                  [30, 22],
                  [40, 18],
                  [50, 28],
                ],
                type: 'scatter',
                symbolSize: 8,
              },
              {
                name: 'Metric 2',
                data: [
                  [15, 12],
                  [25, 20],
                  [35, 25],
                  [45, 22],
                  [55, 32],
                ],
                type: 'scatter',
                symbolSize: 8,
              },
            ];

      return {
        backgroundColor,
        title: {
          text: title,
          left: 'center',
          textStyle: {
            fontSize: 14,
            fontWeight: 'normal' as const,
            color: darkMode.textColor,
          },
        },
        tooltip: {
          trigger: 'item' as const,
          backgroundColor: darkMode.tooltipBackgroundColor,
          textStyle: {
            color: darkMode.textColor,
          },
          borderColor: darkMode.borderColor,
        },
        grid: {
          left: 30,
          right: 30,
          bottom: 40,
          top: 80,
          containLabel: true,
        },
        xAxis: {
          type: 'value' as const,
          scale: true,
          name: 'Entry Date',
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
        yAxis: {
          type: 'value' as const,
          scale: true,
          name: this.getAxisLabel(metrics),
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
        series: scatterSeries,
      } as echarts.EChartsOption;
    }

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
        return node.content.map((child) => extractTextFromNode(child)).join('');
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
          if (color.startsWith('border-')) {
            temp.style.borderStyle = 'solid';
            temp.style.borderWidth = '1px';
          }

          temp.className = color;
          container.appendChild(temp);
          const computed = getComputedStyle(temp);

          let resolved = '';
          if (color.startsWith('text-')) {
            resolved = computed.color;
          } else if (color.startsWith('border-')) {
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
    if (metricDataPoints.length === 0) return 0;
    const strategy = this.pieAggregationStrategy();
    const roundToTwoDecimals = (value: number): number => Math.round(value * 100) / 100;
    switch (strategy) {
      case 'average': {
        const sum = metricDataPoints.reduce((acc, dp) => acc + (dp.numericValue ?? 0), 0);
        return roundToTwoDecimals(sum / metricDataPoints.length);
      }
      case 'latest': {
        const sorted = [...metricDataPoints].sort((a, b) => b.entryDateUtc - a.entryDateUtc);
        return roundToTwoDecimals(sorted[0]?.numericValue ?? 0);
      }
      case 'first': {
        const sortedAsc = [...metricDataPoints].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
        return roundToTwoDecimals(sortedAsc[0]?.numericValue ?? 0);
      }
      case 'sum':
      default:
        return roundToTwoDecimals(
          metricDataPoints.reduce((acc, dp) => acc + (dp.numericValue ?? 0), 0),
        );
    }
  }

  private aggregateGaugeData(metricDataPoints: DataPointViewModel[]): number {
    if (metricDataPoints.length === 0) return 0;
    const strategy = this.gaugeAggregationStrategy();
    const roundToTwoDecimals = (value: number): number => Math.round(value * 100) / 100;
    switch (strategy) {
      case 'average': {
        const sum = metricDataPoints.reduce((acc, dp) => acc + (dp.numericValue ?? 0), 0);
        return roundToTwoDecimals(sum / metricDataPoints.length);
      }
      case 'latest': {
        const sorted = [...metricDataPoints].sort((a, b) => b.entryDateUtc - a.entryDateUtc);
        return roundToTwoDecimals(sorted[0]?.numericValue ?? 0);
      }
      case 'first': {
        const sortedAsc = [...metricDataPoints].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
        return roundToTwoDecimals(sortedAsc[0]?.numericValue ?? 0);
      }
      case 'sum':
      default:
        return roundToTwoDecimals(
          metricDataPoints.reduce((acc, dp) => acc + (dp.numericValue ?? 0), 0),
        );
    }
  }

  private getPieAggregationLabel(): string {
    const strategy = this.pieAggregationStrategy();
    switch (strategy) {
      case 'average':
        return 'Average values';
      case 'latest':
        return 'Latest values';
      case 'first':
        return 'First values';
      case 'sum':
      default:
        return 'Total values';
    }
  }

  private getAxisLabel(axisMetrics: ChartMetricViewModel[]): string {
    if (axisMetrics.length === 0) return '';

    const unitOfMeasures = this.unitOfMeasures();
    const units = axisMetrics
      .map((m) => unitOfMeasures.get(m.metricId))
      .filter((u): u is string => u !== null && u !== undefined && u !== '');

    const uniqueUnits = [...new Set(units)];

    if (uniqueUnits.length === 0) {
      return 'Value';
    } else if (uniqueUnits.length === 1) {
      return uniqueUnits[0];
    } else {
      return uniqueUnits.join(' / ');
    }
  }

  private getSampleDataPoints(metrics: ChartMetricViewModel[]): DataPointViewModel[] {
    const now = Date.now();
    const day = 24 * 60 * 60 * 1000;
    const points: DataPointViewModel[] = [];

    const metricsToUse =
      metrics.length > 0 ? metrics : ([{ metricId: 1 }, { metricId: 2 }] as ChartMetricViewModel[]);

    metricsToUse.forEach((m, i) => {
      for (let j = 6; j >= 0; j--) {
        points.push({
          id: -1,
          metricId: m.metricId,
          entryDateUtc: now - j * day,
          numericValue: Math.floor(Math.random() * 50) + 10 + i * 20,
          createdUtc: now,
          createdBy: 'System',
          modifiedUtc: now,
          modifiedBy: 'System',
        } as DataPointViewModel);
      }
    });

    return points;
  }
}
