export type DocumentSearchRequest = {
  query: string;
  vector?: number[];
  topK?: number;
  documentGroupCode?: string;
};

export type DocumentSearchResponse = {
  id: number;
  documentId: number;
  chunkId: number;
  fileName: string;
  fileUrl: string;
  content: string;
  headings: string;
  pageNumber?: number;
};

export type DocumentSearchResult = {
  answer: string;
  chunks: DocumentSearchResponse[];
};
