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
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { InputText } from 'app/components/input-text/input-text';
import { TextArea } from 'app/components/textarea/textarea';
import { startWith } from 'rxjs';
import { TaskTrackerStore } from '../../services/store';
import { Project } from '../../viewmodels/task';

@Component({
  selector: 'app-project-form',
  imports: [Button, CommonModule, InputText, ReactiveFormsModule, TextArea],
  template: `
    <form [formGroup]="projectForm" (ngSubmit)="onSubmit()" class="space-y-6">
      <app-input-text
        #nameInput
        formControlName="name"
        label="Project Name"
        placeholder="Enter project name..."
        [required]="true"
        [formControl]="$any(projectForm.get('name'))"
        inputClasses="text-lg font-bold" />

      <app-textarea
        formControlName="description"
        label="Description"
        placeholder="What is this project about?"
        [formControl]="$any(projectForm.get('description'))" />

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
              <app-button
                color="Error"
                size="Small"
                text="Delete Project"
                classes="btn-outline"
                (click)="onDelete()" />
            </div>
          }
        </div>
        <div class="flex gap-3">
          <app-button color="Ghost" text="Cancel" (click)="cancelled.emit()" />
          <app-button
            type="submit"
            text="{{ project() ? 'Update Project' : 'Create Project' }}"
            classes="px-8"
            [disabled]="projectForm.invalid || isSubmitting() || !hasChanges()"
            [loading]="isSubmitting()" />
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

  readonly project = input<Project | null>(null);

  readonly submitted = output<Partial<Project>>();
  readonly cancelled = output<void>();
  readonly deleted = output<void>();

  protected readonly store = inject(TaskTrackerStore);
  protected readonly templates = this.store.templates;
  protected readonly nameInput = viewChild<InputText>('nameInput');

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

      setTimeout(() => {
        const input = this.nameInput();
        if (input) {
          const el = document.getElementById(input.inputId());
          el?.focus();
        }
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
