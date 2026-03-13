type RgbColor = {
  r: number;
  g: number;
  b: number;
};

function resolveCssVariable(color: string | undefined, fallback: string): string {
  if (!color) {
    return fallback;
  }

  if (!color.startsWith('var(')) {
    return color;
  }

  const varName = color.substring(4, color.length - 1);
  return getComputedStyle(document.documentElement).getPropertyValue(varName).trim() || fallback;
}

function normalizeColor(color: string): string | null {
  if (typeof document === 'undefined' || !document.body) {
    return null;
  }

  const sample = document.createElement('span');
  sample.style.color = color;
  document.body.appendChild(sample);
  const normalized = getComputedStyle(sample).color;
  sample.remove();

  return normalized || null;
}

function parseRgbColor(color: string): RgbColor | null {
  const match = color.match(
    /^rgba?\(\s*(\d+(?:\.\d+)?)\s*,\s*(\d+(?:\.\d+)?)\s*,\s*(\d+(?:\.\d+)?)/i,
  );

  if (!match) {
    return null;
  }

  return {
    r: Number(match[1]),
    g: Number(match[2]),
    b: Number(match[3]),
  };
}

function getRelativeLuminance(color: RgbColor): number {
  const channels = [color.r, color.g, color.b].map((channel) => {
    const normalized = channel / 255;
    return normalized <= 0.03928 ? normalized / 12.92 : ((normalized + 0.055) / 1.055) ** 2.4;
  });

  return channels[0] * 0.2126 + channels[1] * 0.7152 + channels[2] * 0.0722;
}

function getContrastRatio(first: RgbColor, second: RgbColor): number {
  const lighter = Math.max(getRelativeLuminance(first), getRelativeLuminance(second));
  const darker = Math.min(getRelativeLuminance(first), getRelativeLuminance(second));

  return (lighter + 0.05) / (darker + 0.05);
}

export function getStickyTextColor(
  fillColor: string | undefined,
  strokeColor: string | undefined,
): string {
  const resolvedFill = normalizeColor(resolveCssVariable(fillColor, '#fef08a'));
  const resolvedStroke = normalizeColor(resolveCssVariable(strokeColor, '#1f2937'));

  if (resolvedFill && resolvedStroke) {
    const fillRgb = parseRgbColor(resolvedFill);
    const strokeRgb = parseRgbColor(resolvedStroke);

    if (fillRgb && strokeRgb && getContrastRatio(strokeRgb, fillRgb) >= 4.5) {
      return resolvedStroke;
    }

    if (fillRgb) {
      return getRelativeLuminance(fillRgb) > 0.45 ? '#1f2937' : '#f9fafb';
    }
  }

  return '#1f2937';
}
