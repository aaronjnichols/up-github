import { getStickyTextColor } from './sticky-note-colors';

describe('getStickyTextColor', () => {
  beforeEach(() => {
    document.documentElement.style.setProperty('--color-base-content', '#f8fafc');
  });

  it('should fall back to dark text when the configured stroke color has poor contrast', () => {
    const textColor = getStickyTextColor('#fef08a', 'var(--color-base-content)');

    expect(textColor).toBe('#1f2937');
  });

  it('should preserve an explicit high-contrast stroke color', () => {
    const textColor = getStickyTextColor('#fef08a', '#111827');

    expect(textColor).toBe('rgb(17, 24, 39)');
  });
});
