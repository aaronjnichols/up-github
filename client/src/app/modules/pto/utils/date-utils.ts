const isValidUnixMs = (unixMs: number | null | undefined): unixMs is number =>
  typeof unixMs === 'number' && Number.isFinite(unixMs);

export const isUtcMidnight = (unixMs: number): boolean => {
  const date = new Date(unixMs);
  return (
    date.getUTCHours() === 0 &&
    date.getUTCMinutes() === 0 &&
    date.getUTCSeconds() === 0 &&
    date.getUTCMilliseconds() === 0
  );
};

export const normalizeUtcMidnightToLocalDate = (unixMs: number): number => {
  if (!isUtcMidnight(unixMs)) {
    return unixMs;
  }
  return unixMs + new Date(unixMs).getTimezoneOffset() * 60000;
};

export const formatPtoDate = (unixMs: number | null | undefined): string => {
  if (!isValidUnixMs(unixMs)) {
    return '';
  }
  const date = new Date(unixMs);
  if (isUtcMidnight(unixMs)) {
    return date.toLocaleDateString(undefined, { timeZone: 'UTC' });
  }
  return date.toLocaleDateString();
};

export const formatPtoTime = (unixMs: number | null | undefined): string => {
  if (!isValidUnixMs(unixMs)) {
    return '';
  }
  const date = new Date(unixMs);
  if (isUtcMidnight(unixMs)) {
    return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', timeZone: 'UTC' });
  }
  return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
};

export const formatPtoDateTime = (unixMs: number | null | undefined): string => {
  if (!isValidUnixMs(unixMs)) {
    return '';
  }
  if (isUtcMidnight(unixMs)) {
    return formatPtoDate(unixMs);
  }
  const datePart = formatPtoDate(unixMs);
  const timePart = formatPtoTime(unixMs);
  return `${datePart} ${timePart}`;
};
