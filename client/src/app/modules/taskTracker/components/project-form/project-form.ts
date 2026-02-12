import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { startWith } from 'rxjs';
import { TaskTrackerStore } from '../../services/store';
import { Project } from '../../viewmodels/task';

@Component({
  selector: 'app-project-form',
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <form [formGroup]="projectForm" (ngSubmit)="onSubmit()" class="space-y-6">
      <div class="form-control">
        <label class="label" for="projectName">
          <span class="label-text font-semibold">Project Name</span>
        </label>
        <input
          #nameInput
          id="projectName"
          type="text"
          formControlName="name"
          placeholder="Team or Project Name"
          class="input-bordered input w-full focus:input-primary"
          [class.input-error]="
            projectForm.get('name')?.invalid && projectForm.get('name')?.touched
          " />
        @if (projectForm.get('name')?.invalid && projectForm.get('name')?.touched) {
          <span class="label mt-1">
            <span class="label-text-alt text-error">Name is required</span>
          </span>
        }
      </div>

      <div class="form-control">
        <label class="label-text mb-2 block font-semibold" for="projectDescription">
          Description
        </label>
        <textarea
          id="projectDescription"
          formControlName="description"
          placeholder="What is this project about?"
          class="textarea-bordered textarea h-24 w-full focus:textarea-primary"></textarea>
      </div>

      @if (!project()) {
        <div class="form-control">
          <label class="label" for="templateSelect">
            <span class="label-text font-semibold">Start from Template (Optional)</span>
          </label>
          <select
            id="templateSelect"
            class="select-bordered select w-full"
            formControlName="templateId">
            <option [value]="null">No Template (Blank Project)</option>
            @for (template of templates(); track template.id) {
              <option [value]="template.id">{{ template.name }}</option>
            }
          </select>
          <p class="mt-1 px-1 text-xs text-base-content/50">
            Choosing a template will seed your project with custom fields, tags, and tasks.
          </p>
        </div>
      }

      <div class="mt-8 flex items-center justify-between border-t border-base-300 pt-6">
        <div>
          @if (project()) {
            <div class="flex gap-2">
              <button type="button" class="btn btn-outline btn-sm btn-error" (click)="onDelete()">
                Delete Project
              </button>
            </div>
          }
        </div>
        <div class="flex gap-3">
          <button type="button" class="btn btn-ghost" (click)="cancelled.emit()">Cancel</button>
          <button
            type="submit"
            class="btn px-8 btn-primary"
            [disabled]="projectForm.invalid || isSubmitting() || !hasChanges()">
            @if (isSubmitting()) {
              <span class="loading loading-xs loading-spinner"></span>
            }
            {{ project() ? 'Update Project' : 'Create Project' }}
          </button>
        </div>
      </div>
    </form>
  `,
  host: {
    class: 'block',
    '(keydown.control.enter)': 'onSubmit()',
    '(keydown.meta.enter)': 'onSubmit()',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectForm {
  private readonly fb = inject(FormBuilder);

  /** Existing project to edit */
  readonly project = input<Project | null>(null);

  /** Emitted when the form is submitted */
  readonly submitted = output<Partial<Project>>();

  /** Emitted when the form is cancelled */
  readonly cancelled = output<void>();

  /** Emitted when the project is deleted */
  readonly deleted = output<void>();

  protected readonly store = inject(TaskTrackerStore);
  protected readonly templates = this.store.templates;

  protected readonly nameInput = viewChild<ElementRef<HTMLInputElement>>('nameInput');

  protected readonly projectForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    description: ['', [Validators.maxLength(500)]],
    templateId: [null as number | null],
  });

  protected readonly isSubmitting = signal(false);

  protected readonly formValue = toSignal(
    this.projectForm.valueChanges.pipe(startWith(this.projectForm.value)),
  );

  protected readonly hasChanges = computed(() => {
    const project = this.project();
    if (!project) return true;

    const currentForm = this.formValue();
    if (!currentForm) return false;

    const nameChanged = currentForm.name !== project.name;
    const descChanged = (currentForm.description || '') !== (project.description || '');

    return nameChanged || descChanged;
  });

  constructor() {
    effect(() => {
      const p = this.project();
      if (p) {
        this.projectForm.patchValue({
          name: p.name,
          description: p.description,
        });
      } else {
        this.projectForm.reset();
      }

      // Small delay to ensure the modal animation hasn't interfered with focus
      setTimeout(() => {
        this.nameInput()?.nativeElement.focus();
      }, 50);
    });
  }

  protected onSubmit() {
    if (this.projectForm.invalid) return;

    this.isSubmitting.set(true);
    this.submitted.emit(this.projectForm.value as Partial<Project>);
  }

  protected onDelete() {
    this.deleted.emit();
  }
}
