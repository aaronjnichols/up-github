export type FileViewModel = {
  id: number;
  name: string;
  standardId: number;
  folderId: number;
};

export type CreateFileRequest = {
  name: string;
  standardId: number;
  folderId: number;
  fileData: ArrayBuffer;
};

export type UpdateFileRequest = {
  name: string;
  standardId: number;
  folderId: number;
};
