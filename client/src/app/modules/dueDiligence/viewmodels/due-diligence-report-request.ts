export type DueDiligenceReportRequestSubmission = {
  fileName: string;
  fileType: string;
  fileSize: number;
  fileUrl: string;
  projectName: string;
  projectNumber: string;
  companyName: string;
  drawnBy: string;
  logoUrl: string;
  mapScale: number;
  includeReport: boolean;
};

export type DueDiligenceReportRequestViewModel = {
  id: number;
  fileName: string;
  fileType: string;
  fileSize: number;
  fileUrl: string;
  projectName: string;
  projectNumber: string;
  companyName: string;
  drawnBy: string;
  logoUrl: string;
  mapScale: number;
  includeReport: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};
