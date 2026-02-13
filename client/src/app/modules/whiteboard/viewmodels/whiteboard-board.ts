import { UserInfo } from 'app/models/user';

export type WhiteboardBoard = {
  id: number;
  name: string;
  elementsJson: string;
  viewportJson: string;
  createdBy: string;
  createdUtc: number;
  modifiedBy: string;
  modifiedUtc: number;
  isDeleted: boolean;
  rowVersion?: string;
  isOwner?: boolean;
  currentUserRole?: string;
  owner?: UserInfo;
  members?: WhiteboardMember[];
};

export type WhiteboardMember = {
  id: number;
  role: string;
  user: UserInfo;
};

export type Viewport = {
  x: number;
  y: number;
  zoom: number;
};
