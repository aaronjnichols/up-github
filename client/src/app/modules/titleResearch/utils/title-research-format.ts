import { HttpResponse } from '@angular/common/http';

export function formatTitleResearchTimestamp(timestamp: number) {
  return new Date(timestamp).toLocaleString();
}

export function formatTitleResearchFileSize(bytes: number) {
  if (!Number.isFinite(bytes) || bytes <= 0) {
    return '0 B';
  }
  if (bytes < 1024) {
    return `${bytes} B`;
  }
  if (bytes < 1024 * 1024) {
    return `${(bytes / 1024).toFixed(1)} KB`;
  }
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

export function resolveTitleResearchFileName(response: HttpResponse<Blob>, fallback: string) {
  const disposition = response.headers.get('content-disposition');
  if (!disposition) {
    return fallback;
  }
  const utf8Match = disposition.match(/filename\*=UTF-8''([^;]+)/i);
  if (utf8Match && utf8Match[1]) {
    return decodeURIComponent(utf8Match[1]);
  }
  const standardMatch = disposition.match(/filename="?([^";]+)"?/i);
  if (standardMatch && standardMatch[1]) {
    return standardMatch[1];
  }
  return fallback;
}
