export type TitleResearchRequestFileSubmission = {
  fileName: string;
  fileKey: string;
};

export type TitleResearchRequestSetSubmission = {
  correlationKey: string;
  files: TitleResearchRequestFileSubmission[];
};

export type TitleResearchRequestSubmission = {
  requestSets: TitleResearchRequestSetSubmission[];
};

export type TitleResearchRequestFileViewModel = {
  id: number;
  requestSetId: number;
  fileName: string;
  fileType: string;
  fileSize: number;
  status: string;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  processingStartedUtc?: number;
  processingCompletedUtc?: number;
  downloadUrl: string;
};

export type TitleResearchRequestSetViewModel = {
  id: number;
  name: string;
  status: string;
  outputUrl: string | null;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  processingStartedUtc?: number;
  processingCompletedUtc?: number;
  files: TitleResearchRequestFileViewModel[];
};

export type TitleResearchRequestSummaryViewModel = {
  id: number;
  name: string;
  status: string;
  requestSetCount: number;
  fileCount: number;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  processingStartedUtc?: number;
  processingCompletedUtc?: number;
};

export type TitleResearchRequestViewModel = {
  id: number;
  name: string;
  status: string;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  processingStartedUtc?: number;
  processingCompletedUtc?: number;
  requestSets: TitleResearchRequestSetViewModel[];
};

export type TitleResearchDraftFile = {
  key: string;
  file: File;
};

export type TitleResearchRequestSetDraft = {
  localId: string;
  correlationKey: string;
  files: TitleResearchDraftFile[];
};
