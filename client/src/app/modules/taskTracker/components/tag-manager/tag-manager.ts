import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Icon } from 'app/components/icon/icon';
import { Tag } from '../../viewmodels/task';
import { TagItem } from '../tag-item/tag-item';

@Component({
  selector: 'app-tag-manager',
  imports: [CommonModule, Icon, ReactiveFormsModule, TagItem],
  template: `
    <div class="space-y-6">
      @if (showForm()) {
        <form [formGroup]="tagForm" (ngSubmit)="onSubmit()" class="space-y-4">
          @if (error() || localError()) {
            <div class="rounded-lg bg-error/10 p-3 text-sm text-error">
              {{ error() || localError() }}
            </div>
          }
          <div class="grid grid-cols-1 gap-4 md:grid-cols-3">
            <div class="form-control md:col-span-2">
              <label class="label" for="tagName">
                <span class="label-text font-semibold">Tag Name</span>
              </label>
              <input
                id="tagName"
                type="text"
                formControlName="name"
                placeholder="Enter tag name..."
                class="input-bordered input w-full focus:input-primary"
                [class.input-error]="
                  tagForm.get('name')?.invalid && tagForm.get('name')?.touched
                " />
              @if (tagForm.get('name')?.invalid && tagForm.get('name')?.touched) {
                <span class="label mt-1">
                  <span class="label-text-alt text-error">Tag name is required</span>
                </span>
              }
            </div>

            <div class="form-control">
              <label class="label" for="tagColor">
                <span class="label-text font-semibold">Color</span>
              </label>
              <div class="flex flex-col gap-3">
                <div class="flex gap-2">
                  <input
                    id="tagColor"
                    type="color"
                    [value]="tagForm.get('color')?.value"
                    (input)="tagForm.get('color')?.setValue($any($event.target).value)"
                    class="input-bordered input h-10 w-12 cursor-pointer p-1" />
                  <input
                    type="text"
                    formControlName="color"
                    placeholder="#6b7280"
                    class="input-bordered input flex-1 focus:input-primary" />
                </div>
                <div class="flex flex-wrap gap-2">
                  @for (color of presetColors; track color.code) {
                    <button
                      type="button"
                      class="h-6 w-6 rounded-full border border-base-300 transition-all hover:scale-110 active:scale-95"
                      [style.background-color]="color.code"
                      [class.ring-2]="tagForm.get('color')?.value === color.code"
                      [class.ring-primary]="tagForm.get('color')?.value === color.code"
                      (click)="tagForm.get('color')?.setValue(color.code)"
                      [title]="color.name">
                      <span class="sr-only">{{ color.name }}</span>
                    </button>
                  }
                </div>
              </div>
            </div>
          </div>

          <div class="flex gap-3">
            <button type="submit" class="btn btn-sm btn-primary" [disabled]="tagForm.invalid">
              @if (editingTag()) {
                <app-icon iconCode="save" />
                Update Tag
              } @else {
                <app-icon iconCode="add" />
                Create Tag
              }
            </button>
            @if (editingTag() || allowCancel()) {
              <button type="button" class="btn btn-ghost btn-sm" (click)="cancelEdit()">
                Cancel
              </button>
            }
          </div>
        </form>

        <div class="divider"></div>
      }

      <div class="space-y-3">
        <div class="flex items-center justify-between">
          <h3 class="text-lg font-semibold">
            {{ projectId() ? 'Project Tags' : 'My Tags' }}
          </h3>
          @if (!showForm()) {
            <button type="button" class="btn gap-2 btn-ghost btn-sm" (click)="showForm.set(true)">
              <app-icon iconCode="add" />
              New Tag
            </button>
          }
        </div>

        @if (tags().length === 0) {
          <div class="py-8 text-center text-base-content/60">
            <p>No tags yet. Create one to get started!</p>
          </div>
        } @else {
          <div class="flex flex-wrap gap-2">
            @for (tag of tags(); track tag.id) {
              <app-tag-item
                [tag]="tag"
                (edit)="editTag($event)"
                (delete)="deleteTag($event.tag, $event.event)" />
            }
          </div>
        }
      </div>
    </div>
  `,
  host: {
    class: 'block',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TagManager {
  private readonly fb = inject(FormBuilder);

  /** List of tags to display and manage */
  readonly tags = input<Tag[]>([]);

  /** Optional project ID for project-specific tags */
  readonly projectId = input<number | undefined>(undefined);

  /** Whether to allow cancelling the create/edit form */
  readonly allowCancel = input<boolean>(false);

  /** External error message to display */
  readonly error = input<string | null>(null);

  /** Emitted when a new tag is created */
  readonly tagCreated = output<Partial<Tag>>();

  /** Emitted when a tag is updated */
  readonly tagUpdated = output<{ id: number; tag: Partial<Tag> }>();

  /** Emitted when a tag is deleted */
  readonly tagDeleted = output<number>();

  /** Emitted when the form values change */
  readonly formChanged = output<void>();

  protected readonly showForm = signal(false);
  protected readonly editingTag = signal<Tag | null>(null);
  protected readonly localError = signal<string | null>(null);

  protected readonly presetColors = [
    { code: '#ae132a', name: 'Atwell Red' },
    { code: '#1c2b39', name: 'Atwell Blue' },
    { code: '#475d76', name: 'Atwell Dark Blue' },
    { code: '#6e80a9', name: 'Atwell Light Blue' },
    { code: '#72808a', name: 'Atwell Gray' },
    { code: '#e1b74c', name: 'Atwell Yellow' },
    { code: '#2563eb', name: 'Primary Blue' },
    { code: '#10b981', name: 'Success Green' },
    { code: '#f59e0b', name: 'Warning Amber' },
    { code: '#ef4444', name: 'Error Red' },
  ];

  protected readonly tagForm = this.fb.group({
    name: ['', Validators.required],
    color: ['#6b7280'],
  });

  constructor() {
    this.tagForm.valueChanges.subscribe((value) => {
      if (value.name && value.name !== value.name.toLowerCase()) {
        this.tagForm.patchValue({ name: value.name.toLowerCase() }, { emitEvent: false });
      }
      this.localError.set(null);
      this.formChanged.emit();
    });
  }

  protected onSubmit() {
    if (this.tagForm.invalid) return;

    const formValue = this.tagForm.value;
    const name = formValue.name!.trim().toLowerCase();

    const isDuplicate = this.tags().some(
      (t) => t.name.toLowerCase() === name.toLowerCase() && t.id !== this.editingTag()?.id,
    );

    if (isDuplicate) {
      this.localError.set(`A tag with the name "${name}" already exists.`);
      return;
    }

    const tagData: Partial<Tag> = {
      name,
      color: formValue.color || '#6b7280',
      projectId: this.projectId(),
    };

    if (this.editingTag()) {
      this.tagUpdated.emit({ id: this.editingTag()!.id, tag: tagData });
    } else {
      this.tagCreated.emit(tagData);
    }

    this.resetForm();
  }

  protected editTag(tag: Tag) {
    this.editingTag.set(tag);
    this.tagForm.patchValue({
      name: tag.name,
      color: tag.color || '#6b7280',
    });
    this.showForm.set(true);
  }

  protected deleteTag(tag: Tag, event: Event) {
    event.stopPropagation();
    if (confirm(`Are you sure you want to delete the tag "${tag.name}"?`)) {
      this.tagDeleted.emit(tag.id);
    }
  }

  protected cancelEdit() {
    this.resetForm();
  }

  private resetForm() {
    this.tagForm.reset({ color: '#6b7280' });
    this.editingTag.set(null);
    if (this.allowCancel()) {
      this.showForm.set(false);
    }
  }
}
