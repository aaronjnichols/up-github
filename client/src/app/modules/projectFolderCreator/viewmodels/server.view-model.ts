import { OfficeViewModel } from 'app/modules/projectFolderCreator/viewmodels/office.view-model';
import { StandardViewModel } from 'app/modules/projectFolderCreator/viewmodels/standard.view-model';

export type ServerViewModel = {
  id: number;
  name: string;
  alias?: string | null;
  baseDirectory: string;
  officeId: number;
  isParentFolderRequired: boolean;
  scriptPath?: string | null;
  office: OfficeViewModel;
};

export type ServerDetailViewModel = {
  id: number;
  name: string;
  alias?: string | null;
  baseDirectory: string;
  officeId: number;
  isParentFolderRequired: boolean;
  scriptPath?: string | null;
  officeName: string;
  standards: StandardViewModel[];
};

export type CreateServerRequest = {
  name: string;
  alias?: string | null;
  baseDirectory: string;
  officeId: number;
  isParentFolderRequired: boolean;
  scriptPath?: string | null;
};

export type UpdateServerRequest = {
  name: string;
  alias?: string | null;
  baseDirectory: string;
  officeId: number;
  isParentFolderRequired: boolean;
  scriptPath?: string | null;
};

export type ServerStandardRequest = {
  standardId: number;
};

export type ValidateScriptRequest = {
  scriptPath: string;
};

export type CreateDirectoryRequest = {
  directoryName: string;
};
