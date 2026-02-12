export type ChartViewModel = {
  id: number;
  dashboardId: number;
  chartTypeId: number;
  sectionId: number | null;
  title: string;
  description: string | null;
  displayOrder: number;
  refreshIntervalSeconds: number;
  isActive: boolean;
  columnSpan: number;
  columnOffset: number;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  configurationJson: string | null;
  content: string | null;
};

export type ChartBindingModel = {
  dashboardId: number;
  chartTypeId: number;
  sectionId: number | null;
  title: string;
  description: string | null;
  displayOrder: number;
  refreshIntervalSeconds: number;
  isActive: boolean;
  columnSpan: number;
  columnOffset: number;
  configurationJson: string | null;
  content: string | null;
};

export type ChartTypeViewModel = {
  id: number;
  code: string;
  name: string;
  description: string | null;
  isActive: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type ChartTypeBindingModel = {
  code: string;
  name: string;
  description: string | null;
  isActive: boolean;
};

export type ChartMetricViewModel = {
  id: number;
  chartId: number;
  metricId: number;
  displayOrder: number;
  isVisibleByDefault: boolean;
  color: string | null;
  chartType?: string | null;
  yAxisId?: string | null;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type ChartMetricBindingModel = {
  chartId: number;
  metricId: number;
  displayOrder: number;
  isVisibleByDefault: boolean;
  color: string | null;
  chartType?: string | null;
  yAxisId?: string | null;
};

export type ChartAggregationViewModel = {
  id: number;
  chartId: number;
  aggregationType: string;
  groupByInterval: string | null;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type ChartAggregationBindingModel = {
  chartId: number;
  aggregationType: string;
  groupByInterval: string | null;
};

export type ChartDateRangeFilterViewModel = {
  id: number;
  chartId: number;
  startDateUtc: number | null;
  endDateUtc: number | null;
  useRelativeRange: boolean;
  relativeDays: number | null;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type ChartDateRangeFilterBindingModel = {
  chartId: number;
  startDateUtc: number | null;
  endDateUtc: number | null;
  useRelativeRange: boolean;
  relativeDays: number | null;
};
