import { CdkDragDrop, DragDropModule, moveItemInArray } from '@angular/cdk/drag-drop';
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
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { forkJoin } from 'rxjs';
import {
  DateOptionViewModel,
  SectionBindingModel,
  SectionViewModel,
} from '../../../dataDashboards/viewmodels';
import { SectionPreviewComponent } from '../section-preview/section-preview';
import {
  BACKGROUND_COLOR_OPTIONS,
  BORDER_COLOR_OPTIONS,
  METRIC_COLOR_OPTIONS,
} from './color-options';
import { ColorPickerComponent } from './color-picker';
import { DateOptionFormComponent, type DateOptionFormValue } from './date-option-form';
import { DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG } from './rich-text-toolbar-config';
import {
  BorderStylePickerComponent,
  ColumnOffsetPickerComponent,
  ColumnSpanPickerComponent,
  PaddingPickerComponent,
} from './style-options';

type SectionFormModel = {
  title: FormControl<string>;
  content: FormControl<string | JSONContent>;
  columnCount: FormControl<number>;
  columnSpan: FormControl<number>;
  columnOffset: FormControl<number>;
  isCollapsible: FormControl<boolean>;
  isCollapsedByDefault: FormControl<boolean>;
  constrainDateOptionsToDashboardRange: FormControl<boolean>;
  backgroundColor: FormControl<string>;
  textColor: FormControl<string>;
  borderStyle: FormControl<string>;
  borderColor: FormControl<string>;
  showBorder: FormControl<boolean>;
  padding: FormControl<string>;
  isActive: FormControl<boolean>;
};

export type SectionFormValue = Omit<SectionBindingModel, 'dashboardId' | 'displayOrder'> & {
  columnOffset: number;
};

@Component({
  selector: 'app-section-form',
  imports: [
    BorderStylePickerComponent,
    Button,
    Checkbox,
    ColorPickerComponent,
    ColumnOffsetPickerComponent,
    ColumnSpanPickerComponent,
    CommonModule,
    DragDropModule,
    Icon,
    DateOptionFormComponent,
    InputText,
    Modal,
    PaddingPickerComponent,
    ReactiveFormsModule,
    RichTextEditor,
    SectionPreviewComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal
      [visible]="isOpen()"
      (visibleChange)="closeDialog.emit()"
      [title]="isEditing() ? 'Edit Section' : 'Add Section'"
      width="Full">
      @if (isOpen()) {
        <div class="my-4 grid grid-cols-2 gap-6 overflow-x-hidden px-2">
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
              <button
                role="tab"
                type="button"
                class="tab"
                [class.tab-active]="activeTab() === 'date-options'"
                (click)="activeTab.set('date-options')">
                Date Options
              </button>
            </div>

            <form
              id="sectionForm"
              #sectionFormRef="ngForm"
              [formGroup]="sectionForm"
              (ngSubmit)="onSubmit()"
              class="flex flex-auto flex-col gap-4">
              @if (activeTab() === 'settings') {
                <div class="flex flex-col gap-4">
                  <app-input-text
                    [formControl]="titleControl()"
                    label="Title"
                    placeholder="Section title" />

                  <app-rich-text-editor
                    [formControl]="contentControl()"
                    [toolbarConfig]="toolbarConfig"
                    label="Content"
                    placeholder="Section content"
                    [minHeight]="200" />

                  <div>
                    <div class="label">Section Columns</div>
                    <app-column-span-picker
                      [value]="sectionForm.controls.columnCount.value"
                      [maxColumns]="6"
                      (valueChange)="sectionForm.controls.columnCount.patchValue($event)" />
                  </div>

                  <div>
                    <div class="label">Column Span</div>
                    <app-column-span-picker
                      [value]="sectionForm.controls.columnSpan.value"
                      [maxColumns]="dashboardColumnCount() || 2"
                      (valueChange)="sectionForm.controls.columnSpan.patchValue($event)" />
                  </div>

                  <div>
                    <div class="label">Column Offset</div>
                    <app-column-offset-picker
                      [value]="sectionForm.controls.columnOffset.value"
                      [maxColumns]="dashboardColumnCount() || 2"
                      (valueChange)="sectionForm.controls.columnOffset.patchValue($event)" />
                  </div>

                  <label class="label cursor-pointer justify-start gap-3">
                    <input
                      id="is-collapsible-toggle"
                      type="checkbox"
                      class="toggle toggle-primary toggle-sm"
                      [formControl]="sectionForm.controls.isCollapsible" />
                    <span class="label-text">Is Collapsible</span>
                  </label>

                  <div
                    class="overflow-hidden transition-all duration-200 ease-out"
                    [class.max-h-0]="!isCollapsibleValue()"
                    [class.opacity-0]="!isCollapsibleValue()"
                    [class.pointer-events-none]="!isCollapsibleValue()"
                    [class.max-h-16]="isCollapsibleValue()"
                    [class.opacity-100]="isCollapsibleValue()">
                    <label class="label cursor-pointer justify-start gap-3">
                      <input
                        id="is-collapsed-by-default-toggle"
                        type="checkbox"
                        class="toggle toggle-primary toggle-sm"
                        [formControl]="sectionForm.controls.isCollapsedByDefault" />
                      <span class="label-text">Collapsed by Default</span>
                    </label>
                  </div>

                  <label class="label cursor-pointer justify-start gap-3">
                    <input
                      id="is-visible-toggle"
                      type="checkbox"
                      class="toggle toggle-primary toggle-sm"
                      [formControl]="sectionForm.controls.isActive" />
                    <span class="label-text">Is Visible</span>
                  </label>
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

                    <div>
                      <div class="label pt-0!">Background Color</div>
                      <app-color-picker
                        [value]="sectionForm.controls.backgroundColor.value"
                        [options]="backgroundColorOptions"
                        (valueChange)="onBackgroundColorChanged($event || '')" />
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
                </div>
              }

              @if (activeTab() === 'date-options') {
                <div class="flex flex-col gap-4">
                  <div class="flex items-center justify-between">
                    <h3 class="text-sm font-bold">Section-Specific Date Options</h3>
                    @if (isEditing()) {
                      <app-button
                        text="Add Option"
                        icon="add"
                        classes="btn-sm"
                        color="Primary"
                        (click)="openAddDateOptionDialog()" />
                    }
                  </div>
                  <p class="text-xs opacity-60">
                    If any date options are defined here, they will override the dashboard-level
                    options for this section.
                  </p>
                  <label class="label cursor-pointer justify-start gap-3">
                    <input
                      id="constrain-section-date-options-toggle"
                      type="checkbox"
                      class="toggle toggle-primary toggle-sm"
                      [formControl]="sectionForm.controls.constrainDateOptionsToDashboardRange" />
                    <span class="label-text">
                      Constrain section date options to the selected dashboard date range
                    </span>
                  </label>
                  @if (isEditing()) {
                    <div
                      class="flex flex-col gap-2"
                      cdkDropList
                      (cdkDropListDropped)="onDrop($event)">
                      @for (option of sectionDateOptions(); track option.id) {
                        <div
                          class="flex items-center justify-between rounded-lg border border-base-300 bg-base-200/30 p-3"
                          cdkDrag>
                          <div class="flex items-center gap-3">
                            <div
                              class="cursor-grab opacity-40 hover:opacity-100 active:cursor-grabbing"
                              cdkDragHandle>
                              <app-icon iconCode="drag_indicator" />
                            </div>
                            <div>
                              <div class="text-sm font-bold">{{ option.label }}</div>
                              <div class="text-xs opacity-60">
                                {{ option.dateRangeType }}
                                @if (option.isDefault) {
                                  (Default)
                                }
                              </div>
                            </div>
                          </div>
                          <div class="flex gap-2">
                            <app-button
                              text="Edit"
                              icon="edit"
                              classes="btn-ghost btn-xs"
                              (click)="openEditDateOptionDialog(option)" />
                          </div>

                          <div
                            class="drag-placeholder rounded-lg bg-base-200/50"
                            *cdkDragPlaceholder></div>
                        </div>
                      }
                      @if (sectionDateOptions().length === 0) {
                        <div
                          class="rounded-lg border border-dashed border-base-300 p-8 text-center">
                          <div class="text-sm opacity-60">
                            No section-specific date options defined.
                          </div>
                          <div class="text-xs opacity-40">
                            The dashboard-level options will be used.
                          </div>
                        </div>
                      }
                    </div>
                  } @else {
                    <div class="rounded-lg border border-dashed border-base-300 p-6 text-center">
                      <div class="text-sm opacity-60">
                        Save the section before adding section-specific date options.
                      </div>
                    </div>
                  }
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
    <app-date-option-form
      [isOpen]="isDateOptionDialogOpen()"
      [isEditing]="isEditingDateOption()"
      [option]="currentDateOption()"
      (save)="saveDateOption($event)"
      (delete)="deleteDateOption($event.id); closeDateOptionDialog()"
      (closeDialog)="closeDateOptionDialog()" />
  `,
})
export class SectionFormComponent {
  private readonly fb = inject(NonNullableFormBuilder);

  readonly isOpen = input<boolean>(false);
  /** Indicates whether the form is editing an existing section or creating a new one. */
  readonly isEditing = input<boolean>(false);
  /** Section being edited; null when creating a new section. */
  readonly section = input<SectionViewModel | null>(null);
  /** Maximum number of columns available in the dashboard layout grid. */
  readonly dashboardColumnCount = input<number>(2);

  /** Emitted when the user saves the section form. */
  readonly save = output<SectionFormValue>();
  /** Emitted when the current section is deleted. */
  readonly delete = output<SectionViewModel>();
  /** Emitted when the section dialog should close. */
  readonly closeDialog = output<void>();

  protected readonly backgroundColorOptions = BACKGROUND_COLOR_OPTIONS;
  protected readonly metricColorOptions = METRIC_COLOR_OPTIONS;
  protected readonly borderColorOptions = BORDER_COLOR_OPTIONS;

  protected readonly activeTab = signal<'settings' | 'styling' | 'date-options'>('settings');
  protected readonly previewIsDark = signal(false);

  private readonly dataDashboardService = inject(DataDashboardService);
  protected readonly sectionDateOptions = signal<DateOptionViewModel[]>([]);
  protected readonly isDateOptionDialogOpen = signal(false);
  protected readonly isEditingDateOption = signal(false);
  protected readonly currentDateOption = signal<DateOptionViewModel | null>(null);

  protected readonly sectionForm = this.fb.group<SectionFormModel>({
    title: this.fb.control(''),
    content: this.fb.control({ type: 'doc', content: [] } as JSONContent),
    columnCount: this.fb.control(2),
    columnSpan: this.fb.control(1),
    columnOffset: this.fb.control(0),
    isCollapsible: this.fb.control(false),
    isCollapsedByDefault: this.fb.control(false),
    constrainDateOptionsToDashboardRange: this.fb.control(false),
    backgroundColor: this.fb.control('bg-base-100'),
    textColor: this.fb.control('text-base-content'),
    borderStyle: this.fb.control('solid'),
    borderColor: this.fb.control('border-base-content'),
    showBorder: this.fb.control(true),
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

  protected readonly contentValue = toSignal(this.sectionForm.controls.content.valueChanges, {
    initialValue: this.sectionForm.controls.content.value,
  });
  protected readonly toolbarConfig = DASHBOARD_RICH_TEXT_TOOLBAR_CONFIG;

  constructor() {
    effect(() => {
      if (!this.isOpen()) return;

      const section = this.section();
      if (this.isEditing() && section) {
        this.sectionForm.patchValue({
          title: section.title || '',
          content: this.parseContent(section.content || ''),
          columnCount: section.columnCount || 2,
          columnSpan: section.columnSpan || 1,
          columnOffset: section.columnOffset || 0,
          isCollapsible: section.isCollapsible,
          isCollapsedByDefault: section.isCollapsedByDefault,
          constrainDateOptionsToDashboardRange: section.constrainDateOptionsToDashboardRange,
          backgroundColor: section.backgroundColor || 'bg-base-100',
          textColor: section.textColor || 'text-base-content',
          borderStyle: section.borderStyle || 'solid',
          borderColor: section.borderColor || 'border-base-content',
          showBorder: section.showBorder !== false,
          padding: section.padding || 'p-4',
          isActive: section.isActive,
        });
        this.loadDateOptions(section.id);
      } else {
        this.sectionForm.reset({
          title: '',
          content: { type: 'doc', content: [] },
          columnCount: 2,
          columnSpan: 1,
          columnOffset: 0,
          isCollapsible: false,
          isCollapsedByDefault: false,
          constrainDateOptionsToDashboardRange: false,
          backgroundColor: 'bg-base-100',
          textColor: 'text-base-content',
          borderStyle: 'solid',
          borderColor: 'border-base-content',
          showBorder: true,
          padding: 'p-4',
          isActive: true,
        });
        this.sectionDateOptions.set([]);
      }
    });
  }

  private loadDateOptions(sectionId: number): void {
    this.dataDashboardService.getDateOptionsBySection(sectionId).subscribe({
      next: (options: DateOptionViewModel[]) => this.sectionDateOptions.set(options || []),
      error: (error: unknown) => console.error('Failed to load section date options', error),
    });
  }

  protected openAddDateOptionDialog(): void {
    this.isEditingDateOption.set(false);
    this.currentDateOption.set(null);
    this.isDateOptionDialogOpen.set(true);
  }

  protected openEditDateOptionDialog(option: DateOptionViewModel): void {
    this.isEditingDateOption.set(true);
    this.currentDateOption.set(option);
    this.isDateOptionDialogOpen.set(true);
  }

  protected closeDateOptionDialog(): void {
    this.isDateOptionDialogOpen.set(false);
    this.currentDateOption.set(null);
  }

  protected saveDateOption(value: DateOptionFormValue | DateOptionFormValue[]): void {
    const section = this.section();
    if (!section) return;

    const current = this.currentDateOption();
    const values = Array.isArray(value) ? value : [value];

    if (this.isEditingDateOption() && current) {
      const formValue = values[0];
      const bindingModel = {
        dashboardId: section.dashboardId,
        sectionId: section.id,
        label: formValue.label,
        dateRangeType: formValue.dateRangeType,
        relativeCode: formValue.relativeCode,
        year: formValue.year,
        month: formValue.month,
        quarter: formValue.quarter,
        customStartDate: formValue.customStartDate,
        customEndDate: formValue.customEndDate,
        displayOrder: current.displayOrder,
        isDefault: formValue.isDefault,
      };

      this.dataDashboardService.updateDateOption(current.id, bindingModel).subscribe({
        next: () => {
          this.loadDateOptions(section.id);
          this.closeDateOptionDialog();
        },
        error: (error: unknown) => console.error('Failed to update date option', error),
      });
    } else {
      const baseDisplayOrder =
        Math.max(0, ...this.sectionDateOptions().map((o) => o.displayOrder), -1) + 1;
      const requests = values.map((val, index) => {
        const bindingModel = {
          dashboardId: section.dashboardId,
          sectionId: section.id,
          label: val.label,
          dateRangeType: val.dateRangeType,
          relativeCode: val.relativeCode,
          year: val.year,
          month: val.month,
          quarter: val.quarter,
          customStartDate: val.customStartDate,
          customEndDate: val.customEndDate,
          displayOrder: baseDisplayOrder + index,
          isDefault: val.isDefault,
        };
        return this.dataDashboardService.addDateOption(bindingModel);
      });

      forkJoin(requests).subscribe({
        next: () => {
          this.loadDateOptions(section.id);
          this.closeDateOptionDialog();
        },
        error: (error: unknown) => console.error('Failed to create date option(s)', error),
      });
    }
  }

  protected onDrop(event: CdkDragDrop<DateOptionViewModel[]>): void {
    const section = this.section();
    if (!section) return;

    const options = [...this.sectionDateOptions()];
    moveItemInArray(options, event.previousIndex, event.currentIndex);

    const updateRequests = options.map((option, index) => {
      const bindingModel = {
        dashboardId: option.dashboardId,
        sectionId: option.sectionId,
        label: option.label,
        dateRangeType: option.dateRangeType,
        relativeCode: option.relativeCode,
        year: option.year,
        month: option.month,
        quarter: option.quarter,
        customStartDate: option.customStartDate,
        customEndDate: option.customEndDate,
        displayOrder: index,
        isDefault: option.isDefault,
      };
      return this.dataDashboardService.updateDateOption(option.id, bindingModel);
    });

    import('rxjs').then(({ forkJoin }) => {
      forkJoin(updateRequests).subscribe({
        next: () => {
          this.sectionDateOptions.set(options.map((o, i) => ({ ...o, displayOrder: i })));
        },
        error: (error) => console.error('Failed to update date option order', error),
      });
    });
  }

  protected deleteDateOption(id: number): void {
    if (!confirm('Are you sure you want to delete this date option?')) {
      return;
    }

    this.dataDashboardService.removeDateOption(id).subscribe({
      next: () => {
        const section = this.section();
        if (section) this.loadDateOptions(section.id);
      },
      error: (error: unknown) => console.error('Failed to delete date option', error),
    });
  }

  protected readonly titleControl = () => this.sectionForm.controls.title;
  protected readonly contentControl = () => this.sectionForm.controls.content;
  protected readonly showBorderControl = () => this.sectionForm.controls.showBorder;

  protected togglePreviewTheme(): void {
    this.previewIsDark.update((v) => !v);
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

  protected onPaddingSelected(value: string): void {
    this.sectionForm.controls.padding.patchValue(value);
  }

  protected onSubmit(): void {
    if (this.sectionForm.invalid) return;

    const rawValue = this.sectionForm.getRawValue();
    const contentText =
      typeof rawValue.content === 'string' ? rawValue.content : JSON.stringify(rawValue.content);

    const emitValue: SectionFormValue = {
      ...rawValue,
      content: contentText,
      description: null,
    };

    this.save.emit(emitValue);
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
