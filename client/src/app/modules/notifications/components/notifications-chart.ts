import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { NotificationViewModel } from 'app/services/notifications/notification.viewmodel';
import { ThemeSwitcher } from 'app/services/theme-switcher/theme-switcher';
import { eachDayOfInterval, format, isSameDay, startOfDay } from 'date-fns';
import * as echarts from 'echarts';

@Component({
  selector: 'app-notifications-chart',
  template: `
    <div class="flex flex-col gap-2">
      @if (chartDataPoints() === 0) {
        <div
          class="flex h-64 w-full items-center justify-center rounded-lg border-2 border-dashed border-base-content/10 bg-base-200/30">
          <div class="text-center text-base-content/50">
            <p class="text-lg font-medium">No Data for Selected Date Range</p>
          </div>
        </div>
      }
      <div
        #chartContainer
        class="w-full rounded-lg bg-base-100"
        [class.hidden]="chartDataPoints() === 0"
        style="height: 300px;"></div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationsChart {
  private readonly themeSwitcher = inject(ThemeSwitcher);

  readonly notifications = input.required<NotificationViewModel[]>();
  readonly startDate = input.required<Date>();
  readonly endDate = input.required<Date>();

  /** Emits when a day is selected via bar click */
  readonly daySelected = output<Date>();

  readonly chartContainer = viewChild<ElementRef>('chartContainer');

  private readonly chartInstance = signal<echarts.ECharts | null>(null);
  protected readonly chartDataPoints = computed(() => this.notifications().length);
  private previousTheme = '';

  constructor() {
    effect(() => {
      // Explicitly track inputs
      this.notifications();
      this.startDate();
      this.endDate();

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
    return dataTheme === 'dark';
  }

  private getChartColors() {
    const isDark = this.isDarkMode();
    return {
      text: isDark ? '#e4e4e7' : '#3f3f46',
      axisLine: isDark ? '#3f3f46' : '#e4e4e7',
      splitLine: isDark ? '#27272a' : '#f4f4f5',
      tooltipBg: isDark ? '#18181b' : '#ffffff',
      barColor: '#3b82f6', // primary blue
    };
  }

  private renderChart(): void {
    const containerRef = this.chartContainer();
    if (!containerRef) return;

    const container = containerRef.nativeElement;
    // If hidden (chartDataPoints === 0), clientWidth will be 0.
    // We only want to init/resize if we have data to show.
    if (this.chartDataPoints() > 0) {
      if (container.clientWidth === 0 || container.clientHeight === 0) {
        setTimeout(() => this.renderChart(), 50);
        return;
      }

      let chart = this.chartInstance();
      if (!chart) {
        chart = echarts.init(container);

        // Handle bar click
        chart.on('click', (params: { componentType: string; dataIndex: number }) => {
          if (params.componentType === 'series' && params.dataIndex !== undefined) {
            const days = eachDayOfInterval({ start: this.startDate(), end: this.endDate() });
            const selectedDay = days[params.dataIndex];
            if (selectedDay) {
              this.daySelected.emit(selectedDay);
            }
          }
        });

        this.chartInstance.set(chart);
      } else {
        chart.resize();
      }

      const option = this.getChartOption();
      chart.setOption(option, true);
    } else if (this.chartInstance()) {
      // If we have no data but have a chart instance, clear it
      this.chartInstance()?.clear();
    }
  }

  private getChartOption(): echarts.EChartsOption {
    const data = this.notifications();
    const start = this.startDate();
    const end = this.endDate();
    const colors = this.getChartColors();

    const days = eachDayOfInterval({ start, end });
    const xAxisData = days.map((day) => format(day, 'MMM d'));

    const counts = days.map((day) => {
      const dayStart = startOfDay(day);
      // Ensure we compare at the start of day for both
      return data.filter((n) => isSameDay(new Date(n.createdUtc), dayStart)).length;
    });

    return {
      title: {
        text: 'Notifications Frequency',
        left: 'center',
        textStyle: {
          color: colors.text,
          fontSize: 16,
          fontWeight: 'bold',
        },
      },
      tooltip: {
        trigger: 'axis',
        backgroundColor: colors.tooltipBg,
        textStyle: { color: colors.text },
        axisPointer: { type: 'shadow' },
      },
      grid: {
        left: '3%',
        right: '4%',
        bottom: '3%',
        containLabel: true,
      },
      xAxis: {
        type: 'category',
        data: xAxisData,
        axisLine: { lineStyle: { color: colors.axisLine } },
        axisLabel: { color: colors.text },
      },
      yAxis: {
        type: 'value',
        minInterval: 1,
        axisLine: { lineStyle: { color: colors.axisLine } },
        splitLine: { lineStyle: { color: colors.splitLine } },
        axisLabel: { color: colors.text },
      },
      series: [
        {
          name: 'Notifications',
          type: 'bar',
          data: counts,
          itemStyle: {
            color: colors.barColor,
            borderRadius: [4, 4, 0, 0],
          },
          emphasis: {
            itemStyle: {
              color: '#60a5fa',
            },
          },
        },
      ],
    };
  }
}
