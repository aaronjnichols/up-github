import {
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { ChartMetricViewModel, DataPointViewModel } from 'app/modules/dataDashboards/viewmodels';
import * as echarts from 'echarts';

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
    @if (chartDataPoints() === 0) {
      <div
        class="flex h-96 w-full items-center justify-center rounded border border-base-300 bg-base-100">
        <div class="text-center text-base-content/50">
          <p class="text-lg">No Data for Selected Date Range</p>
        </div>
      </div>
    }
    <div
      #chartContainer
      class="w-full rounded bg-base-100"
      [class.hidden]="chartDataPoints() === 0"
      style="height: 400px;"></div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChartPreviewComponent {
  private readonly themeSwitcher = inject(ThemeSwitcher);

  readonly chartType = input<string>('bar');
  readonly title = input<string>('Chart Preview');
  readonly description = input<string>('');
  readonly metrics = input<ChartMetricViewModel[]>([]);
  readonly metricNames = input<Map<number, string>>(new Map());
  readonly unitOfMeasures = input<Map<number, string>>(new Map());
  readonly dataPoints = input<DataPointViewModel[]>([]);
  readonly pieAggregationStrategy = input<'sum' | 'average' | 'latest' | 'first'>('average');

  readonly gaugeMin = input<number>(0);
  readonly gaugeMax = input<number>(100);
  readonly gaugeAggregationStrategy = input<'sum' | 'average' | 'latest' | 'first'>('latest');

  readonly chartContainer = viewChild<ElementRef>('chartContainer');

  private readonly chartInstance = signal<echarts.ECharts | null>(null);
  protected readonly chartDataPoints = signal<number | null>(null);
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
    if (typeof window === 'undefined') return false;
    const dataTheme = document.documentElement.getAttribute('data-theme');
    if (dataTheme) {
      return dataTheme === 'dark';
    }
    return window.matchMedia('(prefers-color-scheme: dark)').matches;
  }

  private getDarkModeColors(): DarkModeColors {
    const isDark = this.isDarkMode();
    return {
      textColor: isDark ? '#e4e4e7' : '#000000',
      borderColor: isDark ? '#52525b' : '#9ca3af',
      axisLineColor: isDark ? '#71717a' : '#6b7280',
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
    const title = this.title();
    const metrics = this.metrics();
    const metricNames = this.metricNames();
    const unitOfMeasures = this.unitOfMeasures();
    const dataPoints = this.dataPoints();
    const darkMode = this.getDarkModeColors();

    if (chartType === 'gauge') {
      const gaugeValue =
        metrics.length > 0 && dataPoints.length > 0
          ? this.aggregateGaugeData(dataPoints.filter((dp) => dp.metricId === metrics[0].metricId))
          : 0;

      const metricName = metricNames.get(metrics[0]?.metricId) || 'Gauge';
      const unitOfMeasure = unitOfMeasures.get(metrics[0]?.metricId);
      const detailFormatter =
        unitOfMeasure && typeof unitOfMeasure === 'string' ? `{value} ${unitOfMeasure}` : '{value}';

      return {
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
                color: darkMode.textColor,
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
            detail: {
              show: true,
              valueAnimation: true,
              formatter: detailFormatter,
              color: darkMode.textColor,
              fontSize: 24,
              fontWeight: 'bold',
              offsetCenter: [0, '70%'],
            },
            pointer: {
              itemStyle: {
                color: darkMode.textColor,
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

    const allDates = [...new Set(dataPoints.map((dp) => dp.entryDateUtc))].sort((a, b) => a - b);
    const xAxisData =
      allDates.length > 0
        ? allDates.map((timestamp) => new Date(timestamp).toLocaleDateString())
        : [];

    const seriesData = metrics.map((metric, index) => {
      const metricDataPoints = dataPoints.filter((dp) => dp.metricId === metric.metricId);
      this.chartDataPoints.set(metricDataPoints.length);

      let data: number[];
      if (metricDataPoints.length > 0 && allDates.length > 0) {
        data = allDates.map((date) => {
          const point = metricDataPoints.find((dp) => dp.entryDateUtc === date);
          return point ? point.numericValue : 0;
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
      series: dataPoints.length > 0 ? seriesData : [],
    };

    if (chartType === 'pie') {
      const metrics = this.metrics();
      const metricNames = this.metricNames();
      const dataPoints = this.dataPoints();

      const pieData =
        metrics.length > 0
          ? metrics.map((m, index) => {
              const metricDataPoints = dataPoints.filter((dp) => dp.metricId === m.metricId);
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
      const dataPoints = this.dataPoints();
      const colors = ['#3B82F6', '#FBBF24', '#34D399', '#F87171', '#A78BFA', '#FB7185'];

      const scatterSeries =
        metrics.length > 0
          ? metrics.map((m, i) => {
              const metricDataPoints = dataPoints.filter((dp) => dp.metricId === m.metricId);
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

  private resolveColor(color: string | null | undefined, fallback: string): string {
    if (!color) return fallback;
    if (color.startsWith('var(--')) {
      const varName = color.substring(4, color.length - 1);
      const container = this.chartContainer()?.nativeElement;
      if (container) {
        const resolved = getComputedStyle(container).getPropertyValue(varName).trim();
        if (resolved) return resolved;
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
        const sum = metricDataPoints.reduce((acc, dp) => acc + dp.numericValue, 0);
        return roundToTwoDecimals(sum / metricDataPoints.length);
      }
      case 'latest': {
        const sorted = [...metricDataPoints].sort((a, b) => b.entryDateUtc - a.entryDateUtc);
        return roundToTwoDecimals(sorted[0]?.numericValue || 0);
      }
      case 'first': {
        const sortedAsc = [...metricDataPoints].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
        return roundToTwoDecimals(sortedAsc[0]?.numericValue || 0);
      }
      case 'sum':
      default:
        return roundToTwoDecimals(metricDataPoints.reduce((acc, dp) => acc + dp.numericValue, 0));
    }
  }

  private aggregateGaugeData(metricDataPoints: DataPointViewModel[]): number {
    if (metricDataPoints.length === 0) return 0;
    const strategy = this.gaugeAggregationStrategy();
    const roundToTwoDecimals = (value: number): number => Math.round(value * 100) / 100;
    switch (strategy) {
      case 'average': {
        const sum = metricDataPoints.reduce((acc, dp) => acc + dp.numericValue, 0);
        return roundToTwoDecimals(sum / metricDataPoints.length);
      }
      case 'latest': {
        const sorted = [...metricDataPoints].sort((a, b) => b.entryDateUtc - a.entryDateUtc);
        return roundToTwoDecimals(sorted[0]?.numericValue || 0);
      }
      case 'first': {
        const sortedAsc = [...metricDataPoints].sort((a, b) => a.entryDateUtc - b.entryDateUtc);
        return roundToTwoDecimals(sortedAsc[0]?.numericValue || 0);
      }
      case 'sum':
      default:
        return roundToTwoDecimals(metricDataPoints.reduce((acc, dp) => acc + dp.numericValue, 0));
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
}
