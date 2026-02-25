export type DateRangeType = 'Relative' | 'Quarterly' | 'Monthly' | 'Annual' | 'Custom';

export type RelativeCode =
  | 'YTD'
  | 'QTD'
  | 'MTD'
  | 'LAST_12_MONTHS'
  | 'LAST_6_MONTHS'
  | 'LAST_3_MONTHS'
  | 'LAST_MONTH'
  | 'LAST_YEAR';

export type DateOptionViewModel = {
  id: number;
  dashboardId: number;
  sectionId: number | null;
  label: string;
  dateRangeType: DateRangeType;
  relativeCode: RelativeCode | null;
  year: number | null;
  month: number | null;
  quarter: number | null;
  customStartDate: string | null;
  customEndDate: string | null;
  displayOrder: number;
  isDefault: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type DateOptionBindingModel = {
  id?: number;
  dashboardId: number;
  sectionId: number | null;
  label: string;
  dateRangeType: DateRangeType;
  relativeCode: RelativeCode | null;
  year: number | null;
  month: number | null;
  quarter: number | null;
  customStartDate: string | null;
  customEndDate: string | null;
  displayOrder: number;
  isDefault: boolean;
};
