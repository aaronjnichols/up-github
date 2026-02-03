export type MetricViewModel = {
  id: number;
  categoryId: number;
  name: string;
  dataType: string;
  unitOfMeasureId: number | null;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type MetricBindingModel = {
  categoryId: number;
  name: string;
  dataType: string;
  unitOfMeasureId: number | null;
};
