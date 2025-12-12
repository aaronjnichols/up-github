export type FolderViewModel = {
  id: number;
  standardId: number;
  parentFolderId?: number | null;
  name: string;
};

export type CreateFolderRequest = {
  standardId: number;
  parentFolderId?: number | null;
  name: string;
};

export type UpdateFolderRequest = {
  parentFolderId?: number | null;
  name: string;
};
