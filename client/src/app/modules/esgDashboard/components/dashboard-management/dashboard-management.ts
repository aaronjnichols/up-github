import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { Button } from 'app/components/button/button';
import { Modal } from 'app/components/modal/modal';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { forkJoin, lastValueFrom } from 'rxjs';
import {
  CardBindingModel,
  CardTypeViewModel,
  CardViewModel,
  ChartBindingModel,
  ChartMetricBindingModel,
  ChartMetricViewModel,
  ChartTypeViewModel,
  ChartViewModel,
  DashboardBindingModel,
  DashboardViewModel,
  DataPointViewModel,
  MetricViewModel,
  UnitOfMeasureViewModel,
} from '../../../dataDashboards/viewmodels';
import { CardFormComponent, type CardFormValue } from './card-form';
import { ChartFormComponent, type ChartFormValue } from './chart-form';
import { ChartMetricsComponent, type ChartMetricFormValue } from './chart-metrics';
import { DashboardFormComponent, type DashboardFormValue } from './dashboard-form';
import { DashboardItemsListComponent, type DashboardItem } from './dashboard-items-list';
import { DashboardListComponent } from './dashboard-list';

@Component({
  selector: 'app-esg-dashboard-management',
  imports: [
    Button,
    CardFormComponent,
    ChartFormComponent,
    ChartMetricsComponent,
    DashboardListComponent,
    DashboardFormComponent,
    DashboardItemsListComponent,
    CommonModule,
    Modal,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-6">
      <app-dashboard-list
        [dashboards]="dashboards()"
        (addClick)="openAddDashboardDialog()"
        (edit)="openEditDashboardDialog($event)"
        (charts)="openChartsDialog($event)"
        (delete)="deleteDashboard($event)"
        (reorder)="reorderDashboards($event)" />

      <app-dashboard-form
        [isOpen]="isDashboardDialogOpen()"
        [isEditing]="isEditingDashboard()"
        [dashboard]="currentDashboard()"
        (save)="saveDashboard($event)"
        (closeDialog)="closeDashboardDialog()" />

      <app-modal
        [visible]="isChartsDialogOpen()"
        (visibleChange)="isChartsDialogOpen.set($event)"
        title="Manage Charts and Cards: {{ currentDashboard()?.name }}"
        width="Large">
        <div class="space-y-4">
          <app-dashboard-items-list
            [items]="dashboardItems()"
            [metricsCount]="chartMetricsCount()"
            [getChartTypeName]="getChartTypeName"
            [getCardTypeName]="getCardTypeName"
            (addChartClick)="openAddChartDialog()"
            (addCardClick)="openAddCardDialog()"
            (edit)="editItem($event)"
            (metrics)="openMetricsDialog($event)"
            (delete)="deleteItem($event)"
            (reorder)="reorderItems($event)" />

          <div class="mt-4 flex justify-end">
            <app-button text="Close" color="Secondary" (click)="closeChartsDialog()" />
          </div>
        </div>
      </app-modal>

      <app-card-form
        [isOpen]="isCardDialogOpen()"
        [isEditing]="isEditingCard()"
        [card]="currentCard()"
        [cardTypes]="cardTypes()"
        [metrics]="metrics()"
        [cardAggregationStrategy]="currentCardAggregationStrategy()"
        [dataPoints]="dataPoints()"
        (save)="saveCard($event)"
        (closeDialog)="closeCardDialog()" />

      <app-chart-form
        [isOpen]="isChartDialogOpen()"
        [isEditing]="isEditingChart()"
        [chart]="currentChart()"
        [chartTypes]="chartTypes()"
        [metrics]="chartMetrics()"
        [metricNames]="getMetricNamesMap()"
        [unitOfMeasures]="getUnitOfMeasuresMap()"
        [dataPoints]="dataPoints()"
        [getChartTypeCode]="getChartTypeCode"
        (save)="saveChart($event)"
        (closeDialog)="closeChartDialog()" />

      <app-chart-metrics
        [isOpen]="isMetricsDialogOpen()"
        [chart]="currentChart()"
        [metrics]="chartMetrics()"
        [availableMetrics]="availableMetrics()"
        [getMetricName]="getMetricName"
        (addMetric)="addChartMetric($event)"
        (updateMetric)="updateChartMetric($event)"
        (deleteMetric)="deleteChartMetric($event)"
        (reorderMetrics)="reorderChartMetrics($event)"
        (closeDialog)="closeMetricsDialog()" />
    </div>
  `,
})
export class EsgDashboardManagementComponent {
  private readonly dataDashboardService = inject(DataDashboardService);

  readonly dashboards = input.required<DashboardViewModel[]>();
  readonly metrics = input<MetricViewModel[]>([]);
  readonly unitOfMeasures = input<UnitOfMeasureViewModel[]>([]);
  readonly dataPoints = input.required<DataPointViewModel[]>();
  readonly chartTypes = input<ChartTypeViewModel[]>([]);
  readonly refresh = output<void>();

  protected readonly isDashboardDialogOpen = signal(false);
  protected readonly isChartsDialogOpen = signal(false);
  protected readonly isChartDialogOpen = signal(false);
  protected readonly isCardDialogOpen = signal(false);
  protected readonly isMetricsDialogOpen = signal(false);
  protected readonly isEditingDashboard = signal(false);
  protected readonly isEditingChart = signal(false);
  protected readonly isEditingCard = signal(false);
  protected readonly currentDashboard = signal<DashboardViewModel | null>(null);
  protected readonly currentChart = signal<ChartViewModel | null>(null);
  protected readonly currentCard = signal<CardViewModel | null>(null);
  protected readonly currentCardAggregationStrategy = signal<string | null>(null);

  protected readonly dashboardCharts = signal<ChartViewModel[]>([]);
  protected readonly dashboardCards = signal<CardViewModel[]>([]);
  protected readonly cardTypes = signal<CardTypeViewModel[]>([]);
  protected readonly chartMetrics = signal<ChartMetricViewModel[]>([]);
  protected readonly chartMetricsCount = signal<Map<number, number>>(new Map());
  protected readonly availableMetrics = signal<MetricViewModel[]>([]);

  protected readonly dashboardItems = computed(() => {
    const charts = this.dashboardCharts();
    const cards = this.dashboardCards();
    return [...charts, ...cards].sort((a, b) => a.displayOrder - b.displayOrder);
  });

  protected openAddDashboardDialog(): void {
    this.isEditingDashboard.set(false);
    this.currentDashboard.set(null);
    this.isDashboardDialogOpen.set(true);
  }

  protected openEditDashboardDialog(dashboard: DashboardViewModel): void {
    this.isEditingDashboard.set(true);
    this.currentDashboard.set(dashboard);
    this.isDashboardDialogOpen.set(true);
  }

  protected closeDashboardDialog(): void {
    this.isDashboardDialogOpen.set(false);
  }

  protected saveDashboard(formValue: DashboardFormValue): void {
    const current = this.currentDashboard();
    const displayOrder = current
      ? current.displayOrder
      : Math.max(0, ...this.dashboards().map((d) => d.displayOrder), -1) + 1;

    const dashboardData: DashboardBindingModel = {
      applicationCode: 'ESG',
      name: formValue.name,
      description: formValue.description,
      isPublic: formValue.isPublic,
      displayOrder: displayOrder,
    };

    if (this.isEditingDashboard() && current) {
      this.dataDashboardService.updateDashboard(current.id, dashboardData).subscribe({
        next: () => {
          this.refresh.emit();
          this.closeDashboardDialog();
        },
        error: (error) => console.error('Failed to save dashboard', error),
      });
    } else {
      this.dataDashboardService.addDashboard(dashboardData).subscribe({
        next: () => {
          this.refresh.emit();
          this.closeDashboardDialog();
        },
        error: (error) => console.error('Failed to save dashboard', error),
      });
    }
  }

  protected deleteDashboard(id: number): void {
    if (!confirm('Are you sure you want to delete this dashboard?')) {
      return;
    }

    this.dataDashboardService.removeDashboard(id).subscribe({
      next: () => this.refresh.emit(),
      error: (error) => console.error('Failed to delete dashboard', error),
    });
  }

  protected openChartsDialog(dashboard: DashboardViewModel): void {
    this.currentDashboard.set(dashboard);

    forkJoin({
      cardTypes: this.dataDashboardService.getCardTypes(),
      cards: this.dataDashboardService.getCardsByDashboard(dashboard.id),
      charts: this.dataDashboardService.getChartsByDashboard(dashboard.id),
    }).subscribe({
      next: ({ cardTypes, cards, charts }) => {
        this.cardTypes.set(cardTypes || []);
        this.dashboardCards.set(cards || []);
        this.dashboardCharts.set(charts || []);
        this.loadMetricsCountsForCharts(charts || []);
        this.isChartsDialogOpen.set(true);
      },
      error: (error) => console.error('Failed to load charts/cards', error),
    });
  }

  protected closeChartsDialog(): void {
    this.isChartsDialogOpen.set(false);
    this.currentDashboard.set(null);
    this.dashboardCharts.set([]);
    this.dashboardCards.set([]);
    this.isCardDialogOpen.set(false);
    this.chartMetricsCount.set(new Map());
  }

  protected openAddCardDialog(): void {
    this.isEditingCard.set(false);
    this.currentCard.set(null);
    this.currentCardAggregationStrategy.set(null);
    this.isCardDialogOpen.set(true);
  }

  protected openEditCardDialog(card: CardViewModel): void {
    this.isEditingCard.set(true);
    this.currentCard.set(card);
    this.dataDashboardService.getCardAggregation(card.id).subscribe({
      next: (aggregation) => {
        this.currentCardAggregationStrategy.set(aggregation?.aggregationType || 'average');
      },
      error: () => {
        this.currentCardAggregationStrategy.set('average');
      },
    });
    this.isCardDialogOpen.set(true);
  }

  protected closeCardDialog(): void {
    this.isCardDialogOpen.set(false);
    this.currentCard.set(null);
    this.currentCardAggregationStrategy.set(null);
  }

  protected saveCard(formValue: CardFormValue): void {
    const dashboard = this.currentDashboard();
    if (!dashboard) return;

    const current = this.currentCard();
    const displayOrder = current
      ? current.displayOrder
      : Math.max(0, ...this.dashboardCards().map((c) => c.displayOrder), -1) + 1;

    const cardData: CardBindingModel = {
      dashboardId: dashboard.id,
      cardTypeId: formValue.cardTypeId,
      metricId: formValue.metricId,
      title: formValue.title,
      description: formValue.description || null,
      displayOrder: displayOrder,
      isActive: formValue.isActive,
      metricColor: formValue.metricColor,
      metricSize: formValue.metricSize,
      backgroundColor: formValue.backgroundColor,
      borderStyle: formValue.borderStyle,
      borderColor: formValue.borderColor,
      showBorder: formValue.showBorder,
      titleJustify: formValue.titleJustify,
      descriptionJustify: formValue.descriptionJustify,
      metricJustify: formValue.metricJustify,
    };

    if (this.isEditingCard() && current) {
      this.dataDashboardService.updateCard(current.id, cardData).subscribe({
        next: (updatedCard) => {
          this.saveCardAggregation(updatedCard.id, formValue.aggregationStrategy);
        },
        error: (error) => console.error('Failed to update card', error),
      });
    } else {
      this.dataDashboardService.addCard(cardData).subscribe({
        next: (createdCard) => {
          this.saveCardAggregation(createdCard.id, formValue.aggregationStrategy);
        },
        error: (error) => console.error('Failed to save card', error),
      });
    }
  }

  private saveCardAggregation(cardId: number, aggregationType: string): void {
    this.dataDashboardService.getCardAggregation(cardId).subscribe({
      next: (existingAggregation) => {
        if (existingAggregation) {
          this.dataDashboardService
            .updateCardAggregation(existingAggregation.id, {
              cardId: cardId,
              aggregationType: aggregationType,
            })
            .subscribe({
              next: () => {
                this.loadCardsForCurrentDashboard();
                this.closeCardDialog();
              },
              error: (error) => console.error('Failed to update card aggregation', error),
            });
        } else {
          this.dataDashboardService
            .addCardAggregation({
              cardId: cardId,
              aggregationType: aggregationType,
            })
            .subscribe({
              next: () => {
                this.loadCardsForCurrentDashboard();
                this.closeCardDialog();
              },
              error: (error) => console.error('Failed to create card aggregation', error),
            });
        }
      },
      error: () => {
        this.dataDashboardService
          .addCardAggregation({
            cardId: cardId,
            aggregationType: aggregationType,
          })
          .subscribe({
            next: () => {
              this.loadCardsForCurrentDashboard();
              this.closeCardDialog();
            },
            error: (error) => console.error('Failed to create card aggregation', error),
          });
      },
    });
  }

  private loadMetricsCountsForCharts(charts: ChartViewModel[]): void {
    const countsMap = new Map<number, number>();
    const loadPromises = charts.map((chart) => {
      const metricsObservable = this.dataDashboardService.getChartMetrics(chart.id);
      if (!metricsObservable) {
        countsMap.set(chart.id, 0);
        return Promise.resolve();
      }
      return lastValueFrom(metricsObservable, { defaultValue: [] })
        .then((metrics) => {
          countsMap.set(chart.id, (metrics || []).length);
        })
        .catch((error) => {
          console.error('Failed to load chart metrics count', error);
          countsMap.set(chart.id, 0);
        });
    });

    Promise.all(loadPromises).then(() => {
      this.chartMetricsCount.set(countsMap);
    });
  }

  protected getChartTypeName = (chartTypeId: number): string => {
    const chartType = this.chartTypes().find((ct) => ct.id === chartTypeId);
    return chartType ? chartType.name : 'Unknown';
  };

  protected getCardTypeName = (cardTypeId: number): string => {
    const cardType = this.cardTypes().find((ct) => ct.id === cardTypeId);
    return cardType ? cardType.name : 'Unknown';
  };

  protected getChartTypeCode = (chartTypeId: number): string => {
    const chartType = this.chartTypes().find((ct) => ct.id === chartTypeId);
    if (!chartType) return 'bar';
    const code = chartType.code.toLowerCase().trim();
    if (
      code === 'bar' ||
      code === 'pie' ||
      code === 'scatter' ||
      code === 'line' ||
      code === 'mixed'
    ) {
      return code;
    }
    return 'bar';
  };

  protected getMetricName = (metricId: number): string => {
    const metric = this.metrics().find((m) => m.id === metricId);
    return metric ? metric.name : 'Unknown';
  };

  protected getMetricNamesMap = (): Map<number, string> => {
    const map = new Map<number, string>();
    this.availableMetrics().forEach((m) => map.set(m.id, m.name));
    return map;
  };

  protected getUnitOfMeasuresMap = (): Map<number, string> => {
    const unitOfMeasuresById = new Map(this.unitOfMeasures().map((u) => [u.id, u.name]));
    const map = new Map<number, string>();
    this.availableMetrics().forEach((m) => {
      const unitName = unitOfMeasuresById.get(m.unitOfMeasureId);
      if (unitName) {
        map.set(m.id, unitName);
      }
    });
    return map;
  };

  protected openAddChartDialog(): void {
    this.isEditingChart.set(false);
    this.currentChart.set(null);
    this.chartMetrics.set([]);
    this.isChartDialogOpen.set(true);
  }

  protected openEditChartDialog(chart: ChartViewModel): void {
    this.isEditingChart.set(true);
    this.currentChart.set(chart);
    this.availableMetrics.set(this.metrics());
    this.dataDashboardService.getChartMetrics(chart.id).subscribe({
      next: (metrics) => this.chartMetrics.set(metrics || []),
      error: (error) => console.error('Failed to load chart metrics', error),
    });
    this.isChartDialogOpen.set(true);
  }

  protected closeChartDialog(): void {
    this.isChartDialogOpen.set(false);
    this.chartMetrics.set([]);
  }

  protected saveChart(formValue: ChartFormValue): void {
    const dashboard = this.currentDashboard();
    if (!dashboard) return;

    const current = this.currentChart();
    const displayOrder = current
      ? current.displayOrder
      : Math.max(0, ...this.dashboardCharts().map((c) => c.displayOrder), -1) + 1;

    const chartData: ChartBindingModel = {
      dashboardId: dashboard.id,
      chartTypeId: formValue.chartTypeId,
      title: formValue.title,
      description: formValue.description || null,
      displayOrder: displayOrder,
      isActive: formValue.isActive,
      refreshIntervalSeconds: 0,
    };

    if (this.isEditingChart() && current) {
      this.dataDashboardService.updateChart(current.id, chartData).subscribe({
        next: () => {
          this.loadChartsForCurrentDashboard();
          this.closeChartDialog();
        },
        error: (error) => console.error('Failed to save chart', error),
      });
    } else {
      this.dataDashboardService.addChart(chartData).subscribe({
        next: () => {
          this.loadChartsForCurrentDashboard();
          this.closeChartDialog();
        },
        error: (error) => console.error('Failed to save chart', error),
      });
    }
  }

  protected deleteChart(id: number): void {
    if (!confirm('Are you sure you want to delete this chart?')) {
      return;
    }

    this.dataDashboardService.removeChart(id).subscribe({
      next: () => this.loadChartsForCurrentDashboard(),
      error: (error) => console.error('Failed to delete chart', error),
    });
  }

  private loadChartsForCurrentDashboard(): void {
    const dashboard = this.currentDashboard();
    if (dashboard) {
      this.dataDashboardService.getChartsByDashboard(dashboard.id).subscribe({
        next: (charts) => this.dashboardCharts.set(charts || []),
        error: (error) => console.error('Failed to load charts', error),
      });
    }
  }

  private loadCardsForCurrentDashboard(): void {
    const dashboard = this.currentDashboard();
    if (dashboard) {
      this.dataDashboardService.getCardsByDashboard(dashboard.id).subscribe({
        next: (cards) => this.dashboardCards.set(cards || []),
        error: (error) => console.error('Failed to load cards', error),
      });
    }
  }

  protected openMetricsDialog(chart: ChartViewModel): void {
    this.currentChart.set(chart);
    this.availableMetrics.set(this.metrics());
    this.dataDashboardService.getChartMetrics(chart.id).subscribe({
      next: (metrics) => {
        this.chartMetrics.set(metrics || []);
        this.isMetricsDialogOpen.set(true);
      },
      error: (error) => console.error('Failed to load chart metrics', error),
    });
  }

  protected closeMetricsDialog(): void {
    this.isMetricsDialogOpen.set(false);
    this.currentChart.set(null);
    this.chartMetrics.set([]);
  }

  protected addChartMetric(metricData: ChartMetricFormValue): void {
    const chart = this.currentChart();
    if (!chart) return;

    const displayOrder = Math.max(0, ...this.chartMetrics().map((m) => m.displayOrder), -1) + 1;

    const chartMetricData: ChartMetricBindingModel = {
      chartId: chart.id,
      metricId: metricData.metricId,
      displayOrder: displayOrder,
      isVisibleByDefault: metricData.isVisibleByDefault,
      color: metricData.color,
      chartType: metricData.chartType,
      yAxisId: metricData.yAxisId,
    };

    this.dataDashboardService.addChartMetric(chartMetricData).subscribe({
      next: () => this.loadMetricsForCurrentChart(),
      error: (error) => console.error('Failed to add chart metric', error),
    });
  }

  protected updateChartMetric(event: { id: number; value: ChartMetricFormValue }): void {
    const chart = this.currentChart();
    if (!chart) return;

    const currentMetric = this.chartMetrics().find((m) => m.id === event.id);
    const displayOrder = currentMetric ? currentMetric.displayOrder : 0;

    const chartMetricData: ChartMetricBindingModel = {
      chartId: chart.id,
      metricId: event.value.metricId,
      displayOrder: displayOrder,
      isVisibleByDefault: event.value.isVisibleByDefault,
      color: event.value.color,
      chartType: event.value.chartType,
      yAxisId: event.value.yAxisId,
    };

    this.dataDashboardService.updateChartMetric(event.id, chartMetricData).subscribe({
      next: () => this.loadMetricsForCurrentChart(),
      error: (error) => console.error('Failed to update chart metric', error),
    });
  }

  protected deleteChartMetric(id: number): void {
    if (!confirm('Are you sure you want to delete this chart metric?')) {
      return;
    }

    this.dataDashboardService.removeChartMetric(id).subscribe({
      next: () => this.loadMetricsForCurrentChart(),
      error: (error) => console.error('Failed to delete chart metric', error),
    });
  }

  private loadMetricsForCurrentChart(): void {
    const chart = this.currentChart();
    if (chart) {
      this.dataDashboardService.getChartMetrics(chart.id).subscribe({
        next: (metrics) => {
          this.chartMetrics.set(metrics || []);
          const countsMap = new Map(this.chartMetricsCount());
          countsMap.set(chart.id, (metrics || []).length);
          this.chartMetricsCount.set(countsMap);
        },
        error: (error) => console.error('Failed to load chart metrics', error),
      });
    }
  }

  protected editItem(item: DashboardItem): void {
    if ('chartTypeId' in item) {
      this.openEditChartDialog(item);
    } else {
      this.openEditCardDialog(item);
    }
  }

  protected deleteItem(item: DashboardItem): void {
    if ('chartTypeId' in item) {
      this.deleteChart(item.id);
    } else {
      this.deleteCard(item.id);
    }
  }

  protected deleteCard(id: number): void {
    if (!confirm('Are you sure you want to delete this card?')) {
      return;
    }

    this.dataDashboardService.removeCard(id).subscribe({
      next: () => this.loadCardsForCurrentDashboard(),
      error: (error) => console.error('Failed to delete card', error),
    });
  }

  protected reorderItems(event: { items: DashboardItem[] }): void {
    const updateRequests = event.items.map((item) => {
      if ('chartTypeId' in item) {
        const chart = item as ChartViewModel;
        const chartData: ChartBindingModel = {
          dashboardId: chart.dashboardId,
          chartTypeId: chart.chartTypeId,
          title: chart.title,
          description: chart.description,
          displayOrder: chart.displayOrder,
          isActive: chart.isActive,
          refreshIntervalSeconds: chart.refreshIntervalSeconds,
        };
        return this.dataDashboardService.updateChart(chart.id, chartData);
      } else {
        const card = item as CardViewModel;
        const cardData: CardBindingModel = {
          dashboardId: card.dashboardId,
          cardTypeId: card.cardTypeId,
          metricId: card.metricId,
          title: card.title,
          description: card.description,
          displayOrder: card.displayOrder,
          isActive: card.isActive,
          metricColor: card.metricColor,
          metricSize: card.metricSize,
          backgroundColor: card.backgroundColor,
          borderStyle: card.borderStyle,
          borderColor: card.borderColor,
          showBorder: card.showBorder,
          titleJustify: card.titleJustify,
          descriptionJustify: card.descriptionJustify,
          metricJustify: card.metricJustify,
        };
        return this.dataDashboardService.updateCard(card.id, cardData);
      }
    });

    forkJoin(updateRequests).subscribe({
      next: () => {
        const charts = event.items.filter((i): i is ChartViewModel => 'chartTypeId' in i);
        const cards = event.items.filter((i): i is CardViewModel => 'cardTypeId' in i);
        this.dashboardCharts.set(charts);
        this.dashboardCards.set(cards);
      },
      error: (error) => console.error('Failed to update item order', error),
    });
  }

  protected reorderDashboards(event: { dashboards: DashboardViewModel[] }): void {
    const updateRequests = event.dashboards.map((dashboard) => {
      const dashboardData: DashboardBindingModel = {
        applicationCode: 'ESG',
        name: dashboard.name,
        description: dashboard.description,
        isPublic: dashboard.isPublic,
        displayOrder: dashboard.displayOrder,
      };
      return this.dataDashboardService.updateDashboard(dashboard.id, dashboardData);
    });

    forkJoin(updateRequests).subscribe({
      next: () => this.refresh.emit(),
      error: (error) => console.error('Failed to update dashboard order', error),
    });
  }

  protected reorderChartMetrics(event: { metrics: ChartMetricViewModel[] }): void {
    const chart = this.currentChart();
    if (!chart) return;

    const updateRequests = event.metrics.map((metric) => {
      const chartMetricData: ChartMetricBindingModel = {
        chartId: chart.id,
        metricId: metric.metricId,
        displayOrder: metric.displayOrder,
        isVisibleByDefault: metric.isVisibleByDefault,
        color: metric.color,
        chartType: metric.chartType,
        yAxisId: metric.yAxisId,
      };
      return this.dataDashboardService.updateChartMetric(metric.id, chartMetricData);
    });

    forkJoin(updateRequests).subscribe({
      next: () => this.chartMetrics.set(event.metrics),
      error: (error) => console.error('Failed to update metric order', error),
    });
  }
}
