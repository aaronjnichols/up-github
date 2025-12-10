import { ServerViewModel } from 'app/modules/projectFolderCreator/viewmodels/server.view-model';

export type OfficeViewModel = {
  id: number;
  name: string;
};

export type OfficeDetailViewModel = {
  id: number;
  name: string;
  servers: ServerViewModel[];
};

export type CreateOfficeRequest = {
  name: string;
};

export type UpdateOfficeRequest = {
  name: string;
};
