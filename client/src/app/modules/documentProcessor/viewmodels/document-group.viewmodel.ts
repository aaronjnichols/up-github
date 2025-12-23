export type CreateDocumentGroupRequest = {
  name: string;
  description: string;
  searchHint?: string | null;
};

export type UpdateDocumentGroupRequest = {
  name: string;
  description: string;
  searchHint?: string | null;
  isActive: boolean;
};

export type DocumentGroupResponse = {
  id: number;
  code: string;
  name: string;
  description: string;
  searchHint?: string | null;
  isActive: boolean;
  createdUtc: number;
};

export type DocumentResponse = {
  id: number;
  fileName: string;
  fileUrl: string;
  fileType: string;
  fileSize: number;
  chunkingStartUtc: number | null;
  chunkingEndUtc: number | null;
  embedStartUtc: number | null;
  embedEndUtc: number | null;
  createdUtc: number;
};
