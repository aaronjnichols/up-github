export type CardMetricRoundMode = 'up' | 'down' | 'awayFromZero';

export type CardMetricRoundConfig = {
  roundEnabled?: boolean | null;
  roundMode?: string | null;
  roundDecimalPlaces?: number | null;
};

export const MAX_ROUND_DECIMAL_PLACES = 100;

export function normalizeRoundMode(roundMode: string | null | undefined): CardMetricRoundMode {
  const normalized = roundMode?.trim().toLowerCase();
  if (normalized === 'up') {
    return 'up';
  }

  if (normalized === 'down') {
    return 'down';
  }

  return 'awayFromZero';
}

export function normalizeRoundDecimalPlaces(roundDecimalPlaces: number | null | undefined): number {
  if (!Number.isFinite(roundDecimalPlaces)) {
    return 0;
  }

  return Math.min(MAX_ROUND_DECIMAL_PLACES, Math.max(0, Math.trunc(roundDecimalPlaces ?? 0)));
}

export function roundMetricValue(
  value: number,
  config: CardMetricRoundConfig | null | undefined,
): number {
  if (!config?.roundEnabled) {
    return value;
  }

  const decimalPlaces = normalizeRoundDecimalPlaces(config.roundDecimalPlaces);
  const shiftDecimal = (source: number, places: number): number => {
    const [coefficient, exponent = '0'] = source.toString().split('e');
    return Number(`${coefficient}e${Number(exponent) + places}`);
  };
  const scaledValue = shiftDecimal(value, decimalPlaces);
  const roundMode = normalizeRoundMode(config.roundMode);
  const roundedValue =
    roundMode === 'up'
      ? Math.ceil(scaledValue)
      : roundMode === 'down'
        ? Math.floor(scaledValue)
        : scaledValue >= 0
          ? Math.round(scaledValue)
          : -Math.round(Math.abs(scaledValue));

  return shiftDecimal(roundedValue, -decimalPlaces);
}

export function formatMetricValue(
  value: number | null | undefined,
  config: CardMetricRoundConfig | null | undefined,
  locale = 'en-US',
): string {
  if (value === null || value === undefined) {
    return '—';
  }

  const roundedValue = roundMetricValue(value, config);

  if (!config?.roundEnabled) {
    return new Intl.NumberFormat(locale, { maximumFractionDigits: 2 }).format(roundedValue);
  }

  const decimalPlaces = normalizeRoundDecimalPlaces(config.roundDecimalPlaces);
  return new Intl.NumberFormat(locale, {
    minimumFractionDigits: decimalPlaces,
    maximumFractionDigits: decimalPlaces,
  }).format(roundedValue);
}

export function formatMetricDisplayValue(
  value: number | null | undefined,
  config: CardMetricRoundConfig | null | undefined,
  prefix: string | null | undefined,
  suffix: string | null | undefined,
  locale = 'en-US',
): string {
  const formattedValue = formatMetricValue(value, config, locale);
  if (formattedValue === '—') {
    return formattedValue;
  }

  return `${prefix ?? ''}${formattedValue}${suffix ?? ''}`;
}
