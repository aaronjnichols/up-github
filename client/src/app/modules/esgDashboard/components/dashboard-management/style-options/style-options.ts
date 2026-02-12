export type LabeledValueOption = { label: string; value: string };

export const TEXT_SIZE_OPTIONS: LabeledValueOption[] = [
  { label: 'Extra Small', value: 'text-xs' },
  { label: 'Small', value: 'text-sm' },
  { label: 'Base', value: 'text-base' },
  { label: 'Large', value: 'text-lg' },
  { label: 'Extra Large', value: 'text-xl' },
  { label: '2X Large', value: 'text-2xl' },
  { label: '3X Large', value: 'text-3xl' },
  { label: '4X Large', value: 'text-4xl' },
  { label: '5X Large', value: 'text-5xl' },
];

export const BORDER_STYLE_OPTIONS: LabeledValueOption[] = [
  { label: 'Solid', value: 'solid' },
  { label: 'Dashed', value: 'dashed' },
  { label: 'Dotted', value: 'dotted' },
];

export const JUSTIFY_OPTIONS: LabeledValueOption[] = [
  { label: 'Left', value: 'text-left' },
  { label: 'Center', value: 'text-center' },
  { label: 'Right', value: 'text-right' },
];

export const VERTICAL_ALIGN_OPTIONS: LabeledValueOption[] = [
  { label: 'Top', value: 'vertical-top' },
  { label: 'Center', value: 'vertical-center' },
  { label: 'Bottom', value: 'vertical-bottom' },
];

export const PADDING_OPTIONS: LabeledValueOption[] = [
  { label: 'None', value: 'p-0' },
  { label: 'Small', value: 'p-2' },
  { label: 'Medium', value: 'p-4' },
  { label: 'Large', value: 'p-6' },
  { label: 'Extra Large', value: 'p-8' },
];

export function filterOptionByLabel(option: { label: string }, filterText: string): boolean {
  return option.label.toLowerCase().includes(filterText.toLowerCase());
}

export function trackOptionByValue(index: number, option: { value: unknown }): unknown {
  return (option as { value: unknown }).value;
}
