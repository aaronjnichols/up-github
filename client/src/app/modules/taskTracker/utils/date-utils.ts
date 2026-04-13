/**
 * Normalizes a date value (Date object or string) to a 'YYYY-MM-DD' string.
 * This ensures consistency for date-only representation and avoids timezone shifts.
 */
export function normalizeDateOnlyString(value: unknown): string {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) {
      return '';
    }
    const year = value.getFullYear();
    const month = String(value.getMonth() + 1).padStart(2, '0');
    const day = String(value.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }
  if (typeof value === 'string') {
    const trimmed = value.trim();
    if (!trimmed) {
      return '';
    }
    const dateOnlyMatch = /^(\d{4})-(\d{2})-(\d{2})/.exec(trimmed);
    if (dateOnlyMatch) {
      return `${dateOnlyMatch[1]}-${dateOnlyMatch[2]}-${dateOnlyMatch[3]}`;
    }
    const parsed = new Date(trimmed);
    if (Number.isNaN(parsed.getTime())) {
      return '';
    }
    const year = parsed.getFullYear();
    const month = String(parsed.getMonth() + 1).padStart(2, '0');
    const day = String(parsed.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }
  return '';
}

/**
 * Converts a date value to an ISO-8601 string at Noon UTC.
 * This is used to avoid timezone shifts when displaying date-only values.
 */
export function toNoonIsoDateString(value: unknown): string | null {
  const dateOnly = normalizeDateOnlyString(value);
  if (!dateOnly) {
    return null;
  }
  return new Date(`${dateOnly}T12:00:00Z`).toISOString();
}

export function isTaskDueDateOverdue(
  dueDate: string | null | undefined,
  status?: string | null,
): boolean {
  if (!dueDate || status === 'Completed') {
    return false;
  }
  const normalizedDueDate = normalizeDateOnlyString(dueDate);
  if (!normalizedDueDate) {
    return false;
  }
  return normalizedDueDate < normalizeDateOnlyString(new Date());
}
