import { HttpResponse } from '@angular/common/http';

const isoDatePattern = /^(\d{4})-(\d{2})-(\d{2})$/;
const usDatePattern = /^(\d{1,2})\/(\d{1,2})\/(\d{4})$/;

export function formatTitleResearchTimestamp(timestamp: number) {
  return new Date(timestamp).toLocaleString();
}

export function formatTitleResearchRecordDate(value: string | null | undefined) {
  const trimmed = value?.trim();
  if (!trimmed) {
    return '';
  }
  const parts = parseTitleResearchRecordDate(trimmed);
  return parts ? `${parts.month}/${parts.day}/${parts.year}` : trimmed;
}

export function normalizeTitleResearchRecordDate(value: string) {
  const trimmed = value.trim();
  if (!trimmed) {
    return '';
  }
  const parts = parseTitleResearchRecordDate(trimmed);
  return parts ? `${parts.year}-${padDatePart(parts.month)}-${padDatePart(parts.day)}` : trimmed;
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

function parseTitleResearchRecordDate(value: string) {
  const isoMatch = isoDatePattern.exec(value);
  if (isoMatch) {
    return createDateParts(Number(isoMatch[1]), Number(isoMatch[2]), Number(isoMatch[3]));
  }
  const usMatch = usDatePattern.exec(value);
  if (usMatch) {
    return createDateParts(Number(usMatch[3]), Number(usMatch[1]), Number(usMatch[2]));
  }
  return null;
}

function createDateParts(year: number, month: number, day: number) {
  if (month < 1 || month > 12 || day < 1) {
    return null;
  }
  const date = new Date(Date.UTC(year, month - 1, day));
  return date.getUTCFullYear() === year &&
    date.getUTCMonth() === month - 1 &&
    date.getUTCDate() === day
    ? { year, month, day }
    : null;
}

function padDatePart(value: number) {
  return value.toString().padStart(2, '0');
}
