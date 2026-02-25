export type TableViewModel = {
  id: number;
  dashboardId: number;
  sectionId: number | null;
  metricId: number | null;
  title: string | null;
  description: string | null;
  displayOrder: number;
  isActive: boolean;
  columnSpan: number;
  columnOffset: number;
  backgroundColor: string | null;
  borderStyle: string | null;
  borderColor: string | null;
  showBorder: boolean;
  content: string | null;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  columns?: TableColumnViewModel[];
};

export type TableColumnViewModel = {
  id: number;
  tableId: number;
  propertyName: string;
  headerName: string;
  valueFormatter: string | null;
  displayOrder: number;
  width: number | null;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type TableBindingModel = {
  id?: number;
  dashboardId: number;
  sectionId?: number;
  metricId?: number;
  title?: string;
  description?: string;
  displayOrder: number;
  isActive: boolean;
  columnSpan: number;
  columnOffset: number;
  backgroundColor?: string;
  borderStyle?: string;
  borderColor?: string;
  showBorder: boolean;
  content?: string;
  columns?: TableColumnBindingModel[];
};

export type TableColumnBindingModel = {
  id?: number;
  tableId?: number;
  propertyName: string;
  headerName: string;
  valueFormatter?: string;
  displayOrder: number;
  width?: number;
};
