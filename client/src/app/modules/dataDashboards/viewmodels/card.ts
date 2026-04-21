export type CardViewModel = {
  id: number;
  dashboardId: number;
  cardTypeId: number;
  metricId: number | null;
  sectionId: number | null;
  title: string | null;
  description: string | null;
  displayOrder: number;
  isActive: boolean;
  backgroundColor?: string;
  borderStyle?: string;
  borderColor?: string;
  showBorder?: boolean;
  showAggregationStrategy?: boolean;
  prefix: string | null;
  suffix: string | null;
  columnSpan: number;
  columnOffset: number;
  content?: string;
  metricTextSize?: string;
  metricTextColor?: string;
  metricContentJustify?: string;
  contentVerticalAlign?: string;
  roundEnabled?: boolean;
  roundMode?: string | null;
  roundDecimalPlaces?: number | null;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type CardBindingModel = {
  dashboardId: number;
  cardTypeId: number;
  metricId: number | null;
  sectionId: number | null;
  title: string | null;
  description: string | null;
  displayOrder: number;
  isActive: boolean;
  backgroundColor?: string;
  borderStyle?: string;
  borderColor?: string;
  showBorder?: boolean;
  showAggregationStrategy?: boolean;
  prefix: string | null;
  suffix: string | null;
  columnSpan: number;
  columnOffset: number;
  content?: string;
  metricTextSize?: string;
  metricTextColor?: string;
  metricContentJustify?: string;
  contentVerticalAlign?: string;
  roundEnabled?: boolean;
  roundMode?: string | null;
  roundDecimalPlaces?: number | null;
};

export type CardTypeViewModel = {
  id: number;
  code: string;
  name: string;
  description: string | null;
  isMetric: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type CardTypeBindingModel = {
  code: string;
  name: string;
  description: string | null;
};

export type CardAggregationViewModel = {
  id: number;
  cardId: number;
  aggregationType: string;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type CardAggregationBindingModel = {
  cardId: number;
  aggregationType: string;
};

export type CardDateRangeFilterViewModel = {
  id: number;
  cardId: number;
  startDateUtc: number;
  endDateUtc: number;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type CardDateRangeFilterBindingModel = {
  cardId: number;
  startDateUtc: number;
  endDateUtc: number;
};
