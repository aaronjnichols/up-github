export type DashboardViewModel = {
  id: number;
  applicationCode: string;
  name: string;
  description: string | null;
  isPublic: boolean;
  displayOrder: number;
  columnCount: number;
  showDateRangePicker: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type DashboardBindingModel = {
  applicationCode: string;
  name: string;
  description: string | null;
  isPublic: boolean;
  displayOrder: number;
  columnCount: number;
  showDateRangePicker: boolean;
};
