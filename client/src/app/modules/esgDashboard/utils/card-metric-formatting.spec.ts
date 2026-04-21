import {
  MAX_ROUND_DECIMAL_PLACES,
  formatMetricDisplayValue,
  formatMetricValue,
  normalizeRoundDecimalPlaces,
  roundMetricValue,
} from './card-metric-formatting';

describe('card-metric-formatting', () => {
  it('should round up to whole numbers', () => {
    expect(
      roundMetricValue(12.01, { roundEnabled: true, roundMode: 'up', roundDecimalPlaces: 0 }),
    ).toBe(13);
  });

  it('should round down to whole numbers', () => {
    expect(
      roundMetricValue(12.99, { roundEnabled: true, roundMode: 'down', roundDecimalPlaces: 0 }),
    ).toBe(12);
  });

  it('should round up to decimal places', () => {
    expect(
      roundMetricValue(12.341, { roundEnabled: true, roundMode: 'up', roundDecimalPlaces: 2 }),
    ).toBe(12.35);
  });

  it('should not over-round when using round up with decimal-safe values', () => {
    expect(
      roundMetricValue(0.07, { roundEnabled: true, roundMode: 'up', roundDecimalPlaces: 2 }),
    ).toBe(0.07);
  });

  it('should round down to decimal places', () => {
    expect(
      roundMetricValue(12.349, { roundEnabled: true, roundMode: 'down', roundDecimalPlaces: 2 }),
    ).toBe(12.34);
  });

  it('should not under-round when using round down with decimal-safe values', () => {
    expect(
      roundMetricValue(0.29, { roundEnabled: true, roundMode: 'down', roundDecimalPlaces: 2 }),
    ).toBe(0.29);
  });

  it('should round midpoint values away from zero for positives', () => {
    expect(
      roundMetricValue(12.345, {
        roundEnabled: true,
        roundMode: 'awayFromZero',
        roundDecimalPlaces: 2,
      }),
    ).toBe(12.35);
  });

  it('should round floating midpoint values away from zero for positives', () => {
    expect(
      roundMetricValue(1.005, {
        roundEnabled: true,
        roundMode: 'awayFromZero',
        roundDecimalPlaces: 2,
      }),
    ).toBe(1.01);
  });

  it('should round midpoint values away from zero for negatives', () => {
    expect(
      roundMetricValue(-12.345, {
        roundEnabled: true,
        roundMode: 'awayFromZero',
        roundDecimalPlaces: 2,
      }),
    ).toBe(-12.35);
  });

  it('should round floating midpoint values away from zero for negatives', () => {
    expect(
      roundMetricValue(-1.005, {
        roundEnabled: true,
        roundMode: 'awayFromZero',
        roundDecimalPlaces: 2,
      }),
    ).toBe(-1.01);
  });

  it('should preserve affixes in formatted output', () => {
    expect(
      formatMetricDisplayValue(
        12.341,
        { roundEnabled: true, roundMode: 'up', roundDecimalPlaces: 2 },
        '$',
        ' kg',
      ),
    ).toBe('$12.35 kg');
  });

  it('should keep default display formatting when rounding is disabled', () => {
    expect(
      formatMetricValue(12.341, {
        roundEnabled: false,
        roundMode: 'awayFromZero',
        roundDecimalPlaces: 0,
      }),
    ).toBe('12.34');
  });

  it('should cap decimal places at the supported maximum', () => {
    expect(normalizeRoundDecimalPlaces(MAX_ROUND_DECIMAL_PLACES + 1)).toBe(
      MAX_ROUND_DECIMAL_PLACES,
    );
  });

  it('should format values without throwing when decimal places exceed the supported maximum', () => {
    expect(
      formatMetricValue(12.34, {
        roundEnabled: true,
        roundMode: 'awayFromZero',
        roundDecimalPlaces: MAX_ROUND_DECIMAL_PLACES + 1,
      }),
    ).toBe(
      new Intl.NumberFormat('en-US', {
        minimumFractionDigits: MAX_ROUND_DECIMAL_PLACES,
        maximumFractionDigits: MAX_ROUND_DECIMAL_PLACES,
      }).format(12.34),
    );
  });
});
