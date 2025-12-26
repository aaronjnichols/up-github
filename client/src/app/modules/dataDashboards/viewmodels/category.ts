export type CategoryViewModel = {
  id: number;
  applicationCode: string;
  name: string;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type CategoryBindingModel = {
  applicationCode: string;
  name: string;
};
