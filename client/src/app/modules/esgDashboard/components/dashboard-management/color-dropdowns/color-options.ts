export type LabeledValueOption = { label: string; value: string };

export const METRIC_COLOR_OPTIONS: LabeledValueOption[] = [
  { label: 'Default', value: 'text-base-content' },
  { label: 'Primary', value: 'text-primary' },
  { label: 'Secondary', value: 'text-secondary' },
  { label: 'Success', value: 'text-success' },
  { label: 'Warning', value: 'text-warning' },
  { label: 'Error', value: 'text-error' },
  { label: 'Info', value: 'text-info' },
  { label: 'Atwell Red', value: 'text-atwell-red' },
  { label: 'Atwell Blue', value: 'text-atwell-blue' },
  { label: 'Atwell Dark Blue', value: 'text-atwell-dark-blue' },
  { label: 'Atwell Light Blue', value: 'text-atwell-light-blue' },
  { label: 'Atwell Gray', value: 'text-atwell-gray' },
  { label: 'Atwell Yellow', value: 'text-atwell-yellow' },
  { label: 'White', value: 'text-white' },
  { label: 'Black', value: 'text-black' },
];

export const BACKGROUND_COLOR_OPTIONS: LabeledValueOption[] = [
  { label: 'Default', value: 'bg-base-100' },
  { label: 'Neutral', value: 'bg-base-200' },
  { label: 'Primary', value: 'bg-primary' },
  { label: 'Secondary', value: 'bg-secondary' },
  { label: 'Success', value: 'bg-success' },
  { label: 'Warning', value: 'bg-warning' },
  { label: 'Error', value: 'bg-error' },
  { label: 'Info', value: 'bg-info' },
  { label: 'Atwell Red', value: 'bg-atwell-red' },
  { label: 'Atwell Blue', value: 'bg-atwell-blue' },
  { label: 'Atwell Dark Blue', value: 'bg-atwell-dark-blue' },
  { label: 'Atwell Light Blue', value: 'bg-atwell-light-blue' },
  { label: 'Atwell Gray', value: 'bg-atwell-gray' },
  { label: 'Atwell Yellow', value: 'bg-atwell-yellow' },
  { label: 'White', value: 'bg-white' },
  { label: 'Black', value: 'bg-black' },
];

export const BORDER_COLOR_OPTIONS: LabeledValueOption[] = [
  { label: 'Default', value: 'border-base-content' },
  { label: 'Neutral', value: 'border-base-200' },
  { label: 'Primary', value: 'border-primary' },
  { label: 'Secondary', value: 'border-secondary' },
  { label: 'Success', value: 'border-success' },
  { label: 'Warning', value: 'border-warning' },
  { label: 'Error', value: 'border-error' },
  { label: 'Info', value: 'border-info' },
  { label: 'Atwell Red', value: 'border-atwell-red' },
  { label: 'Atwell Blue', value: 'border-atwell-blue' },
  { label: 'Atwell Dark Blue', value: 'border-atwell-dark-blue' },
  { label: 'Atwell Light Blue', value: 'border-atwell-light-blue' },
  { label: 'Atwell Gray', value: 'border-atwell-gray' },
  { label: 'Atwell Yellow', value: 'border-atwell-yellow' },
  { label: 'White', value: 'border-white' },
  { label: 'Black', value: 'border-black' },
];

export function filterOptionByLabel(option: { label: string }, filterText: string): boolean {
  return option.label.toLowerCase().includes(filterText.toLowerCase());
}

export function trackOptionByValue(index: number, option: { value: string }): string {
  return option.value;
}

export function metricTextClassToSwatchBgClass(metricColorClass: string): string {
  return metricColorClass.replace('text-', 'bg-');
}

export function borderClassToSwatchBgClass(borderColorClass: string): string {
  return borderColorClass.replace('border-', 'bg-');
}
