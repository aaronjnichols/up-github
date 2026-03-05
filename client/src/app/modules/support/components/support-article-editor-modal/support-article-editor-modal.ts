import { ChangeDetectionStrategy, Component, computed, effect, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { type JSONContent } from '@tiptap/core';
import { Button } from 'app/components/button/button';
import { InputText } from 'app/components/input-text/input-text';
import { Modal } from 'app/components/modal/modal';
import { RichTextEditor } from 'app/components/rich-text-editor/rich-text-editor';
import { TextArea } from 'app/components/textarea/textarea';
import { SupportArticleDetailDto, SupportArticleStatus } from '../../models/support-article.model';

type ArticleEditorForm = {
  title: FormControl<string>;
  summary: FormControl<string>;
  description: FormControl<string>;
  contentJson: FormControl<JSONContent | null>;
  status: FormControl<SupportArticleStatus>;
};

export type SupportArticleEditorMode = 'create' | 'edit';

export type SupportArticleEditorDefaults = {
  title?: string;
  summary?: string;
  description?: string;
  contentJson?: string | JSONContent | null;
  status?: SupportArticleStatus;
};

export type SupportArticleEditorSubmitRequest = {
  title: string;
  summary: string;
  description?: string;
  contentJson: string;
  status: SupportArticleStatus;
};

@Component({
  selector: 'app-support-article-editor-modal',
  imports: [Button, InputText, Modal, ReactiveFormsModule, RichTextEditor, TextArea],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-modal [visible]="visible()" (closed)="closeModal()" width="ExtraLarge">
      <div class="space-y-6">
        <div>
          <h2 class="text-xl font-bold">{{ modalTitle() }}</h2>
          @if (description()) {
            <p class="mt-1 text-sm text-base-content/70">{{ description() }}</p>
          }
        </div>
        <form [formGroup]="articleForm" class="space-y-4">
          <app-input-text
            label="Title"
            formControlName="title"
            [required]="true"
            placeholder="Enter article title" />
          <app-textarea
            label="Summary"
            formControlName="summary"
            [required]="true"
            placeholder="Brief description of the article"
            rows="3" />
          @if (showDescription()) {
            <app-input-text
              [label]="descriptionLabel()"
              formControlName="description"
              [required]="true"
              placeholder="Brief description for this error mapping" />
          }
          <div class="space-y-2">
            <span class="text-sm font-medium">Content *</span>
            <app-rich-text-editor
              formControlName="contentJson"
              placeholder="Write your article content here..."
              [minHeight]="300" />
          </div>
          @if (isEditMode()) {
            <div class="form-control">
              <label class="label" for="article-status">
                <span class="label-text">Status</span>
              </label>
              <select
                id="article-status"
                class="select-bordered select w-full"
                formControlName="status">
                @for (option of statusOptions; track option.value) {
                  <option [ngValue]="option.value">{{ option.label }}</option>
                }
              </select>
            </div>
          }
        </form>
        @if (errorMessage()) {
          <p class="text-sm text-error">{{ errorMessage() }}</p>
        }
        <div class="flex justify-end gap-2">
          <app-button text="Cancel" color="Ghost" (click)="closeModal()" />
          <app-button
            [text]="submitButtonText()"
            color="Primary"
            [disabled]="articleForm.invalid || loading()"
            [loading]="loading()"
            (click)="save()" />
        </div>
      </div>
    </app-modal>
  `,
})
export class SupportArticleEditorModal {
  readonly visible = input(false);
  readonly mode = input<SupportArticleEditorMode>('create');
  readonly article = input<SupportArticleDetailDto | null>(null);
  readonly defaults = input<SupportArticleEditorDefaults | null>(null);
  readonly description = input('');
  readonly submitText = input<string | null>(null);
  readonly showDescription = input(false);
  readonly descriptionLabel = input('Description');
  readonly loading = input(false);
  readonly errorMessage = input<string | null>(null);

  readonly closed = output<void>();
  readonly submitted = output<SupportArticleEditorSubmitRequest>();

  protected readonly articleForm = new FormGroup<ArticleEditorForm>({
    title: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(200)],
    }),
    summary: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(500)],
    }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(200)],
    }),
    contentJson: new FormControl<JSONContent | null>(null, { validators: [Validators.required] }),
    status: new FormControl(SupportArticleStatus.Published, { nonNullable: true }),
  });
  protected readonly statusOptions = [
    { value: SupportArticleStatus.Published, label: 'Published' },
    { value: SupportArticleStatus.Archived, label: 'Archived' },
  ];
  protected readonly isEditMode = computed(() => this.mode() === 'edit');
  protected readonly modalTitle = computed(() =>
    this.isEditMode() ? 'Edit Article' : 'Create Article',
  );
  protected readonly submitButtonText = computed(
    () => this.submitText() ?? (this.isEditMode() ? 'Update Article' : 'Create Article'),
  );

  constructor() {
    effect(() => {
      const descriptionControl = this.articleForm.controls.description;
      if (this.showDescription()) {
        descriptionControl.setValidators([Validators.required, Validators.maxLength(200)]);
      } else {
        descriptionControl.setValidators([Validators.maxLength(200)]);
      }
      descriptionControl.updateValueAndValidity({ emitEvent: false });
    });

    effect(() => {
      if (!this.visible()) {
        return;
      }
      const defaults = this.defaults();

      if (this.isEditMode() && this.article()) {
        const article = this.article()!;
        this.articleForm.reset({
          title: article.title,
          summary: article.summary,
          description: defaults?.description ?? '',
          contentJson: this.toEditorContent(article.contentJson),
          status: article.status,
        });
        return;
      }

      this.articleForm.reset({
        title: defaults?.title ?? '',
        summary: defaults?.summary ?? '',
        description: defaults?.description ?? '',
        contentJson: this.toEditorContent(defaults?.contentJson),
        status: defaults?.status ?? SupportArticleStatus.Published,
      });
    });
  }

  protected closeModal(): void {
    this.closed.emit();
  }

  protected save(): void {
    if (this.articleForm.invalid) {
      this.articleForm.markAllAsTouched();
      return;
    }

    this.submitted.emit({
      title: this.articleForm.controls.title.value,
      summary: this.articleForm.controls.summary.value,
      description: this.showDescription()
        ? this.articleForm.controls.description.value.trim()
        : undefined,
      contentJson: this.toRequestContentJson(this.articleForm.controls.contentJson.value),
      status: this.articleForm.controls.status.value,
    });
  }

  private toEditorContent(content: string | JSONContent | null | undefined): JSONContent | null {
    if (!content) {
      return null;
    }

    if (typeof content === 'string') {
      try {
        return JSON.parse(content) as JSONContent;
      } catch {
        return null;
      }
    }

    return content;
  }

  private toRequestContentJson(content: JSONContent | null): string {
    return JSON.stringify(content ?? { type: 'doc', content: [] });
  }
}
