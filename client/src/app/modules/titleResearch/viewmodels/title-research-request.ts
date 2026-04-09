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
  reviewStatus: string;
  reviewedUtc?: number | null;
  reviewedBy?: string | null;
  log?: string | null;
  failureCode?: string | null;
  failureSummary?: string | null;
  hasCorrections: boolean;
  canReview: boolean;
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
  completedFileCount?: number;
  failedFileCount?: number;
  reviewStatus: string;
  reviewedFileCount: number;
  reviewableFileCount: number;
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
  completedFileCount?: number;
  failedFileCount?: number;
};

export type TitleResearchRequestViewModel = {
  id: number;
  name: string;
  status: string;
  runbookUrl: string | null;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
  processingStartedUtc?: number;
  processingCompletedUtc?: number;
  completedFileCount?: number;
  failedFileCount?: number;
  requestSets: TitleResearchRequestSetViewModel[];
};

export type TitleResearchBoundingBox = {
  page: number;
  x: number;
  y: number;
  width: number;
  height: number;
  x1?: number | null;
  y1?: number | null;
  x2?: number | null;
  y2?: number | null;
};

export type TitleResearchFieldBoundingBoxes = Partial<
  Record<
    | 'instrument'
    | 'book'
    | 'page'
    | 'reception'
    | 'document_date'
    | 'filing_date'
    | 'grantor'
    | 'grantee'
    | 'legal_description'
    | 'comments',
    TitleResearchBoundingBox | null
  >
>;

export type TitleResearchRecord = {
  instrument?: string | null;
  book?: string | null;
  page?: string | null;
  reception?: string | null;
  document_date?: string | null;
  filing_date?: string | null;
  grantor?: string | null;
  grantee?: string | null;
  legal_description?: string | null;
  comments?: string | null;
  field_bboxes?: TitleResearchFieldBoundingBoxes | null;
};

export type TitleResearchExtractionResponse = {
  schema_version?: string | null;
  parcel_id?: string | null;
  records: TitleResearchRecord[];
};

export type TitleResearchFileReviewViewModel = {
  requestId: number;
  requestSetId: number;
  requestSet: TitleResearchRequestSetViewModel;
  file: TitleResearchRequestFileViewModel;
  originalExtraction: TitleResearchExtractionResponse | null;
  correctedExtraction: TitleResearchExtractionResponse | null;
  effectiveExtraction: TitleResearchExtractionResponse;
};

export type TitleResearchFileReviewUpdateRequest = {
  correctedExtraction: TitleResearchExtractionResponse;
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
