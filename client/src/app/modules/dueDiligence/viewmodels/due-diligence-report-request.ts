export type ReportRequestOutputSubmission = {
  code: string;
  options: Record<string, unknown> | null;
};

export type ReportRequestServiceSubmission = {
  serviceId: number;
  options: Record<string, unknown> | null;
  selectedOutputs: ReportRequestOutputSubmission[] | null;
};

export type DueDiligenceReportRequestFileSubmission = {
  fileName: string;
  fileType: string;
  fileSize: number;
  fileUrl: string;
};

export type DueDiligenceReportRequestSubmission = {
  files: DueDiligenceReportRequestFileSubmission[];
  projectName: string;
  projectNumber: string;
  companyName: string;
  drawnBy: string;
  logoUrl: string;
  mapScale: number;
  includeReport: boolean;
  services: ReportRequestServiceSubmission[];
};

export type DueDiligenceReportRequestFileViewModel = {
  id: number;
  fileName: string;
  fileType: string;
  fileSize: number;
  fileUrl: string;
};

export type DueDiligenceReportRequestViewModel = {
  id: number;
  files: DueDiligenceReportRequestFileViewModel[];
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
  processingStartedUtc?: number;
  processingCompletedUtc?: number;
  status: string;
  outputs: DueDiligenceReportRequestOutputViewModel[];
};

export type DueDiligenceReportRequestOutputViewModel = {
  id: number;
  reportRequestId: number;
  fileName: string;
  fileType: string;
  fileSize: number;
  fileUrl: string;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};
