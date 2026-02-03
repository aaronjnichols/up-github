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
import { JSONContent } from '@tiptap/core';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DropDown } from 'app/components/dropdown/dropdown';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { SectionBindingModel, SectionViewModel } from '../../../dataDashboards/viewmodels';
import { SectionPreviewComponent } from '../section-preview/section-preview';
import {
  BACKGROUND_COLOR_OPTIONS,
  BORDER_COLOR_OPTIONS,
  METRIC_COLOR_OPTIONS,
} from './color-options';
import { ColorPickerComponent } from './color-picker';
import {
  AlignmentPickerComponent,
  BorderStylePickerComponent,
  PaddingPickerComponent,
  TextSizePickerComponent,
} from './style-options';

type SectionFormModel = {
  title: FormControl<string | JSONContent | null>;
  description: FormControl<string | JSONContent>;
  columnCount: FormControl<number>;
  columnSpan: FormControl<number>;
  columnOffset: FormControl<number>;
  isCollapsible: FormControl<boolean>;
  isCollapsedByDefault: FormControl<boolean>;
  backgroundColor: FormControl<string>;
  textColor: FormControl<string>;
  borderStyle: FormControl<string>;
  borderColor: FormControl<string>;
  showBorder: FormControl<boolean>;
  titleJustify: FormControl<string>;
  titleSize: FormControl<string>;
  descriptionJustify: FormControl<string>;
  descriptionSize: FormControl<string>;
  padding: FormControl<string>;
  isActive: FormControl<boolean>;
};

export type SectionFormValue = Omit<SectionBindingModel, 'dashboardId' | 'displayOrder'> & {
  columnOffset: number;
};

@Component({
  selector: 'app-section-form',
  imports: [
    AlignmentPickerComponent,
    BorderStylePickerComponent,
    Button,
    Checkbox,
    ColorPickerComponent,
    CommonModule,
    DropDown,
    Icon,
    Modal,
    PaddingPickerComponent,
    ReactiveFormsModule,
    RichTextEditor,
    SectionPreviewComponent,
    TextSizePickerComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      [title]="isEditing() ? 'Edit Section' : 'Add Section'"
      width="Large">
      @if (isOpen()) {
        <div class="my-4 grid grid-cols-2 gap-6 overflow-x-hidden">
          <div class="flex min-w-0 flex-col">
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
                  <app-rich-text-editor
                    [formControl]="titleControl()"
                    label="Title"
                    placeholder="Section title"
                    [minHeight]="100" />

                  <app-rich-text-editor
                    [formControl]="descriptionControl()"
                    label="Description"
                    placeholder="Section description"
                    [minHeight]="100" />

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

                  <div>
                    <label class="label" for="column-offset-dropdown">Column Offset</label>
                    <app-dropdown
                      id="column-offset-dropdown"
                      [items]="columnOffsetOptions()"
                      [filterFn]="filterOptions"
                      [trackBy]="trackOption"
                      [selectedItem]="getSelectedColumnOffset()"
                      (selectionChange)="onColumnOffsetSelected($event)"
                      placeholder="Select column offset">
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
                  <div
                    class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                    <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                      <app-icon iconCode="palette" class="text-primary" />
                      <span class="text-xs font-bold opacity-60">General Styles</span>
                    </div>

                    <div class="grid grid-cols-2 gap-4">
                      <div>
                        <div class="label !pt-0">Background Color</div>
                        <app-color-picker
                          [value]="sectionForm.controls.backgroundColor.value"
                          [options]="backgroundColorOptions"
                          (valueChange)="onBackgroundColorChanged($event || '')" />
                      </div>

                      <div>
                        <div class="label !pt-0">Text Color</div>
                        <app-color-picker
                          [value]="sectionForm.controls.textColor.value"
                          [options]="metricColorOptions"
                          (valueChange)="onTextColorChanged($event || '')" />
                      </div>
                    </div>
                  </div>

                  <div
                    class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                    <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                      <app-icon iconCode="padding" class="text-primary" />
                      <span class="text-xs font-bold opacity-60">Spacing Styles</span>
                    </div>

                    <app-padding-picker
                      [value]="sectionForm.controls.padding.value"
                      (valueChange)="onPaddingSelected($event)" />
                  </div>

                  <div
                    class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                    <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                      <app-icon iconCode="border_style" class="text-primary" />
                      <span class="text-xs font-bold opacity-60">Border Styles</span>
                    </div>

                    <app-checkbox
                      [formControl]="showBorderControl()"
                      [checked]="!!showBorderControl().value"
                      label="Show Border"
                      class="block" />

                    @if (showBorderValue()) {
                      <div class="flex flex-col gap-1">
                        <div class="label">Style</div>
                        <app-border-style-picker
                          [value]="sectionForm.controls.borderStyle.value"
                          (valueChange)="onBorderStyleSelected($event)" />
                      </div>

                      <div>
                        <div class="label">Color</div>
                        <app-color-picker
                          [value]="sectionForm.controls.borderColor.value"
                          [options]="borderColorOptions"
                          (valueChange)="onBorderColorChanged($event || '')" />
                      </div>
                    }
                  </div>

                  <div class="space-y-6">
                    @if (titleValue()) {
                      <div
                        class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                        <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                          <app-icon iconCode="title" class="text-primary" />
                          <span class="text-xs font-bold opacity-60">Title Styles</span>
                        </div>

                        <app-text-size-picker
                          [value]="sectionForm.controls.titleSize.value"
                          (valueChange)="onTitleSizeSelected($event)" />

                        <div class="flex flex-col gap-1">
                          <div class="label">Alignment</div>
                          <app-alignment-picker
                            [value]="sectionForm.controls.titleJustify.value"
                            (valueChange)="onTitleJustifySelected($event)" />
                        </div>
                      </div>
                    }

                    @if (descriptionValue()) {
                      <div
                        class="flex flex-col gap-4 rounded-lg border border-base-300 bg-base-300/30 p-4">
                        <div class="flex items-center gap-2 border-b border-base-content/10 pb-2">
                          <app-icon iconCode="description" class="text-primary" />
                          <span class="text-xs font-bold opacity-60">Description Styles</span>
                        </div>

                        <app-text-size-picker
                          [value]="sectionForm.controls.descriptionSize.value"
                          (valueChange)="onDescriptionSizeSelected($event)" />

                        <div class="flex flex-col gap-1">
                          <div class="label">Alignment</div>
                          <app-alignment-picker
                            [value]="sectionForm.controls.descriptionJustify.value"
                            (valueChange)="onDescriptionJustifySelected($event)" />
                        </div>
                      </div>
                    }
                  </div>
                </div>
              }

              <ng-template #footer>
                <div class="mt-6 flex items-center justify-between">
                  <div>
                    @if (isEditing() && section()) {
                      <app-button
                        text="Delete"
                        classes="btn-soft"
                        color="Error"
                        type="button"
                        icon="delete"
                        (click)="onDelete()" />
                    }
                  </div>
                  <div class="flex gap-2">
                    <app-button
                      text="Cancel"
                      classes="btn-soft"
                      color="Secondary"
                      type="button"
                      (click)="onCancel()" />
                    <app-button text="Save" color="Primary" type="submit" form="sectionForm" />
                  </div>
                </div>
              </ng-template>
            </form>
          </div>

          <div class="flex min-w-0 flex-col">
            <div class="mb-3 flex items-center justify-between">
              <h3 class="text-sm font-semibold text-base-content/60">Preview</h3>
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
              class="overflow-hidden rounded-lg p-4 transition-colors">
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
  readonly delete = output<SectionViewModel>();
  readonly closeDialog = output<void>();

  protected readonly backgroundColorOptions = BACKGROUND_COLOR_OPTIONS;
  protected readonly metricColorOptions = METRIC_COLOR_OPTIONS;
  protected readonly borderColorOptions = BORDER_COLOR_OPTIONS;

  protected readonly activeTab = signal<'settings' | 'styling'>('settings');
  protected readonly previewIsDark = signal(false);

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

  protected readonly columnOffsetOptions = computed(() => {
    const maxCols = this.dashboardColumnCount() || 2;
    return Array.from({ length: maxCols }, (_, i) => ({
      label: i === 0 ? 'No Offset' : `${i} Column${i > 1 ? 's' : ''} Offset`,
      value: i,
    }));
  });

  protected readonly sectionForm = this.fb.group<SectionFormModel>({
    title: this.fb.control({ type: 'doc', content: [] } as JSONContent),
    description: this.fb.control({ type: 'doc', content: [] } as JSONContent),
    columnCount: this.fb.control(2),
    columnSpan: this.fb.control(1),
    columnOffset: this.fb.control(0),
    isCollapsible: this.fb.control(false),
    isCollapsedByDefault: this.fb.control(false),
    backgroundColor: this.fb.control('bg-base-100'),
    textColor: this.fb.control('text-base-content'),
    borderStyle: this.fb.control('solid'),
    borderColor: this.fb.control('border-base-content'),
    showBorder: this.fb.control(true),
    titleJustify: this.fb.control('text-left'),
    titleSize: this.fb.control('text-lg'),
    descriptionJustify: this.fb.control('text-left'),
    descriptionSize: this.fb.control('text-base'),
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

  protected readonly showBorderValue = toSignal(this.sectionForm.controls.showBorder.valueChanges, {
    initialValue: true,
  });

  protected readonly titleValue = toSignal(this.sectionForm.controls.title.valueChanges, {
    initialValue: this.sectionForm.controls.title.value,
  });

  protected readonly descriptionValue = toSignal(
    this.sectionForm.controls.description.valueChanges,
    {
      initialValue: this.sectionForm.controls.description.value,
    },
  );

  constructor() {
    effect(() => {
      if (!this.isOpen()) return;

      const section = this.section();
      if (this.isEditing() && section) {
        this.sectionForm.patchValue({
          title: this.parseContent(section.title || ''),
          description: this.parseContent(section.description || ''),
          columnCount: section.columnCount || 2,
          columnSpan: section.columnSpan || 1,
          columnOffset: section.columnOffset || 0,
          isCollapsible: section.isCollapsible,
          isCollapsedByDefault: section.isCollapsedByDefault,
          backgroundColor: section.backgroundColor || 'bg-base-100',
          textColor: section.textColor || 'text-base-content',
          borderStyle: section.borderStyle || 'solid',
          borderColor: section.borderColor || 'border-base-content',
          showBorder: section.showBorder !== false,
          titleJustify: section.titleJustify || 'text-left',
          titleSize: section.titleSize || 'text-lg',
          descriptionJustify: section.descriptionJustify || 'text-left',
          descriptionSize: section.descriptionSize || 'text-base',
          padding: section.padding || 'p-4',
          isActive: section.isActive,
        });
      } else {
        this.sectionForm.reset({
          title: { type: 'doc', content: [] },
          description: { type: 'doc', content: [] },
          columnCount: 2,
          columnSpan: 1,
          columnOffset: 0,
          isCollapsible: false,
          isCollapsedByDefault: false,
          backgroundColor: 'bg-base-100',
          textColor: 'text-base-content',
          borderStyle: 'solid',
          borderColor: 'border-base-content',
          showBorder: true,
          titleJustify: 'text-left',
          titleSize: 'text-lg',
          descriptionJustify: 'text-left',
          descriptionSize: 'text-base',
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

  protected getSelectedColumnOffset() {
    const value = this.sectionForm.controls.columnOffset.value;
    return this.columnOffsetOptions().find((o) => o.value === value) ?? null;
  }

  protected onDescriptionJustifySelected(value: string): void {
    this.sectionForm.controls.descriptionJustify.patchValue(value);
  }

  protected onTitleSizeSelected(value: string): void {
    this.sectionForm.controls.titleSize.patchValue(value);
  }

  protected onDescriptionSizeSelected(value: string): void {
    this.sectionForm.controls.descriptionSize.patchValue(value);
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

  protected onColumnOffsetSelected(option: { value: number }): void {
    this.sectionForm.controls.columnOffset.patchValue(option.value);
  }

  protected onBackgroundColorChanged(value: string): void {
    this.sectionForm.controls.backgroundColor.patchValue(value);
  }

  protected onTextColorChanged(value: string): void {
    this.sectionForm.controls.textColor.patchValue(value);
  }

  protected onBorderStyleSelected(value: string): void {
    this.sectionForm.controls.borderStyle.patchValue(value);
  }

  protected onBorderColorChanged(value: string): void {
    this.sectionForm.controls.borderColor.patchValue(value);
  }

  protected onTitleJustifySelected(value: string): void {
    this.sectionForm.controls.titleJustify.patchValue(value);
  }

  protected onPaddingSelected(value: string): void {
    this.sectionForm.controls.padding.patchValue(value);
  }

  protected onSubmit(): void {
    if (this.sectionForm.invalid) return;
    const rawValue = this.sectionForm.getRawValue();
    const title =
      typeof rawValue.title === 'string' || rawValue.title === null
        ? rawValue.title
        : JSON.stringify(rawValue.title);
    const description =
      typeof rawValue.description === 'string'
        ? rawValue.description
        : JSON.stringify(rawValue.description);

    this.save.emit({
      ...rawValue,
      title,
      description,
    } as SectionFormValue);
  }

  protected onCancel(): void {
    this.closeDialog.emit();
  }

  protected onDelete(): void {
    const section = this.section();
    if (section) {
      this.delete.emit(section);
    }
  }

  private parseContent(content: string): JSONContent {
    if (!content) return { type: 'doc', content: [] };

    try {
      const parsed = JSON.parse(content);
      if (typeof parsed === 'object' && parsed !== null) {
        return parsed as JSONContent;
      }
    } catch {
      // Not JSON, treat as plain text
    }

    return {
      type: 'doc',
      content: [
        {
          type: 'paragraph',
          content: [{ type: 'text', text: content }],
        },
      ],
    };
  }
}
