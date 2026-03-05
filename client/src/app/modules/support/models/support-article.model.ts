export type SupportArticleListDto = {
  id: number;
  title: string;
  slug: string;
  summary: string;
  status: SupportArticleStatus;
  createdAt: number;
  modifiedAt: number | null;
};

export type SupportArticleDetailDto = {
  id: number;
  title: string;
  slug: string;
  summary: string;
  contentJson: string;
  status: SupportArticleStatus;
  createdAt: number;
  modifiedAt: number | null;
  createdBy: string;
  modifiedBy: string | null;
};

export type SupportArticleCreateRequest = {
  title: string;
  summary: string;
  contentJson: string;
};

export type SupportArticleUpdateRequest = {
  title: string;
  summary: string;
  contentJson: string;
  status: SupportArticleStatus;
};

export enum SupportArticleStatus {
  Published = 0,
  Archived = 1,
}
