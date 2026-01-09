import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { SectionBindingModel, SectionViewModel } from '../../../dataDashboards/viewmodels';
import { SectionPreviewComponent } from '../section-preview/section-preview';
import { BackgroundColorDropdownComponent } from './color-dropdowns/background-color-dropdown';
import { BorderColorDropdownComponent } from './color-dropdowns/border-color-dropdown';
import { MetricColorDropdownComponent } from './color-dropdowns/metric-color-dropdown';

type StyleOption = { label: string; value: string };

type SectionFormModel = {
  title: FormControl<string | null>;
  description: FormControl<string>;
  columnCount: FormControl<number>;
  columnSpan: FormControl<number>;
  isCollapsible: FormControl<boolean>;
  isCollapsedByDefault: FormControl<boolean>;
  backgroundColor: FormControl<string>;
  textColor: FormControl<string>;
  borderStyle: FormControl<string>;
  borderColor: FormControl<string>;
  showBorder: FormControl<boolean>;
  titleJustify: FormControl<string>;
  descriptionJustify: FormControl<string>;
  padding: FormControl<string>;
  isActive: FormControl<boolean>;
};

export type SectionFormValue = Omit<SectionBindingModel, 'dashboardId' | 'displayOrder'>;

@Component({
  selector: 'app-section-form',
  imports: [
    BackgroundColorDropdownComponent,
    BorderColorDropdownComponent,
    Button,
    Checkbox,
    CommonModule,
    DropDown,
    Icon,
    InputText,
    MetricColorDropdownComponent,
    Modal,
    ReactiveFormsModule,
    SectionPreviewComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      [title]="isEditing() ? 'Edit Section' : 'Add Section'"
      width="Large">
      @if (isOpen()) {
        <div class="my-4 grid grid-cols-2 gap-6">
          <div class="flex flex-col">
            <div role="tablist" class="tabs-box mb-4 tabs tabs-sm">
              <button
                role="tab"
                type="button"
                class="tab"
                [class.tab-active]="activeTab() === 'settings'"
                (click)="activeTab.set('settings')">
                Settings
              </button>
              <button
                role="tab"
                type="button"
                class="tab"
                [class.tab-active]="activeTab() === 'styling'"
                (click)="activeTab.set('styling')">
                Styling
              </button>
            </div>

            <form
              id="sectionForm"
              #sectionFormRef="ngForm"
              [formGroup]="sectionForm"
              (ngSubmit)="onSubmit()"
              class="flex flex-auto flex-col gap-4">
              @if (activeTab() === 'settings') {
                <div class="space-y-4">
                  <app-input-text
                    [formControl]="titleControl()"
                    label="Title"
                    placeholder="Section title"
                    class="block" />

                  <app-input-text
                    [formControl]="descriptionControl()"
                    label="Description"
                    placeholder="Section description"
                    class="block" />

                  <div>
                    <label class="label" for="column-count-dropdown">Section Columns</label>
                    <app-dropdown
                      id="column-count-dropdown"
                      [items]="columnCountOptions()"
                      [filterFn]="filterOptions"
                      [trackBy]="trackOption"
                      [selectedItem]="getSelectedColumnCount()"
                      (selectionChange)="onColumnCountSelected($event)"
                      placeholder="Select column count">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <label class="label" for="column-span-dropdown">Column Span</label>
                    <app-dropdown
                      id="column-span-dropdown"
                      [items]="columnSpanOptions()"
                      [filterFn]="filterOptions"
                      [trackBy]="trackOption"
                      [selectedItem]="getSelectedColumnSpan()"
                      (selectionChange)="onColumnSpanSelected($event)"
                      placeholder="Select column span">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <app-checkbox
                    [formControl]="isCollapsibleControl()"
                    [checked]="!!isCollapsibleControl().value"
                    label="Is Collapsible"
                    class="block" />

                  @if (isCollapsibleValue()) {
                    <app-checkbox
                      [formControl]="isCollapsedByDefaultControl()"
                      [checked]="!!isCollapsedByDefaultControl().value"
                      label="Collapsed by Default"
                      class="block" />
                  }

                  <app-checkbox
                    [formControl]="isActiveControl()"
                    [checked]="!!isActiveControl().value"
                    label="Is Visible"
                    class="block" />
                </div>
              }

              @if (activeTab() === 'styling') {
                <div class="space-y-4">
                  <div>
                    <label class="label" for="bg-color-dropdown">Background Color</label>
                    <app-background-color-dropdown
                      id="bg-color-dropdown"
                      [value]="sectionForm.controls.backgroundColor.value"
                      (valueChange)="onBackgroundColorChanged($event)" />
                  </div>

                  <div>
                    <label class="label" for="text-color-dropdown">Text Color</label>
                    <app-metric-color-dropdown
                      id="text-color-dropdown"
                      [value]="sectionForm.controls.textColor.value"
                      (valueChange)="onTextColorChanged($event)" />
                  </div>

                  <div>
                    <label class="label" for="border-style-dropdown">Border Style</label>
                    <app-dropdown
                      id="border-style-dropdown"
                      [items]="borderStyleOptions()"
                      [filterFn]="filterOptions"
                      [trackBy]="trackOption"
                      [selectedItem]="getSelectedBorderStyle()"
                      (selectionChange)="onBorderStyleSelected($event)"
                      placeholder="Select border style">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <label class="label" for="border-color-dropdown">Border Color</label>
                    <app-border-color-dropdown
                      id="border-color-dropdown"
                      [value]="sectionForm.controls.borderColor.value"
                      (valueChange)="onBorderColorChanged($event)" />
                  </div>

                  <app-checkbox
                    [formControl]="showBorderControl()"
                    [checked]="!!showBorderControl().value"
                    label="Show Border"
                    class="block" />

                  <div>
                    <label class="label" for="padding-dropdown">Padding</label>
                    <app-dropdown
                      id="padding-dropdown"
                      [items]="paddingOptions()"
                      [filterFn]="filterOptions"
                      [trackBy]="trackOption"
                      [selectedItem]="getSelectedPadding()"
                      (selectionChange)="onPaddingSelected($event)"
                      placeholder="Select padding">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <label class="label" for="title-justify-dropdown">Title Alignment</label>
                    <app-dropdown
                      id="title-justify-dropdown"
                      [items]="justifyOptions()"
                      [filterFn]="filterOptions"
                      [trackBy]="trackOption"
                      [selectedItem]="getSelectedTitleJustify()"
                      (selectionChange)="onTitleJustifySelected($event)"
                      placeholder="Select title alignment">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>

                  <div>
                    <label class="label" for="description-justify-dropdown"
                      >Description Alignment</label
                    >
                    <app-dropdown
                      id="description-justify-dropdown"
                      [items]="justifyOptions()"
                      [filterFn]="filterOptions"
                      [trackBy]="trackOption"
                      [selectedItem]="getSelectedDescriptionJustify()"
                      (selectionChange)="onDescriptionJustifySelected($event)"
                      placeholder="Select description alignment">
                      <ng-template #selected let-item>
                        <div>{{ item.label }}</div>
                      </ng-template>
                      <ng-template #item let-option>
                        <div class="px-4 py-3">{{ option.label }}</div>
                      </ng-template>
                    </app-dropdown>
                  </div>
                </div>
              }

              <ng-template #footer>
                <div class="mt-6 flex justify-end gap-2">
                  <app-button text="Cancel" color="Secondary" type="button" (click)="onCancel()" />
                  <app-button text="Save" color="Primary" type="submit" form="sectionForm" />
                </div>
              </ng-template>
            </form>
          </div>

          <div class="flex flex-col">
            <div class="mb-3 flex items-center justify-between">
              <h3 class="text-sm font-semibold text-base-content/60 uppercase">Preview</h3>
              <button
                type="button"
                (click)="togglePreviewTheme()"
                class="btn gap-2 btn-ghost btn-sm"
                [title]="previewIsDark() ? 'Switch to light mode' : 'Switch to dark mode'">
                @if (previewIsDark()) {
                  <app-icon iconCode="light_mode" />
                  <span class="text-xs">Light Mode</span>
                } @else {
                  <app-icon iconCode="dark_mode" />
                  <span class="text-xs">Dark Mode</span>
                }
              </button>
            </div>
            <div
              [attr.data-theme]="previewIsDark() ? 'dark' : 'light'"
              class="rounded-lg p-4 transition-colors">
              <app-section-preview [section]="previewSection()" />
            </div>
          </div>
        </div>
      }
    </app-modal>
  `,
})
export class SectionFormComponent {
  private readonly fb = inject(NonNullableFormBuilder);

  readonly isOpen = input.required<boolean>();
  readonly isEditing = input<boolean>(false);
  readonly section = input<SectionViewModel | null>(null);
  readonly dashboardColumnCount = input<number>(2);

  readonly save = output<SectionFormValue>();
  readonly closeDialog = output<void>();

  protected readonly activeTab = signal<'settings' | 'styling'>('settings');
  protected readonly previewIsDark = signal(false);

  protected readonly borderStyleOptions = computed(() => [
    { label: 'Solid', value: 'solid' },
    { label: 'Dashed', value: 'dashed' },
    { label: 'Dotted', value: 'dotted' },
  ]);

  protected readonly justifyOptions = computed(() => [
    { label: 'Left', value: 'text-left' },
    { label: 'Center', value: 'text-center' },
    { label: 'Right', value: 'text-right' },
  ]);

  protected readonly paddingOptions = computed(() => [
    { label: 'None', value: 'p-0' },
    { label: 'Small', value: 'p-2' },
    { label: 'Medium', value: 'p-4' },
    { label: 'Large', value: 'p-6' },
    { label: 'Extra Large', value: 'p-8' },
  ]);

  protected readonly columnCountOptions = computed(() => [
    { label: '1 Column', value: 1 },
    { label: '2 Columns', value: 2 },
    { label: '3 Columns', value: 3 },
    { label: '4 Columns', value: 4 },
    { label: '5 Columns', value: 5 },
    { label: '6 Columns', value: 6 },
  ]);

  protected readonly columnSpanOptions = computed(() => {
    const maxCols = this.dashboardColumnCount() || 2;
    return Array.from({ length: maxCols }, (_, i) => ({
      label: i + 1 === 1 ? '1 Column' : `${i + 1} Columns`,
      value: i + 1,
    }));
  });

  protected readonly sectionForm = this.fb.group<SectionFormModel>({
    title: this.fb.control(''),
    description: this.fb.control(''),
    columnCount: this.fb.control(2),
    columnSpan: this.fb.control(1),
    isCollapsible: this.fb.control(false),
    isCollapsedByDefault: this.fb.control(false),
    backgroundColor: this.fb.control('bg-base-100'),
    textColor: this.fb.control('text-base-content'),
    borderStyle: this.fb.control('solid'),
    borderColor: this.fb.control('border-base-content'),
    showBorder: this.fb.control(true),
    titleJustify: this.fb.control('text-left'),
    descriptionJustify: this.fb.control('text-left'),
    padding: this.fb.control('p-4'),
    isActive: this.fb.control(true),
  });

  protected readonly formValue = toSignal(this.sectionForm.valueChanges, {
    initialValue: this.sectionForm.getRawValue(),
  });

  protected readonly previewSection = computed<SectionViewModel>(() => {
    const section = this.section();
    const form = this.formValue();

    return {
      ...(section || {
        id: 0,
        dashboardId: 0,
        displayOrder: 0,
        createdUtc: Date.now(),
        createdBy: '',
        modifiedUtc: Date.now(),
        modifiedBy: '',
      }),
      ...form,
    } as SectionViewModel;
  });

  protected readonly isCollapsibleValue = toSignal(
    this.sectionForm.controls.isCollapsible.valueChanges,
    { initialValue: false },
  );

  constructor() {
    effect(() => {
      if (!this.isOpen()) return;

      const section = this.section();
      if (this.isEditing() && section) {
        this.sectionForm.patchValue({
          title: section.title,
          description: section.description || '',
          columnCount: section.columnCount || 2,
          columnSpan: section.columnSpan || 1,
          isCollapsible: section.isCollapsible,
          isCollapsedByDefault: section.isCollapsedByDefault,
          backgroundColor: section.backgroundColor || 'bg-base-100',
          textColor: section.textColor || 'text-base-content',
          borderStyle: section.borderStyle || 'solid',
          borderColor: section.borderColor || 'border-base-content',
          showBorder: section.showBorder !== false,
          titleJustify: section.titleJustify || 'text-left',
          descriptionJustify: section.descriptionJustify || 'text-left',
          padding: section.padding || 'p-4',
          isActive: section.isActive,
        });
      } else {
        this.sectionForm.reset({
          title: '',
          description: '',
          columnCount: 2,
          columnSpan: 1,
          isCollapsible: false,
          isCollapsedByDefault: false,
          backgroundColor: 'bg-base-100',
          textColor: 'text-base-content',
          borderStyle: 'solid',
          borderColor: 'border-base-content',
          showBorder: true,
          titleJustify: 'text-left',
          descriptionJustify: 'text-left',
          padding: 'p-4',
          isActive: true,
        });
      }
    });
  }

  protected readonly titleControl = () => this.sectionForm.controls.title;
  protected readonly descriptionControl = () => this.sectionForm.controls.description;
  protected readonly isCollapsibleControl = () => this.sectionForm.controls.isCollapsible;
  protected readonly isCollapsedByDefaultControl = () =>
    this.sectionForm.controls.isCollapsedByDefault;
  protected readonly isActiveControl = () => this.sectionForm.controls.isActive;
  protected readonly showBorderControl = () => this.sectionForm.controls.showBorder;

  protected readonly filterOptions = (option: { label: string }, filterText: string): boolean => {
    return option.label.toLowerCase().includes(filterText.toLowerCase());
  };

  protected readonly trackOption = (index: number, option: { value: unknown }): unknown => {
    return option.value;
  };

  protected getSelectedColumnCount() {
    const value = this.sectionForm.controls.columnCount.value;
    return this.columnCountOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedColumnSpan() {
    const value = this.sectionForm.controls.columnSpan.value;
    return this.columnSpanOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedBorderStyle() {
    const value = this.sectionForm.controls.borderStyle.value;
    return this.borderStyleOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedTitleJustify() {
    const value = this.sectionForm.controls.titleJustify.value;
    return this.justifyOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedDescriptionJustify() {
    const value = this.sectionForm.controls.descriptionJustify.value;
    return this.justifyOptions().find((o) => o.value === value) ?? null;
  }

  protected getSelectedPadding() {
    const value = this.sectionForm.controls.padding.value;
    return this.paddingOptions().find((o) => o.value === value) ?? null;
  }

  protected onDescriptionJustifySelected(option: StyleOption): void {
    this.sectionForm.controls.descriptionJustify.patchValue(option.value);
  }

  protected togglePreviewTheme(): void {
    this.previewIsDark.update((v) => !v);
  }

  protected onColumnCountSelected(option: { value: number }): void {
    this.sectionForm.controls.columnCount.patchValue(option.value);
  }

  protected onColumnSpanSelected(option: { value: number }): void {
    this.sectionForm.controls.columnSpan.patchValue(option.value);
  }

  protected onBackgroundColorChanged(value: string): void {
    this.sectionForm.controls.backgroundColor.patchValue(value);
  }

  protected onTextColorChanged(value: string): void {
    this.sectionForm.controls.textColor.patchValue(value);
  }

  protected onBorderStyleSelected(option: StyleOption): void {
    this.sectionForm.controls.borderStyle.patchValue(option.value);
  }

  protected onBorderColorChanged(value: string): void {
    this.sectionForm.controls.borderColor.patchValue(value);
  }

  protected onTitleJustifySelected(option: StyleOption): void {
    this.sectionForm.controls.titleJustify.patchValue(option.value);
  }

  protected onPaddingSelected(option: StyleOption): void {
    this.sectionForm.controls.padding.patchValue(option.value);
  }

  protected onSubmit(): void {
    if (this.sectionForm.invalid) return;
    this.save.emit(this.sectionForm.getRawValue());
  }

  protected onCancel(): void {
    this.closeDialog.emit();
  }
}
