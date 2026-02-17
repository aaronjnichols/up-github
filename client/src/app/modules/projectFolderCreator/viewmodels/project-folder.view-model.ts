export type ProjectFolderQueueEntryViewModel = {
  id: number;
  standardId: number;
  officeName: string;
  serverName: string;
  baseDirectory: string;
  projectNumber: string;
  projectName?: string;
  parentFolderName?: string;
  isCompleted: boolean;
  isErrored: boolean;
  createdUtc: number;
  createdBy: string;
  modifiedUtc: number;
  modifiedBy: string;
};

export type CreateProjectFolderRequest = {
  serverId: number;
  standardId: number;
  projectNumber: string;
  projectName?: string;
  parentFolderName?: string;
};
