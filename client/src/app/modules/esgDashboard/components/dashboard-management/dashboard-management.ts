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
import { catchError, forkJoin, lastValueFrom, of } from 'rxjs';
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
  SectionBindingModel,
  SectionViewModel,
  UnitOfMeasureViewModel,
} from '../../../dataDashboards/viewmodels';
import { CardFormComponent, type CardFormValue } from './card-form';
import { ChartFormComponent, type ChartFormValue } from './chart-form';
import { ChartMetricsComponent, type ChartMetricFormValue } from './chart-metrics';
import { DashboardFormComponent, type DashboardFormValue } from './dashboard-form';
import { DashboardItemsListComponent, type DashboardItem } from './dashboard-items-list';
import { DashboardListComponent } from './dashboard-list';
import { SectionFormComponent, type SectionFormValue } from './section-form';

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
    SectionFormComponent,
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
        (reorder)="reorderDashboards($event)" />

      <app-dashboard-form
        [isOpen]="isDashboardDialogOpen()"
        [isEditing]="isEditingDashboard()"
        [dashboard]="currentDashboard()"
        (save)="saveDashboard($event)"
        (delete)="deleteDashboard($event.id); closeDashboardDialog()"
        (closeDialog)="closeDashboardDialog()" />

      <app-modal
        [visible]="isChartsDialogOpen()"
        (visibleChange)="isChartsDialogOpen.set($event)"
        title="Manage Content: {{ currentDashboard()?.name }}"
        width="Full"
        height="Full">
        <div class="space-y-4">
          <app-dashboard-items-list
            [items]="dashboardItems()"
            [sections]="dashboardSections()"
            [metricsCount]="chartMetricsCount()"
            [getChartTypeName]="getChartTypeName"
            [getCardTypeName]="getCardTypeName"
            (addChartClick)="openAddChartDialog()"
            (addCardClick)="openAddCardDialog()"
            (addSectionClick)="openAddSectionDialog()"
            (edit)="editItem($event)"
            (editSection)="openEditSectionDialog($event)"
            (metrics)="openMetricsDialog($event)"
            (duplicate)="duplicateItem($event)"
            (reorder)="reorderItems($event)" />
          <ng-template #footer>
            <div class="mt-4 flex w-full justify-end">
              <app-button
                text="Close"
                classes="btn-soft"
                color="Secondary"
                (click)="closeChartsDialog()" />
            </div>
          </ng-template>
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
        [dashboardColumnCount]="currentDashboard()?.columnCount || 2"
        [sectionId]="currentSectionIdForNewItem()"
        [sections]="dashboardSections()"
        (save)="saveCard($event)"
        (delete)="deleteCard($event.id); closeCardDialog()"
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
        [dashboardColumnCount]="currentDashboard()?.columnCount || 2"
        [sectionId]="currentSectionIdForNewItem()"
        [sections]="dashboardSections()"
        [getChartTypeCode]="getChartTypeCode"
        (save)="saveChart($event)"
        (delete)="deleteChart($event.id); closeChartDialog()"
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

      <app-section-form
        [isOpen]="isSectionDialogOpen()"
        [isEditing]="isEditingSection()"
        [section]="currentSection()"
        [dashboardColumnCount]="currentDashboard()?.columnCount || 2"
        (save)="saveSection($event)"
        (delete)="deleteSection($event.id); closeSectionDialog()"
        (closeDialog)="closeSectionDialog()" />
    </div>
  `,
})
export class EsgDashboardManagementComponent {
  private readonly dataDashboardService = inject(DataDashboardService);

  readonly dashboards = input.required<DashboardViewModel[]>();
  /** Metric definitions available for chart and card configuration. */
  readonly metrics = input<MetricViewModel[]>([]);
  /** Unit-of-measure lookup used when labeling metric values. */
  readonly unitOfMeasures = input<UnitOfMeasureViewModel[]>([]);
  readonly dataPoints = input.required<DataPointViewModel[]>();
  /** Chart type lookup used across dashboard editing flows. */
  readonly chartTypes = input<ChartTypeViewModel[]>([]);
  /** Emitted when dashboard-related entities change and parent data should be reloaded. */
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
  protected readonly dashboardSections = signal<SectionViewModel[]>([]);
  protected readonly cardTypes = signal<CardTypeViewModel[]>([]);
  protected readonly chartMetrics = signal<ChartMetricViewModel[]>([]);
  protected readonly chartMetricsCount = signal<Map<number, number>>(new Map());
  protected readonly availableMetrics = signal<MetricViewModel[]>([]);
  protected readonly isSectionDialogOpen = signal(false);
  protected readonly isEditingSection = signal(false);
  protected readonly currentSection = signal<SectionViewModel | null>(null);
  protected readonly currentSectionIdForNewItem = signal<number | null>(null);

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
      columnCount: formValue.columnCount,
      showDateRangePicker: formValue.showDateRangePicker,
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
      sections: this.dataDashboardService.getSectionsByDashboard(dashboard.id),
    }).subscribe({
      next: ({ cardTypes, cards, charts, sections }) => {
        this.cardTypes.set(cardTypes || []);
        this.dashboardCards.set(cards || []);
        this.dashboardCharts.set(charts || []);
        this.dashboardSections.set(sections || []);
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
    this.dashboardSections.set([]);
    this.isCardDialogOpen.set(false);
    this.chartMetricsCount.set(new Map());
  }

  protected openAddCardDialog(sectionId?: number): void {
    this.isEditingCard.set(false);
    this.currentCard.set(null);
    this.currentCardAggregationStrategy.set(null);
    this.currentSectionIdForNewItem.set(sectionId ?? null);
    this.isCardDialogOpen.set(true);
  }

  protected openEditCardDialog(card: CardViewModel): void {
    this.isEditingCard.set(true);
    forkJoin({
      card: this.dataDashboardService.getCardById(card.id).pipe(catchError(() => of(card))),
      aggregation: this.dataDashboardService
        .getCardAggregation(card.id)
        .pipe(catchError(() => of(null))),
    }).subscribe({
      next: ({ card: detailedCard, aggregation }) => {
        this.currentCard.set(detailedCard);
        this.currentCardAggregationStrategy.set(aggregation?.aggregationType || 'average');
        this.isCardDialogOpen.set(true);
      },
      error: () => {
        this.currentCard.set(card);
        this.currentCardAggregationStrategy.set('average');
        this.isCardDialogOpen.set(true);
      },
    });
  }

  protected closeCardDialog(): void {
    this.isCardDialogOpen.set(false);
    this.currentCard.set(null);
    this.currentCardAggregationStrategy.set(null);
    this.currentSectionIdForNewItem.set(null);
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
      sectionId: formValue.sectionId,
      title: formValue.title,
      description: formValue.description || null,
      displayOrder: displayOrder,
      isActive: formValue.isActive,
      backgroundColor: formValue.backgroundColor,
      borderStyle: formValue.borderStyle,
      borderColor: formValue.borderColor,
      showBorder: formValue.showBorder,
      showAggregationStrategy: formValue.showAggregationStrategy,
      prefix: formValue.prefix,
      suffix: formValue.suffix,
      metricTextSize: formValue.metricTextSize,
      metricTextColor: formValue.metricTextColor,
      metricContentJustify: formValue.metricContentJustify,
      contentVerticalAlign: formValue.contentVerticalAlign,
      columnSpan: formValue.columnSpan || 1,
      columnOffset: formValue.columnOffset || 0,
      content: formValue.content,
    };

    if (this.isEditingCard() && current) {
      this.dataDashboardService.updateCard(current.id, cardData).subscribe({
        next: (updatedCard) => {
          this.saveCardAggregation(updatedCard.id, formValue.aggregationStrategy);
        },
        error: (error) => console.error('Failed to update card', error),
      });
    } else {
      this.dataDashboardService.createCard(cardData).subscribe({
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

    if (code.includes('bar')) return 'bar';
    if (code.includes('line')) return 'line';
    if (code.includes('pie')) return 'pie';
    if (code.includes('scatter')) return 'scatter';
    if (code.includes('mixed')) return 'mixed';
    if (code.includes('gauge')) return 'gauge';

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
      const unitName =
        m.unitOfMeasureId != null ? unitOfMeasuresById.get(m.unitOfMeasureId) : undefined;
      if (unitName) {
        map.set(m.id, unitName);
      }
    });
    return map;
  };

  protected openAddChartDialog(sectionId?: number): void {
    this.isEditingChart.set(false);
    this.currentChart.set(null);
    this.chartMetrics.set([]);
    this.currentSectionIdForNewItem.set(sectionId ?? null);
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
    this.currentSectionIdForNewItem.set(null);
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
      sectionId: formValue.sectionId,
      title: formValue.title,
      description: formValue.description || null,
      displayOrder: displayOrder,
      isActive: formValue.isActive,
      refreshIntervalSeconds: 0,
      columnSpan: formValue.columnSpan || 1,
      columnOffset: formValue.columnOffset || 0,
      configurationJson: formValue.configurationJson,
      content: formValue.content,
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
      this.openEditChartDialog(item as ChartViewModel);
    } else if ('cardTypeId' in item) {
      this.openEditCardDialog(item as CardViewModel);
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

  protected duplicateItem(item: DashboardItem): void {
    if ('cardTypeId' in item) {
      this.duplicateCard(item.id);
    }
  }

  protected duplicateCard(id: number): void {
    this.dataDashboardService.duplicateCard(id).subscribe({
      next: () => {
        this.loadCardsForCurrentDashboard();
      },
      error: (error) => console.error('Failed to duplicate card', error),
    });
  }

  protected reorderItems(event: { items: DashboardItem[] }): void {
    const updateRequests = event.items.map((item) => {
      if ('chartTypeId' in item) {
        const chart = item as ChartViewModel;
        const chartData: ChartBindingModel = {
          dashboardId: chart.dashboardId,
          chartTypeId: chart.chartTypeId,
          sectionId: chart.sectionId,
          title: chart.title,
          description: chart.description,
          displayOrder: chart.displayOrder,
          isActive: chart.isActive,
          refreshIntervalSeconds: chart.refreshIntervalSeconds,
          columnSpan: chart.columnSpan,
          columnOffset: chart.columnOffset,
          configurationJson: chart.configurationJson,
          content: chart.content,
        };
        return this.dataDashboardService.updateChart(chart.id, chartData);
      } else if ('cardTypeId' in item) {
        const card = item as CardViewModel;
        const cardData: CardBindingModel = {
          dashboardId: card.dashboardId,
          cardTypeId: card.cardTypeId,
          metricId: card.metricId,
          sectionId: card.sectionId,
          title: card.title,
          description: card.description,
          displayOrder: card.displayOrder,
          isActive: card.isActive,
          backgroundColor: card.backgroundColor,
          borderStyle: card.borderStyle,
          borderColor: card.borderColor,
          showBorder: card.showBorder,
          showAggregationStrategy: card.showAggregationStrategy,
          prefix: card.prefix || null,
          suffix: card.suffix || null,
          metricTextSize: card.metricTextSize,
          metricTextColor: card.metricTextColor,
          metricContentJustify: card.metricContentJustify,
          contentVerticalAlign: card.contentVerticalAlign,
          columnSpan: card.columnSpan,
          columnOffset: card.columnOffset,
          content: card.content,
        };
        return this.dataDashboardService.updateCard(card.id, cardData);
      } else {
        const section = item as SectionViewModel;
        const sectionData: SectionBindingModel = {
          dashboardId: section.dashboardId,
          title: section.title,
          description: section.description,
          displayOrder: section.displayOrder,
          columnCount: section.columnCount,
          columnSpan: section.columnSpan,
          columnOffset: section.columnOffset,
          isCollapsible: section.isCollapsible,
          isCollapsedByDefault: section.isCollapsedByDefault,
          backgroundColor: section.backgroundColor,
          borderStyle: section.borderStyle,
          borderColor: section.borderColor,
          showBorder: section.showBorder,
          titleJustify: section.titleJustify,
          titleSize: section.titleSize,
          descriptionJustify: section.descriptionJustify,
          descriptionSize: section.descriptionSize,
          textColor: section.textColor,
          padding: section.padding,
          isActive: section.isActive,
          content: section.content,
        };
        return this.dataDashboardService.updateSection(section.id, sectionData);
      }
    });

    forkJoin(updateRequests).subscribe({
      next: () => {
        const charts = event.items.filter((i): i is ChartViewModel => 'chartTypeId' in i);
        const cards = event.items.filter((i): i is CardViewModel => 'cardTypeId' in i);
        const sections = event.items.filter(
          (i): i is SectionViewModel => !('chartTypeId' in i) && !('cardTypeId' in i),
        );
        this.dashboardCharts.set(charts);
        this.dashboardCards.set(cards);
        this.dashboardSections.set(sections);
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
        columnCount: dashboard.columnCount,
        showDateRangePicker: dashboard.showDateRangePicker,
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

  protected openAddSectionDialog(): void {
    this.isEditingSection.set(false);
    this.currentSection.set(null);
    this.isSectionDialogOpen.set(true);
  }

  protected openEditSectionDialog(section: SectionViewModel): void {
    this.isEditingSection.set(true);
    this.currentSection.set(section);
    this.isSectionDialogOpen.set(true);
  }

  protected closeSectionDialog(): void {
    this.isSectionDialogOpen.set(false);
    this.currentSection.set(null);
  }

  protected saveSection(formValue: SectionFormValue): void {
    const dashboard = this.currentDashboard();
    if (!dashboard) return;

    const current = this.currentSection();
    const displayOrder = current
      ? current.displayOrder
      : Math.max(0, ...this.dashboardSections().map((s) => s.displayOrder), -1) + 1;

    const sectionData: SectionBindingModel = {
      ...formValue,
      dashboardId: dashboard.id,
      displayOrder: displayOrder,
      columnOffset: formValue.columnOffset || 0,
    };

    if (this.isEditingSection() && current) {
      this.dataDashboardService.updateSection(current.id, sectionData).subscribe({
        next: () => this.loadSectionsForCurrentDashboard(),
        error: (error) => console.error('Failed to update section', error),
      });
    } else {
      this.dataDashboardService.addSection(sectionData).subscribe({
        next: () => this.loadSectionsForCurrentDashboard(),
        error: (error) => console.error('Failed to create section', error),
      });
    }
    this.closeSectionDialog();
  }

  protected deleteSection(id: number): void {
    if (!confirm('Are you sure you want to delete this section?')) {
      return;
    }

    this.dataDashboardService.removeSection(id).subscribe({
      next: () => this.loadSectionsForCurrentDashboard(),
      error: (error) => console.error('Failed to delete section', error),
    });
  }

  private loadSectionsForCurrentDashboard(): void {
    const dashboard = this.currentDashboard();
    if (dashboard) {
      this.dataDashboardService.getSectionsByDashboard(dashboard.id).subscribe({
        next: (sections) => this.dashboardSections.set(sections || []),
        error: (error) => console.error('Failed to load sections', error),
      });
    }
  }

  private getChartTypeIdByCode(code: string): number {
    const chartType = this.chartTypes().find((ct) => ct.code === code);
    return chartType?.id || 0;
  }
}
