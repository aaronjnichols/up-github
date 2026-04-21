import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from 'environments/environment';
import {
  CardAggregationBindingModel,
  CardAggregationViewModel,
  CardBindingModel,
  CardDateRangeFilterBindingModel,
  CardDateRangeFilterViewModel,
  CardTypeBindingModel,
  CardTypeViewModel,
  CardViewModel,
  CategoryBindingModel,
  CategoryViewModel,
  ChartAggregationBindingModel,
  ChartAggregationViewModel,
  ChartBindingModel,
  ChartDateRangeFilterBindingModel,
  ChartDateRangeFilterViewModel,
  ChartMetricBindingModel,
  ChartMetricViewModel,
  ChartTypeBindingModel,
  ChartTypeViewModel,
  ChartViewModel,
  DashboardBindingModel,
  DashboardViewModel,
  DataPointBindingModel,
  DataPointViewModel,
  DateOptionBindingModel,
  DateOptionViewModel,
  MetricBindingModel,
  MetricViewModel,
  SectionBindingModel,
  SectionViewModel,
  TableBindingModel,
  TableViewModel,
  UnitOfMeasureBindingModel,
  UnitOfMeasureViewModel,
  ValueTypeBindingModel,
  ValueTypeViewModel,
} from '../../dataDashboards/viewmodels';

@Injectable({
  providedIn: 'root',
})
export class DataDashboardService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/data-dashboards`;

  private formatDateOnly(date: Date): string {
    return date.toISOString().split('T')[0];
  }

  getCategories(applicationCode: string) {
    return this.http.get<CategoryViewModel[]>(
      `${this.apiUrl}/categories?applicationCode=${applicationCode}`,
    );
  }

  getCategoryById(id: number) {
    return this.http.get<CategoryViewModel>(`${this.apiUrl}/categories/${id}`);
  }

  addCategory(category: CategoryBindingModel) {
    return this.http.post<CategoryViewModel>(`${this.apiUrl}/categories`, category);
  }

  updateCategory(id: number, category: CategoryBindingModel) {
    return this.http.put<CategoryViewModel>(`${this.apiUrl}/categories/${id}`, category);
  }

  removeCategory(id: number) {
    return this.http.delete(`${this.apiUrl}/categories/${id}`);
  }

  getMetrics(applicationCode: string) {
    return this.http.get<MetricViewModel[]>(
      `${this.apiUrl}/metrics?applicationCode=${applicationCode}`,
    );
  }

  getMetricById(id: number) {
    return this.http.get<MetricViewModel>(`${this.apiUrl}/metrics/${id}`);
  }

  addMetric(metric: MetricBindingModel) {
    return this.http.post<MetricViewModel>(`${this.apiUrl}/metrics`, metric);
  }

  updateMetric(id: number, metric: MetricBindingModel) {
    return this.http.put<MetricViewModel>(`${this.apiUrl}/metrics/${id}`, metric);
  }

  removeMetric(id: number) {
    return this.http.delete(`${this.apiUrl}/metrics/${id}`);
  }

  getDataPoints(applicationCode: string, startDate?: Date, endDate?: Date) {
    let params = new HttpParams().set('applicationCode', applicationCode);
    if (startDate) {
      params = params.set('startDate', this.formatDateOnly(startDate));
    }
    if (endDate) {
      params = params.set('endDate', this.formatDateOnly(endDate));
    }
    return this.http.get<DataPointViewModel[]>(`${this.apiUrl}/datapoints`, { params });
  }

  getDataPointById(id: number) {
    return this.http.get<DataPointViewModel>(`${this.apiUrl}/datapoints/${id}`);
  }

  addDataPoint(dataPoint: DataPointBindingModel) {
    return this.http.post<DataPointViewModel>(`${this.apiUrl}/datapoints`, dataPoint);
  }

  updateDataPoint(id: number, dataPoint: DataPointBindingModel) {
    return this.http.put<DataPointViewModel>(`${this.apiUrl}/datapoints/${id}`, dataPoint);
  }

  removeDataPoint(id: number) {
    return this.http.delete(`${this.apiUrl}/datapoints/${id}`);
  }

  getValueTypes(applicationCode: string) {
    return this.http.get<ValueTypeViewModel[]>(
      `${this.apiUrl}/valuetypes?applicationCode=${applicationCode}`,
    );
  }

  getValueTypeById(id: number) {
    return this.http.get<ValueTypeViewModel>(`${this.apiUrl}/valuetypes/${id}`);
  }

  addValueType(valueType: ValueTypeBindingModel) {
    return this.http.post<ValueTypeViewModel>(`${this.apiUrl}/valuetypes`, valueType);
  }

  updateValueType(id: number, valueType: ValueTypeBindingModel) {
    return this.http.put<ValueTypeViewModel>(`${this.apiUrl}/valuetypes/${id}`, valueType);
  }

  removeValueType(id: number) {
    return this.http.delete(`${this.apiUrl}/valuetypes/${id}`);
  }

  getUnitOfMeasures() {
    return this.http.get<UnitOfMeasureViewModel[]>(`${this.apiUrl}/unitsofmeasure`);
  }

  getUnitOfMeasureById(id: number) {
    return this.http.get<UnitOfMeasureViewModel>(`${this.apiUrl}/unitsofmeasure/${id}`);
  }

  addUnitOfMeasure(unitOfMeasure: UnitOfMeasureBindingModel) {
    return this.http.post<UnitOfMeasureViewModel>(`${this.apiUrl}/unitsofmeasure`, unitOfMeasure);
  }

  updateUnitOfMeasure(id: number, unitOfMeasure: UnitOfMeasureBindingModel) {
    return this.http.put<UnitOfMeasureViewModel>(
      `${this.apiUrl}/unitsofmeasure/${id}`,
      unitOfMeasure,
    );
  }

  removeUnitOfMeasure(id: number) {
    return this.http.delete(`${this.apiUrl}/unitsofmeasure/${id}`);
  }

  getDashboards(applicationCode: string, includePrivate = false) {
    let params = new HttpParams().set('applicationCode', applicationCode);
    if (includePrivate) {
      params = params.set('includePrivate', 'true');
    }
    return this.http.get<DashboardViewModel[]>(`${this.apiUrl}/dashboards`, { params });
  }

  getDashboardById(id: number) {
    return this.http.get<DashboardViewModel>(`${this.apiUrl}/dashboards/${id}`);
  }

  getDashboardsByOwner(userId: string) {
    return this.http.get<DashboardViewModel[]>(`${this.apiUrl}/dashboards/owner/${userId}`);
  }

  addDashboard(dashboard: DashboardBindingModel) {
    return this.http.post<DashboardViewModel>(`${this.apiUrl}/dashboards`, dashboard);
  }

  updateDashboard(id: number, dashboard: DashboardBindingModel) {
    return this.http.put<DashboardViewModel>(`${this.apiUrl}/dashboards/${id}`, dashboard);
  }

  removeDashboard(id: number) {
    return this.http.delete(`${this.apiUrl}/dashboards/${id}`);
  }

  getDateOptionsByDashboard(dashboardId: number) {
    return this.http.get<DateOptionViewModel[]>(
      `${this.apiUrl}/dateoptions/dashboard/${dashboardId}`,
    );
  }

  getDateOptionsBySection(sectionId: number) {
    return this.http.get<DateOptionViewModel[]>(`${this.apiUrl}/dateoptions/section/${sectionId}`);
  }

  getDateOptionById(id: number) {
    return this.http.get<DateOptionViewModel>(`${this.apiUrl}/dateoptions/${id}`);
  }

  addDateOption(dateOption: DateOptionBindingModel) {
    return this.http.post<DateOptionViewModel>(`${this.apiUrl}/dateoptions`, dateOption);
  }

  updateDateOption(id: number, dateOption: DateOptionBindingModel) {
    return this.http.put<DateOptionViewModel>(`${this.apiUrl}/dateoptions/${id}`, dateOption);
  }

  removeDateOption(id: number) {
    return this.http.delete(`${this.apiUrl}/dateoptions/${id}`);
  }

  getSectionsByDashboard(dashboardId: number, includeInactive = false) {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<SectionViewModel[]>(`${this.apiUrl}/sections/dashboard/${dashboardId}`, {
      params,
    });
  }

  getSectionById(id: number) {
    return this.http.get<SectionViewModel>(`${this.apiUrl}/sections/${id}`);
  }

  addSection(section: SectionBindingModel) {
    return this.http.post<SectionViewModel>(`${this.apiUrl}/sections`, section);
  }

  updateSection(id: number, section: SectionBindingModel) {
    return this.http.put<SectionViewModel>(`${this.apiUrl}/sections/${id}`, section);
  }

  removeSection(id: number) {
    return this.http.delete(`${this.apiUrl}/sections/${id}`);
  }

  getChartTypes() {
    return this.http.get<ChartTypeViewModel[]>(`${this.apiUrl}/charttypes`);
  }

  getChartTypeById(id: number) {
    return this.http.get<ChartTypeViewModel>(`${this.apiUrl}/charttypes/${id}`);
  }

  addChartType(chartType: ChartTypeBindingModel) {
    return this.http.post<ChartTypeViewModel>(`${this.apiUrl}/charttypes`, chartType);
  }

  updateChartType(id: number, chartType: ChartTypeBindingModel) {
    return this.http.put<ChartTypeViewModel>(`${this.apiUrl}/charttypes/${id}`, chartType);
  }

  removeChartType(id: number) {
    return this.http.delete(`${this.apiUrl}/charttypes/${id}`);
  }

  getCharts(applicationCode: string) {
    return this.http.get<ChartViewModel[]>(
      `${this.apiUrl}/charts?applicationCode=${applicationCode}`,
    );
  }

  getChartsByDashboard(dashboardId: number, includeInactive = false) {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<ChartViewModel[]>(`${this.apiUrl}/charts/dashboard/${dashboardId}`, {
      params,
    });
  }

  getChartsBySection(sectionId: number, includeInactive = false) {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<ChartViewModel[]>(`${this.apiUrl}/charts/section/${sectionId}`, {
      params,
    });
  }

  getChartById(id: number, includeInactive = false) {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<ChartViewModel>(`${this.apiUrl}/charts/${id}`, { params });
  }

  addChart(chart: ChartBindingModel) {
    return this.http.post<ChartViewModel>(`${this.apiUrl}/charts`, chart);
  }

  updateChart(id: number, chart: ChartBindingModel) {
    return this.http.put<ChartViewModel>(`${this.apiUrl}/charts/${id}`, chart);
  }

  removeChart(id: number) {
    return this.http.delete(`${this.apiUrl}/charts/${id}`);
  }

  getChartMetrics(chartId: number) {
    return this.http.get<ChartMetricViewModel[]>(`${this.apiUrl}/chartmetrics/chart/${chartId}`);
  }

  addChartMetric(chartMetric: ChartMetricBindingModel) {
    return this.http.post<ChartMetricViewModel>(`${this.apiUrl}/chartmetrics`, chartMetric);
  }

  updateChartMetric(id: number, chartMetric: ChartMetricBindingModel) {
    return this.http.put<ChartMetricViewModel>(`${this.apiUrl}/chartmetrics/${id}`, chartMetric);
  }

  removeChartMetric(id: number) {
    return this.http.delete(`${this.apiUrl}/chartmetrics/${id}`);
  }

  getChartAggregation(chartId: number) {
    return this.http.get<ChartAggregationViewModel>(
      `${this.apiUrl}/chartaggregations/chart/${chartId}`,
    );
  }

  addChartAggregation(chartAggregation: ChartAggregationBindingModel) {
    return this.http.post<ChartAggregationViewModel>(
      `${this.apiUrl}/chartaggregations`,
      chartAggregation,
    );
  }

  updateChartAggregation(id: number, chartAggregation: ChartAggregationBindingModel) {
    return this.http.put<ChartAggregationViewModel>(
      `${this.apiUrl}/chartaggregations/${id}`,
      chartAggregation,
    );
  }

  removeChartAggregation(id: number) {
    return this.http.delete(`${this.apiUrl}/chartaggregations/${id}`);
  }

  getChartDateRangeFilter(chartId: number) {
    return this.http.get<ChartDateRangeFilterViewModel>(
      `${this.apiUrl}/chartdaterangefilters/chart/${chartId}`,
    );
  }

  addChartDateRangeFilter(chartDateRangeFilter: ChartDateRangeFilterBindingModel) {
    return this.http.post<ChartDateRangeFilterViewModel>(
      `${this.apiUrl}/chartdaterangefilters`,
      chartDateRangeFilter,
    );
  }

  updateChartDateRangeFilter(id: number, chartDateRangeFilter: ChartDateRangeFilterBindingModel) {
    return this.http.put<ChartDateRangeFilterViewModel>(
      `${this.apiUrl}/chartdaterangefilters/${id}`,
      chartDateRangeFilter,
    );
  }

  removeChartDateRangeFilter(id: number) {
    return this.http.delete(`${this.apiUrl}/chartdaterangefilters/${id}`);
  }

  getCardTypes() {
    return this.http.get<CardTypeViewModel[]>(`${this.apiUrl}/cardtypes`);
  }

  getCardTypeById(id: number) {
    return this.http.get<CardTypeViewModel>(`${this.apiUrl}/cardtypes/${id}`);
  }

  addCardType(cardType: CardTypeBindingModel) {
    return this.http.post<CardTypeViewModel>(`${this.apiUrl}/cardtypes`, cardType);
  }

  updateCardType(id: number, cardType: CardTypeBindingModel) {
    return this.http.put<CardTypeViewModel>(`${this.apiUrl}/cardtypes/${id}`, cardType);
  }

  removeCardType(id: number) {
    return this.http.delete(`${this.apiUrl}/cardtypes/${id}`);
  }

  getCardsByDashboard(dashboardId: number, includeInactive = false) {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<CardViewModel[]>(`${this.apiUrl}/cards/dashboard/${dashboardId}`, {
      params,
    });
  }

  getCardsBySection(sectionId: number, includeInactive = false) {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<CardViewModel[]>(`${this.apiUrl}/cards/section/${sectionId}`, {
      params,
    });
  }

  getCardById(id: number, includeInactive = false) {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<CardViewModel>(`${this.apiUrl}/cards/${id}`, { params });
  }

  createCard(card: CardBindingModel) {
    return this.http.post<CardViewModel>(`${this.apiUrl}/cards`, card);
  }

  updateCard(id: number, card: CardBindingModel) {
    return this.http.put<CardViewModel>(`${this.apiUrl}/cards/${id}`, card);
  }

  removeCard(id: number) {
    return this.http.delete(`${this.apiUrl}/cards/${id}`);
  }

  duplicateCard(id: number) {
    return this.http.post<CardViewModel>(`${this.apiUrl}/cards/${id}/duplicate`, {});
  }

  getCardAggregation(cardId: number) {
    return this.http.get<CardAggregationViewModel>(
      `${this.apiUrl}/cardaggregations/card/${cardId}`,
    );
  }

  addCardAggregation(cardAggregation: CardAggregationBindingModel) {
    return this.http.post<CardAggregationViewModel>(
      `${this.apiUrl}/cardaggregations`,
      cardAggregation,
    );
  }

  updateCardAggregation(id: number, cardAggregation: CardAggregationBindingModel) {
    return this.http.put<CardAggregationViewModel>(
      `${this.apiUrl}/cardaggregations/${id}`,
      cardAggregation,
    );
  }

  removeCardAggregation(id: number) {
    return this.http.delete(`${this.apiUrl}/cardaggregations/${id}`);
  }

  getCardDateRangeFilter(cardId: number) {
    return this.http.get<CardDateRangeFilterViewModel>(
      `${this.apiUrl}/carddaterangefilters/card/${cardId}`,
    );
  }

  addCardDateRangeFilter(cardDateRangeFilter: CardDateRangeFilterBindingModel) {
    return this.http.post<CardDateRangeFilterViewModel>(
      `${this.apiUrl}/carddaterangefilters`,
      cardDateRangeFilter,
    );
  }

  updateCardDateRangeFilter(id: number, cardDateRangeFilter: CardDateRangeFilterBindingModel) {
    return this.http.put<CardDateRangeFilterViewModel>(
      `${this.apiUrl}/carddaterangefilters/${id}`,
      cardDateRangeFilter,
    );
  }

  removeCardDateRangeFilter(id: number) {
    return this.http.delete(`${this.apiUrl}/carddaterangefilters/${id}`);
  }

  getTablesByDashboard(dashboardId: number, includeInactive = false) {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<TableViewModel[]>(`${this.apiUrl}/tables/dashboard/${dashboardId}`, {
      params,
    });
  }

  getTablesBySection(sectionId: number, includeInactive = false) {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<TableViewModel[]>(`${this.apiUrl}/tables/section/${sectionId}`, {
      params,
    });
  }

  getTableById(id: number, includeInactive = false) {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<TableViewModel>(`${this.apiUrl}/tables/${id}`, { params });
  }

  createTable(table: TableBindingModel) {
    return this.http.post<TableViewModel>(`${this.apiUrl}/tables`, table);
  }

  updateTable(id: number, table: TableBindingModel) {
    return this.http.put<TableViewModel>(`${this.apiUrl}/tables/${id}`, table);
  }

  removeTable(id: number) {
    return this.http.delete(`${this.apiUrl}/tables/${id}`);
  }

  duplicateTable(id: number) {
    return this.http.post<TableViewModel>(`${this.apiUrl}/tables/${id}/duplicate`, {});
  }
}
