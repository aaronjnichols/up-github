import {
  TitleResearchRequestFileViewModel,
  TitleResearchRequestSetViewModel,
} from '../viewmodels/title-research-request';

function normalizeTitleResearchStatus(status: string) {
  return status.trim().toUpperCase();
}

function normalizeTitleResearchCount(value?: number | null) {
  return typeof value === 'number' && Number.isFinite(value) ? value : 0;
}

export function isCompletedWithErrorsTitleResearchStatus(
  status: string,
  completedFileCount?: number | null,
  failedFileCount?: number | null,
) {
  return (
    normalizeTitleResearchStatus(status) === 'FAILED' &&
    normalizeTitleResearchCount(completedFileCount) > 0 &&
    normalizeTitleResearchCount(failedFileCount) > 0
  );
}

export function getTitleResearchDisplayStatus(
  status: string,
  completedFileCount?: number | null,
  failedFileCount?: number | null,
) {
  return isCompletedWithErrorsTitleResearchStatus(status, completedFileCount, failedFileCount)
    ? 'Completed with Errors'
    : status;
}

export function getTitleResearchStatusBadgeClasses(status: string) {
  switch (normalizeTitleResearchStatus(status)) {
    case 'COMPLETED WITH ERRORS':
      return 'badge-warning badge-soft';
    case 'COMPLETED':
    case 'COMPLETE':
    case 'SUCCEEDED':
    case 'SUCCESS':
    case 'REVIEWED':
      return 'badge-success badge-soft';
    case 'PROCESSING':
    case 'IN PROGRESS':
    case 'RUNNING':
    case 'IN_PROGRESS':
      return 'badge-info badge-soft';
    case 'PENDING':
    case 'QUEUED':
    case 'NEW':
      return 'badge-warning badge-soft';
    case 'FAILED':
    case 'ERROR':
    case 'REJECTED':
      return 'badge-error badge-soft';
    default:
      return 'badge-outline';
  }
}

export function shouldShowTitleResearchReviewStatusBadge(status: string, reviewStatus: string) {
  const normalizedStatus = normalizeTitleResearchStatus(status);
  const normalizedReviewStatus = normalizeTitleResearchStatus(reviewStatus);

  if (normalizedReviewStatus.length === 0) {
    return false;
  }

  if (normalizedReviewStatus === normalizedStatus) {
    return false;
  }

  return true;
}

export function shouldShowPendingTitleResearchReviewStatus(reviewStatus: string) {
  return normalizeTitleResearchStatus(reviewStatus) === 'PENDING';
}

export function shouldShowCompletedTitleResearchReviewStatus(reviewStatus: string) {
  return normalizeTitleResearchStatus(reviewStatus) === 'REVIEWED';
}

export function getPrimaryTitleResearchReviewFile(requestSet: TitleResearchRequestSetViewModel) {
  return (
    requestSet.files.find(
      (file) => file.canReview && file.reviewStatus.trim().toUpperCase() !== 'REVIEWED',
    ) ?? requestSet.files.find((file) => file.canReview)
  );
}

export function canRetryTitleResearchRequest(requestSets: TitleResearchRequestSetViewModel[]) {
  return requestSets.some(
    (requestSet) =>
      normalizeTitleResearchStatus(requestSet.status) === 'FAILED' ||
      requestSet.files.some((file) => normalizeTitleResearchStatus(file.status) === 'FAILED'),
  );
}

export function isCompletedTitleResearchStatus(
  status: string,
  completedFileCount?: number | null,
  failedFileCount?: number | null,
) {
  const normalizedStatus = normalizeTitleResearchStatus(status);
  return (
    normalizedStatus === 'COMPLETED' ||
    isCompletedWithErrorsTitleResearchStatus(status, completedFileCount, failedFileCount)
  );
}

export function isFailedTitleResearchStatus(file: TitleResearchRequestFileViewModel) {
  return normalizeTitleResearchStatus(file.status) === 'FAILED' && Boolean(file.log);
}

export function getTitleResearchFileFailureSummary(file: TitleResearchRequestFileViewModel) {
  return file.failureSummary?.trim() || 'This file could not be processed automatically.';
}
