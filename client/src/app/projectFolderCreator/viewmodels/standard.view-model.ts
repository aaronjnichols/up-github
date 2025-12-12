import { FileViewModel } from './file.view-model';
import { FolderViewModel } from './folder.view-model';
import { ServerViewModel } from './server.view-model';

export type StandardViewModel = {
  id: number;
  name: string;
};

export type StandardDetailViewModel = {
  id: number;
  name: string;
  files: FileViewModel[];
  folders: FolderViewModel[];
  servers: ServerViewModel[];
};

export type CreateStandardRequest = {
  name: string;
};

export type UpdateStandardRequest = {
  name: string;
};
