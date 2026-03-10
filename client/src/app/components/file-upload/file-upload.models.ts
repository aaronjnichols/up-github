export type UploadStartMode = 'manual' | 'auto';
export type UploadBatchMode = 'per-file' | 'all-files';
export type QueuedUploadFileStatus = 'queued' | 'uploading' | 'success' | 'error' | 'rejected';

export type FileUploadEndpointConfig = {
  url: string;
  method?: 'POST' | 'PUT';
  batchMode?: UploadBatchMode;
  fileFieldName?: string;
  additionalFields?:
    | Record<string, string>
    | ((file: QueuedUploadFile, index: number) => Record<string, string>);
};

export type QueuedUploadFile = {
  id: string;
  file: File;
  name: string;
  size: number;
  type: string;
  relativePath: string | null;
  progress: number;
  status: QueuedUploadFileStatus;
  errorMessage: string | null;
  response: unknown;
};

export type FileUploadCompletedEvent = {
  files: QueuedUploadFile[];
};

export type FileUploadFailedEvent = {
  files: QueuedUploadFile[];
};

export type ResolvedUploadFile = {
  file: File;
  relativePath: string | null;
};

export type FileValidationOptions = {
  accept: string | null;
  maxFileSizeBytes: number | null;
  remainingSlots: number | null;
};
