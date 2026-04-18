import { DateOptionViewModel, RelativeCode } from '../../dataDashboards/viewmodels';

export type ResolvedDateRange = {
  startDate: Date;
  endDate: Date;
};

export function parseDateOnly(value: string): Date {
  const [year, month, day] = value.split('-').map((part) => Number(part));
  if (
    !Number.isInteger(year) ||
    !Number.isInteger(month) ||
    !Number.isInteger(day) ||
    month < 1 ||
    month > 12 ||
    day < 1 ||
    day > 31
  ) {
    return new Date(value);
  }

  return new Date(year, month - 1, day);
}

export function isDateRangeWithinRange(
  range: ResolvedDateRange,
  parentRange: ResolvedDateRange,
): boolean {
  return (
    range.startDate.getTime() >= parentRange.startDate.getTime() &&
    range.endDate.getTime() <= parentRange.endDate.getTime()
  );
}

export function resolveDateOption(option: DateOptionViewModel): ResolvedDateRange {
  switch (option.dateRangeType) {
    case 'Relative':
      return resolveRelative(option.relativeCode!);
    case 'Quarterly':
      return resolveQuarterly(option.year!, option.quarter!);
    case 'Monthly':
      return resolveMonthly(option.year!, option.month!);
    case 'Annual':
      return resolveAnnual(option.year!);
    case 'Custom':
      return resolveCustom(option.customStartDate!, option.customEndDate!);
    default:
      return resolveRelative('LAST_12_MONTHS');
  }
}

function resolveRelative(code: RelativeCode): ResolvedDateRange {
  const now = new Date();
  const year = now.getFullYear();
  const month = now.getMonth();

  switch (code) {
    case 'YTD':
      return { startDate: new Date(year, 0, 1), endDate: now };
    case 'QTD': {
      const quarterStart = Math.floor(month / 3) * 3;
      return { startDate: new Date(year, quarterStart, 1), endDate: now };
    }
    case 'MTD':
      return { startDate: new Date(year, month, 1), endDate: now };
    case 'LAST_12_MONTHS':
      return {
        startDate: new Date(year, month - 12, 1),
        endDate: new Date(year, month + 1, 0),
      };
    case 'LAST_6_MONTHS':
      return {
        startDate: new Date(year, month - 6, 1),
        endDate: new Date(year, month + 1, 0),
      };
    case 'LAST_3_MONTHS':
      return {
        startDate: new Date(year, month - 3, 1),
        endDate: new Date(year, month + 1, 0),
      };
    case 'LAST_MONTH':
      return {
        startDate: new Date(year, month - 1, 1),
        endDate: new Date(year, month, 0),
      };
    case 'LAST_YEAR':
      return {
        startDate: new Date(year - 1, 0, 1),
        endDate: new Date(year - 1, 11, 31),
      };
    default:
      return {
        startDate: new Date(year, month - 12, 1),
        endDate: new Date(year, month + 1, 0),
      };
  }
}

function resolveQuarterly(year: number, quarter: number): ResolvedDateRange {
  const startMonth = (quarter - 1) * 3;
  return {
    startDate: new Date(year, startMonth, 1),
    endDate: new Date(year, startMonth + 3, 0),
  };
}

function resolveMonthly(year: number, month: number): ResolvedDateRange {
  return {
    startDate: new Date(year, month - 1, 1),
    endDate: new Date(year, month, 0),
  };
}

function resolveAnnual(year: number): ResolvedDateRange {
  return {
    startDate: new Date(year, 0, 1),
    endDate: new Date(year, 11, 31),
  };
}

function resolveCustom(startDate: string, endDate: string): ResolvedDateRange {
  return {
    startDate: parseDateOnly(startDate),
    endDate: parseDateOnly(endDate),
  };
}
