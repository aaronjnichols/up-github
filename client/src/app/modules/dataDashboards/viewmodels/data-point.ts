export type DataPointViewModel = {
  id: number;
  metricId: number;
  valueTypeId: number;
  numericValue: number | null;
  textValue: string | null;
  entryDateUtc: number;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type DataPointBindingModel = {
  metricId: number;
  valueTypeId: number;
  numericValue: number | null;
  textValue: string | null;
  entryDateUtc: number;
};
