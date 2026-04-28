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
  promptProfileId: number | null;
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
  promptProfileId: number | null;
  promptProfileCode: string | null;
  promptProfileName: string | null;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  processingStartedUtc?: number;
  processingCompletedUtc?: number;
  status: string;
};
