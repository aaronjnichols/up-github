import {
  TitleResearchRequestFileViewModel,
  TitleResearchRequestSetViewModel,
} from '../viewmodels/title-research-request';

export function getTitleResearchStatusBadgeClasses(status: string) {
  switch (status.trim().toUpperCase()) {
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
  const normalizedStatus = status.trim().toUpperCase();
  const normalizedReviewStatus = reviewStatus.trim().toUpperCase();

  if (normalizedReviewStatus.length === 0) {
    return false;
  }

  if (normalizedReviewStatus === normalizedStatus) {
    return false;
  }

  return !['COMPLETED', 'COMPLETE', 'SUCCEEDED', 'SUCCESS'].includes(normalizedStatus);
}

export function shouldShowPendingTitleResearchReviewStatus(reviewStatus: string) {
  return reviewStatus.trim().toUpperCase() === 'PENDING';
}

export function shouldShowCompletedTitleResearchReviewStatus(reviewStatus: string) {
  return reviewStatus.trim().toUpperCase() === 'REVIEWED';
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
      requestSet.status.trim().toUpperCase() === 'FAILED' ||
      requestSet.files.some((file) => file.status.trim().toUpperCase() === 'FAILED'),
  );
}

export function isCompletedTitleResearchStatus(status: string) {
  return status.trim().toUpperCase() === 'COMPLETED';
}

export function isFailedTitleResearchStatus(file: TitleResearchRequestFileViewModel) {
  return file.status.trim().toUpperCase() === 'FAILED' && Boolean(file.log);
}
