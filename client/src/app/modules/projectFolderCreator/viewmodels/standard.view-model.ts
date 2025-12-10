import { FileViewModel } from 'app/modules/projectFolderCreator/viewmodels/file.view-model';
import { FolderViewModel } from 'app/modules/projectFolderCreator/viewmodels/folder.view-model';
import { ServerViewModel } from 'app/modules/projectFolderCreator/viewmodels/server.view-model';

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
