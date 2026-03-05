export type ErrorCodeMappingDto = {
  id: number;
  errorCode: string;
  articleId: number;
  articleTitle: string;
  articleSlug: string | null;
  description: string;
  isActive: boolean;
};

export type ErrorCodeMappingCreateRequest = {
  errorCode: string;
  articleId: number;
  description: string;
};

export type ErrorCodeMappingUpdateRequest = {
  errorCode: string;
  articleId: number;
  description: string;
};
