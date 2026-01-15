export type LabeledValueOption = { label: string; value: string };

export type ColorPickerOption = {
  label: string;
  value: string;
  swatchClass: string;
};

export const METRIC_COLOR_OPTIONS: ColorPickerOption[] = [
  { label: 'Default', value: 'text-base-content', swatchClass: 'bg-base-content' },
  { label: 'Primary', value: 'text-primary', swatchClass: 'bg-primary' },
  { label: 'Secondary', value: 'text-secondary', swatchClass: 'bg-secondary' },
  { label: 'Success', value: 'text-success', swatchClass: 'bg-success' },
  { label: 'Warning', value: 'text-warning', swatchClass: 'bg-warning' },
  { label: 'Error', value: 'text-error', swatchClass: 'bg-error' },
  { label: 'Info', value: 'text-info', swatchClass: 'bg-info' },
  { label: 'Atwell Red', value: 'text-atwell-red', swatchClass: 'bg-atwell-red' },
  { label: 'Atwell Blue', value: 'text-atwell-blue', swatchClass: 'bg-atwell-blue' },
  { label: 'Atwell Dark Blue', value: 'text-atwell-dark-blue', swatchClass: 'bg-atwell-dark-blue' },
  {
    label: 'Atwell Light Blue',
    value: 'text-atwell-light-blue',
    swatchClass: 'bg-atwell-light-blue',
  },
  { label: 'Atwell Gray', value: 'text-atwell-gray', swatchClass: 'bg-atwell-gray' },
  { label: 'Atwell Yellow', value: 'text-atwell-yellow', swatchClass: 'bg-atwell-yellow' },
  { label: 'White', value: 'text-white', swatchClass: 'bg-white' },
  { label: 'Black', value: 'text-black', swatchClass: 'bg-black' },
];

export const BACKGROUND_COLOR_OPTIONS: ColorPickerOption[] = [
  { label: 'Default', value: 'bg-base-100', swatchClass: 'bg-base-100' },
  { label: 'Neutral', value: 'bg-base-200', swatchClass: 'bg-base-200' },
  { label: 'Primary', value: 'bg-primary', swatchClass: 'bg-primary' },
  { label: 'Secondary', value: 'bg-secondary', swatchClass: 'bg-secondary' },
  { label: 'Success', value: 'bg-success', swatchClass: 'bg-success' },
  { label: 'Warning', value: 'bg-warning', swatchClass: 'bg-warning' },
  { label: 'Error', value: 'bg-error', swatchClass: 'bg-error' },
  { label: 'Info', value: 'bg-info', swatchClass: 'bg-info' },
  { label: 'Atwell Red', value: 'bg-atwell-red', swatchClass: 'bg-atwell-red' },
  { label: 'Atwell Blue', value: 'bg-atwell-blue', swatchClass: 'bg-atwell-blue' },
  { label: 'Atwell Dark Blue', value: 'bg-atwell-dark-blue', swatchClass: 'bg-atwell-dark-blue' },
  {
    label: 'Atwell Light Blue',
    value: 'bg-atwell-light-blue',
    swatchClass: 'bg-atwell-light-blue',
  },
  { label: 'Atwell Gray', value: 'bg-atwell-gray', swatchClass: 'bg-atwell-gray' },
  { label: 'Atwell Yellow', value: 'bg-atwell-yellow', swatchClass: 'bg-atwell-yellow' },
  { label: 'White', value: 'bg-white', swatchClass: 'bg-white' },
  { label: 'Black', value: 'bg-black', swatchClass: 'bg-black' },
];

export const BORDER_COLOR_OPTIONS: ColorPickerOption[] = [
  { label: 'Default', value: 'border-base-content', swatchClass: 'bg-base-content' },
  { label: 'Neutral', value: 'border-base-200', swatchClass: 'bg-base-200' },
  { label: 'Primary', value: 'border-primary', swatchClass: 'bg-primary' },
  { label: 'Secondary', value: 'border-secondary', swatchClass: 'bg-secondary' },
  { label: 'Success', value: 'border-success', swatchClass: 'bg-success' },
  { label: 'Warning', value: 'border-warning', swatchClass: 'bg-warning' },
  { label: 'Error', value: 'border-error', swatchClass: 'bg-error' },
  { label: 'Info', value: 'border-info', swatchClass: 'bg-info' },
  { label: 'Atwell Red', value: 'border-atwell-red', swatchClass: 'bg-atwell-red' },
  { label: 'Atwell Blue', value: 'border-atwell-blue', swatchClass: 'bg-atwell-blue' },
  {
    label: 'Atwell Dark Blue',
    value: 'border-atwell-dark-blue',
    swatchClass: 'bg-atwell-dark-blue',
  },
  {
    label: 'Atwell Light Blue',
    value: 'border-atwell-light-blue',
    swatchClass: 'bg-atwell-light-blue',
  },
  { label: 'Atwell Gray', value: 'border-atwell-gray', swatchClass: 'bg-atwell-gray' },
  { label: 'Atwell Yellow', value: 'border-atwell-yellow', swatchClass: 'bg-atwell-yellow' },
  { label: 'White', value: 'border-white', swatchClass: 'bg-white' },
  { label: 'Black', value: 'border-black', swatchClass: 'bg-black' },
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
