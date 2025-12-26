export type DataPointViewModel = {
  id: number;
  metricId: number;
  valueTypeId: number;
  numericValue: number;
  entryDateUtc: number;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type DataPointBindingModel = {
  metricId: number;
  valueTypeId: number;
  numericValue: number;
  entryDateUtc: number;
};
