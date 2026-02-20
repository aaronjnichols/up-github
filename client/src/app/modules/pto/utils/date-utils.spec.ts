import {
  formatPtoDate,
  formatPtoDateTime,
  formatPtoTime,
  isUtcMidnight,
  normalizeUtcMidnightToLocalDate,
} from 'app/modules/pto/utils/date-utils';

describe('date-utils', () => {
  it('should detect UTC-midnight timestamps', () => {
    const utcMidnight = Date.UTC(2025, 0, 1, 0, 0, 0);
    const utcNonMidnight = Date.UTC(2025, 0, 1, 12, 0, 0);

    expect(isUtcMidnight(utcMidnight)).toBe(true);
    expect(isUtcMidnight(utcNonMidnight)).toBe(false);
  });

  it('should format UTC-midnight as a UTC date', () => {
    const utcMidnight = Date.UTC(2025, 0, 1, 0, 0, 0);
    const expectedDate = new Date(utcMidnight).toLocaleDateString(undefined, { timeZone: 'UTC' });
    const expectedTime = new Date(utcMidnight).toLocaleTimeString([], {
      hour: '2-digit',
      minute: '2-digit',
      timeZone: 'UTC',
    });

    expect(formatPtoDate(utcMidnight)).toBe(expectedDate);
    expect(formatPtoTime(utcMidnight)).toBe(expectedTime);
    expect(formatPtoDateTime(utcMidnight)).toBe(expectedDate);
  });

  it('should format non-UTC-midnight values in local time', () => {
    const timestamp = Date.UTC(2025, 0, 1, 15, 30, 0);
    const expectedDate = new Date(timestamp).toLocaleDateString();
    const expectedTime = new Date(timestamp).toLocaleTimeString([], {
      hour: '2-digit',
      minute: '2-digit',
    });

    expect(formatPtoDate(timestamp)).toBe(expectedDate);
    expect(formatPtoTime(timestamp)).toBe(expectedTime);
    expect(formatPtoDateTime(timestamp)).toBe(`${expectedDate} ${expectedTime}`);
  });

  it('should normalize UTC-midnight values using the timestamp date offset', () => {
    const utcMidnight = Date.UTC(2025, 0, 1, 0, 0, 0);
    const expected = utcMidnight + new Date(utcMidnight).getTimezoneOffset() * 60000;
    const nonMidnight = Date.UTC(2025, 0, 1, 10, 0, 0);

    expect(normalizeUtcMidnightToLocalDate(utcMidnight)).toBe(expected);
    expect(normalizeUtcMidnightToLocalDate(nonMidnight)).toBe(nonMidnight);
  });
});
