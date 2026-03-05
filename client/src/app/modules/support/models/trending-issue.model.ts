export type TrendingIssueRecentErrorDto = {
  timestamp: string;
  operationName: string | null;
  exceptionType: string | null;
  message: string | null;
};

export type TrendingIssueLinkedArticleDto = {
  id: number;
  title: string;
  slug: string;
};

export type TrendingIssueDto = {
  errorCode: string;
  description: string;
  title: string;
  summary: string | null;
  count: number;
  affectedUsers: number | null;
  firstSeen: number | null;
  lastSeen: number | null;
  topOperationName: string | null;
  topExceptionType: string | null;
  deltaCount: number | null;
  percentChange: number | null;
  recentErrors: TrendingIssueRecentErrorDto[];
  hasArticle: boolean;
  articleId: number | null;
  articleTitle: string | null;
  articleSlug: string | null;
  linkedArticles: TrendingIssueLinkedArticleDto[];
};
