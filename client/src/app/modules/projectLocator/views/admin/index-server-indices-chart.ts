import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  viewChild,
} from '@angular/core';
import { IndexServerIndicesViewModel } from 'app/modules/projectLocator/services/admin.service';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';
import * as echarts from 'echarts';

@Component({
  selector: 'app-index-server-indices-chart',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="grid grid-cols-1 gap-6 lg:grid-cols-2">
      <div class="rounded-lg border border-base-300 bg-base-200 p-4">
        <h3 class="mb-4 text-lg font-semibold">Total Index Size per Server</h3>
        <div #indicesPerServerChart class="h-80"></div>
      </div>
      <div class="rounded-lg border border-base-300 bg-base-200 p-4">
        <h3 class="mb-4 text-lg font-semibold">Index Count Distribution</h3>
        <div #indexDistributionChart class="h-80"></div>
      </div>
      <div class="rounded-lg border border-base-300 bg-base-200 p-4 lg:col-span-2">
        <h3 class="mb-4 text-lg font-semibold">Top 10 Index Sizes</h3>
        <div #indexSizesChart class="h-80"></div>
      </div>
    </div>
  `,
})
export class IndexServerIndicesChart {
  private readonly themeSwitcher = inject(ThemeSwitcher);

  readonly indexServerIndices = input<IndexServerIndicesViewModel[]>([]);

  protected readonly indicesPerServerChartRef = viewChild<ElementRef>('indicesPerServerChart');
  protected readonly indexDistributionChartRef = viewChild<ElementRef>('indexDistributionChart');
  protected readonly indexSizesChartRef = viewChild<ElementRef>('indexSizesChart');

  private indicesPerServerChart: echarts.ECharts | null = null;
  private indexDistributionChart: echarts.ECharts | null = null;
  private indexSizesChart: echarts.ECharts | null = null;

  protected chartData = computed(() => {
    const data = this.indexServerIndices();
    return {
      serverNames: data.map((d) => d.indexServer.name),
      indicesCounts: data.map((d) => d.indices.length),
      totalIndices: data.reduce((sum, d) => sum + d.indices.length, 0),
      totalSizesPerServer: data.map((d) =>
        d.indices.reduce((sum, index) => sum + this.parseSizeToBytes(index.size), 0),
      ),
    };
  });

  constructor() {
    effect(() => {
      const data = this.chartData();
      const theme = this.themeSwitcher.selectedTheme();

      if (data.serverNames.length > 0) {
        setTimeout(() => {
          this.initIndicesPerServerChart(data, theme);
          this.initIndexDistributionChart(data, theme);
          this.initIndexSizesChart(theme);
        }, 0);
      }
    });
  }

  private initIndicesPerServerChart(
    data: {
      serverNames: string[];
      indicesCounts: number[];
      totalIndices: number;
      totalSizesPerServer: number[];
    },
    theme: string,
  ): void {
    const chartRef = this.indicesPerServerChartRef();
    if (!chartRef) return;

    if (this.indicesPerServerChart) {
      this.indicesPerServerChart.dispose();
    }
    this.indicesPerServerChart = echarts.init(chartRef.nativeElement, theme);

    const option: echarts.EChartsOption = {
      backgroundColor: 'transparent',
      tooltip: {
        formatter: (params: unknown) => {
          const param = params as { name: string; value: number };
          const sizeInGb = (param.value / (1024 * 1024 * 1024)).toFixed(2);
          return `${param.name}<br/>Size: ${sizeInGb} GB`;
        },
      },
      xAxis: {
        type: 'category',
        data: data.serverNames,
        axisLabel: { interval: 0, rotate: 45 },
      },
      yAxis: {
        type: 'value',
        axisLabel: {
          formatter: (value: number) => `${(value / (1024 * 1024 * 1024)).toFixed(1)} GB`,
        },
      },
      series: [
        {
          data: data.totalSizesPerServer.map((size) => ({
            value: size,
            itemStyle: { color: '#8b5cf6' },
          })),
          type: 'bar',
        },
      ],
      grid: { bottom: 80 },
    };

    this.indicesPerServerChart.setOption(option);
  }

  private initIndexDistributionChart(
    data: {
      serverNames: string[];
      indicesCounts: number[];
      totalIndices: number;
    },
    theme: string,
  ): void {
    const chartRef = this.indexDistributionChartRef();
    if (!chartRef) return;

    if (this.indexDistributionChart) {
      this.indexDistributionChart.dispose();
    }
    this.indexDistributionChart = echarts.init(chartRef.nativeElement, theme);

    const option: echarts.EChartsOption = {
      backgroundColor: 'transparent',
      tooltip: { formatter: '{b}: {c} ({d}%)' },
      series: [
        {
          data: data.serverNames.map((name, index) => ({
            value: data.indicesCounts[index],
            name: name,
          })),
          type: 'pie',
          radius: '50%',
        },
      ],
    };

    this.indexDistributionChart.setOption(option);
  }

  private initIndexSizesChart(theme: string): void {
    const chartRef = this.indexSizesChartRef();
    if (!chartRef) return;

    if (this.indexSizesChart) {
      this.indexSizesChart.dispose();
    }
    this.indexSizesChart = echarts.init(chartRef.nativeElement, theme);

    const data = this.indexServerIndices();
    const allIndices = data.flatMap((serverData) =>
      serverData.indices.map((index) => ({
        name: `${serverData.indexServer.name} - ${index.name}`,
        size: index.size,
        documentCount: index.documentCount,
      })),
    );

    const sortedIndices = allIndices
      .sort((a, b) => {
        const aSize = this.parseSizeToBytes(a.size);
        const bSize = this.parseSizeToBytes(b.size);
        return bSize - aSize;
      })
      .slice(0, 10);

    const option: echarts.EChartsOption = {
      backgroundColor: 'transparent',
      tooltip: {
        formatter: (params: unknown) => {
          const param = params as { name: string; value: number };
          const sizeInGb = (param.value / (1024 * 1024 * 1024)).toFixed(2);
          return `${param.name}<br/>Size: ${sizeInGb} GB`;
        },
      },
      xAxis: {
        type: 'category',
        data: sortedIndices.map((d) => d.name),
        axisLabel: { interval: 0, rotate: 45 },
      },
      yAxis: {
        type: 'value',
        axisLabel: {
          formatter: (value: number) => `${(value / (1024 * 1024 * 1024)).toFixed(1)} GB`,
        },
      },
      series: [
        {
          data: sortedIndices.map((d) => ({
            value: this.parseSizeToBytes(d.size),
            itemStyle: { color: '#06b6d4' },
          })),
          type: 'bar',
        },
      ],
      grid: { bottom: 80 },
    };

    this.indexSizesChart.setOption(option);
  }

  private parseSizeToBytes(sizeStr: string): number {
    const units: Record<string, number> = {
      b: 1,
      kb: 1024,
      mb: 1024 * 1024,
      gb: 1024 * 1024 * 1024,
      tb: 1024 * 1024 * 1024 * 1024,
    };

    const match = sizeStr.toLowerCase().match(/^([\d.]+)\s*([a-z]+)$/);
    if (!match) return 0;

    const value = parseFloat(match[1]);
    const unit = match[2];
    return value * (units[unit] || 1);
  }
}
