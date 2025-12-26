export type ValueTypeViewModel = {
  id: number;
  typeCode: string;
  typeName: string;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type ValueTypeBindingModel = {
  typeCode: string;
  typeName: string;
};
