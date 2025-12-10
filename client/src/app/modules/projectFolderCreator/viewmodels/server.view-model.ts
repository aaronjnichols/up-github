import { OfficeViewModel } from 'app/modules/projectFolderCreator/viewmodels/office.view-model';
import { StandardViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';

export type ServerViewModel = {
  id: number;
  name: string;
  alias?: string | null;
  baseDirectory: string;
  officeId: number;
  office: OfficeViewModel;
};

export type ServerDetailViewModel = {
  id: number;
  name: string;
  alias?: string | null;
  baseDirectory: string;
  officeId: number;
  officeName: string;
  standards: StandardViewModel[];
};

export type CreateServerRequest = {
  name: string;
  alias?: string | null;
  baseDirectory: string;
  officeId: number;
};

export type UpdateServerRequest = {
  name: string;
  alias?: string | null;
  baseDirectory: string;
  officeId: number;
};

export type ServerStandardRequest = {
  standardId: number;
};
