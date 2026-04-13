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
import { FormBuilder, FormControlStatus, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { TextArea } from 'app/components/textarea/textarea';
import { map, startWith } from 'rxjs';
import { TaskTrackerStore } from '../../services/store';
import { Project } from '../../viewmodels/task';

@Component({
  selector: 'app-project-form',
  imports: [Button, CommonModule, Icon, InputText, ReactiveFormsModule, TextArea],
  template: `
    <form
      [formGroup]="projectForm"
      (ngSubmit)="onSubmit()"
      class="relative overflow-hidden rounded-2xl [box-shadow:0_20px_60px_-44px_oklch(var(--p)/0.9),0_1px_0_oklch(var(--bc)/0.1)_inset] [background:linear-gradient(150deg,oklch(var(--b2)/0.82),oklch(var(--b1)/0.96)_48%),linear-gradient(0deg,oklch(var(--b1)/0.95),oklch(var(--b1)/0.95))] sm:rounded-[1.25rem] sm:p-6">
      <div class="relative z-10 space-y-5 sm:space-y-6">
        @if (!project()) {
          <div class="grid gap-4 lg:grid-cols-[minmax(0,1.45fr)_minmax(0,1fr)] lg:items-start">
            <section
              class="rounded-2xl border border-base-content/12 p-4 [box-shadow:0_14px_35px_-30px_oklch(0_0_0/0.95),0_1px_0_oklch(var(--bc)/0.08)_inset] [background:linear-gradient(115deg,oklch(var(--b1)/0.85),oklch(var(--b1)/0.55)),linear-gradient(0deg,oklch(var(--b1)/0.6),oklch(var(--b1)/0.6))] sm:p-5">
              <div class="mb-4">
                <p
                  class="flex items-center gap-2 text-xs font-semibold tracking-wide text-base-content/60 uppercase">
                  <app-icon iconCode="edit_square" [size]="16" class="text-primary/78" />
                  Core Details
                </p>
              </div>
              <div class="grid gap-4">
                <app-input-text
                  #nameInput
                  formControlName="name"
                  label="Project Name"
                  placeholder="Name your project"
                  [required]="true"
                  [formControl]="$any(projectForm.get('name'))"
                  inputClasses="text-lg" />
                <app-textarea
                  formControlName="description"
                  label="Description"
                  placeholder="What are you building and why does it matter?"
                  [formControl]="$any(projectForm.get('description'))" />
              </div>
            </section>

            <div class="grid gap-4">
              <section
                class="rounded-2xl border border-base-content/12 p-4 [box-shadow:0_14px_35px_-30px_oklch(0_0_0/0.95),0_1px_0_oklch(var(--bc)/0.08)_inset] [background:linear-gradient(115deg,oklch(var(--b1)/0.85),oklch(var(--b1)/0.55)),linear-gradient(0deg,oklch(var(--b1)/0.6),oklch(var(--b1)/0.6))] sm:p-5">
                <div class="mb-3">
                  <p
                    class="flex items-center gap-2 text-xs font-semibold tracking-wide text-base-content/60 uppercase">
                    <app-icon iconCode="lan" [size]="16" class="text-primary/78" />
                    Workflow
                  </p>
                </div>
                <div class="grid gap-3">
                  <label
                    class="group flex cursor-pointer items-center justify-between gap-4 rounded-xl border border-base-content/12 px-4 py-3 transition-all [background:linear-gradient(145deg,oklch(var(--b2)/0.9),oklch(var(--b1)/0.55))] hover:border-primary/45 hover:bg-primary/8">
                    <div class="space-y-1">
                      <p class="text-sm font-bold tracking-tight text-base-content/80">
                        Enable Sub-tasks
                      </p>
                      <p class="text-xs leading-relaxed font-medium text-base-content/56">
                        Break large work into smaller, trackable deliverables
                      </p>
                    </div>
                    <input
                      type="checkbox"
                      formControlName="subTasksEnabled"
                      class="checkbox checkbox-lg checkbox-primary" />
                  </label>
                  <label
                    class="group flex items-center justify-between gap-4 rounded-xl border border-base-content/12 px-4 py-3 transition-all [background:linear-gradient(145deg,oklch(var(--b2)/0.9),oklch(var(--b1)/0.55))] hover:border-primary/45 hover:bg-primary/8"
                    [class.cursor-not-allowed]="isSubTaskAssigneeOverridesDisabled()"
                    [class.cursor-pointer]="!isSubTaskAssigneeOverridesDisabled()"
                    [class.opacity-60]="isSubTaskAssigneeOverridesDisabled()">
                    <div class="space-y-1">
                      <p class="text-sm font-bold tracking-tight text-base-content/80">
                        Allow Sub-task Assignee Overrides
                      </p>
                      <p class="text-xs leading-relaxed font-medium text-base-content/56">
                        When off, sub-tasks inherit assignees from the parent task
                      </p>
                    </div>
                    <input
                      type="checkbox"
                      formControlName="subTaskAssigneesEnabled"
                      class="checkbox checkbox-lg checkbox-primary" />
                  </label>
                </div>
              </section>

              <section
                class="rounded-2xl border border-base-content/12 p-4 [box-shadow:0_14px_35px_-30px_oklch(0_0_0/0.95),0_1px_0_oklch(var(--bc)/0.08)_inset] [background:linear-gradient(115deg,oklch(var(--b1)/0.85),oklch(var(--b1)/0.55)),linear-gradient(0deg,oklch(var(--b1)/0.6),oklch(var(--b1)/0.6))] sm:p-5">
                <div class="space-y-3">
                  <div>
                    <p
                      class="flex items-center gap-2 text-xs font-semibold tracking-wide text-base-content/60 uppercase">
                      <app-icon iconCode="rocket_launch" [size]="16" class="text-primary/78" />
                      Optional Accelerator
                    </p>
                    <p class="mt-2 text-sm font-bold tracking-tight text-base-content/82">
                      Start from Template
                    </p>
                  </div>
                  <select
                    id="templateSelect"
                    class="select-bordered select h-11 w-full rounded-xl border-base-content/20 bg-base-100/82 font-semibold focus:border-primary/65 focus:outline-none"
                    formControlName="templateId">
                    <option [ngValue]="null">No Template (Blank Project)</option>
                    @for (template of templates(); track template.id) {
                      <option [ngValue]="template.id">{{ template.name }}</option>
                    }
                  </select>
                  <p class="px-1 text-xs text-base-content/54">
                    Templates pre-load task structure, fields, and tags.
                  </p>
                </div>
              </section>
            </div>
          </div>
        } @else {
          <section
            class="rounded-2xl border border-base-content/12 p-4 [box-shadow:0_14px_35px_-30px_oklch(0_0_0/0.95),0_1px_0_oklch(var(--bc)/0.08)_inset] [background:linear-gradient(115deg,oklch(var(--b1)/0.85),oklch(var(--b1)/0.55)),linear-gradient(0deg,oklch(var(--b1)/0.6),oklch(var(--b1)/0.6))] sm:p-5">
            <div class="mb-4">
              <p
                class="flex items-center gap-2 text-xs font-semibold tracking-wide text-base-content/60 uppercase">
                <app-icon iconCode="edit_square" [size]="16" class="text-primary/78" />
                Core Details
              </p>
            </div>
            <div class="grid gap-4">
              <app-input-text
                #nameInput
                formControlName="name"
                label="Project Name"
                placeholder="Name your project"
                [required]="true"
                [formControl]="$any(projectForm.get('name'))"
                inputClasses="text-lg" />
              <app-textarea
                formControlName="description"
                label="Description"
                placeholder="What are you building and why does it matter?"
                [formControl]="$any(projectForm.get('description'))" />
            </div>
          </section>

          <section
            class="rounded-2xl border border-base-content/12 p-4 [box-shadow:0_14px_35px_-30px_oklch(0_0_0/0.95),0_1px_0_oklch(var(--bc)/0.08)_inset] [background:linear-gradient(115deg,oklch(var(--b1)/0.85),oklch(var(--b1)/0.55)),linear-gradient(0deg,oklch(var(--b1)/0.6),oklch(var(--b1)/0.6))] sm:p-5">
            <div class="mb-3">
              <p
                class="flex items-center gap-2 text-xs font-semibold tracking-wide text-base-content/60 uppercase">
                <app-icon iconCode="lan" [size]="16" class="text-primary/78" />
                Workflow
              </p>
            </div>
            <div class="grid gap-3">
              <label
                class="group flex cursor-pointer items-center justify-between gap-4 rounded-xl border border-base-content/12 px-4 py-3 transition-all [background:linear-gradient(145deg,oklch(var(--b2)/0.9),oklch(var(--b1)/0.55))] hover:border-primary/45 hover:bg-primary/8">
                <div class="space-y-1">
                  <p class="text-sm font-bold tracking-tight text-base-content/84">
                    Enable Sub-tasks
                  </p>
                  <p class="text-xs leading-relaxed font-medium text-base-content/56">
                    Break large work into smaller, trackable deliverables
                  </p>
                </div>
                <input
                  type="checkbox"
                  formControlName="subTasksEnabled"
                  class="checkbox checkbox-lg checkbox-primary" />
              </label>
              <label
                class="group flex items-center justify-between gap-4 rounded-xl border border-base-content/12 px-4 py-3 transition-all [background:linear-gradient(145deg,oklch(var(--b2)/0.9),oklch(var(--b1)/0.55))] hover:border-primary/45 hover:bg-primary/8"
                [class.cursor-not-allowed]="isSubTaskAssigneeOverridesDisabled()"
                [class.cursor-pointer]="!isSubTaskAssigneeOverridesDisabled()"
                [class.opacity-60]="isSubTaskAssigneeOverridesDisabled()">
                <div class="space-y-1">
                  <p class="text-sm font-bold tracking-tight text-base-content/84">
                    Allow Sub-task Assignee Overrides
                  </p>
                  <p class="text-xs leading-relaxed font-medium text-base-content/56">
                    When off, sub-tasks inherit assignees from the parent task
                  </p>
                </div>
                <input
                  type="checkbox"
                  formControlName="subTaskAssigneesEnabled"
                  class="checkbox checkbox-lg checkbox-primary" />
              </label>
            </div>
          </section>
        }

        @if (showManagementActions() && project()) {
          <div>
            <div class="flex flex-wrap items-center gap-3">
              @if (canArchiveProject()) {
                <app-button
                  color="Ghost"
                  size="Small"
                  text="Archive Project"
                  classes="text-base-content/60 hover:bg-warning/10 hover:text-warning"
                  (click)="onArchive()" />
              }
              <app-button
                color="Error"
                size="Small"
                text="Delete Project"
                classes="btn-outline border-error/50 bg-base-100 text-error hover:border-error hover:bg-error/8"
                (click)="onDelete()" />
            </div>
          </div>
        }

        @if (showActions()) {
          <div class="flex justify-end gap-3">
            <app-button
              color="Ghost"
              text="Cancel"
              classes="font-bold"
              (click)="cancelled.emit()" />
            <app-button
              type="submit"
              text="{{ project() ? 'Update Project' : 'Create Project' }}"
              classes="px-8"
              [disabled]="submitDisabled()"
              [loading]="isSubmitting()" />
          </div>
        }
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
  readonly showActions = input(true);
  readonly showManagementActions = input(true);

  readonly submitted = output<Partial<Project>>();
  readonly cancelled = output<void>();
  readonly deleted = output<void>();
  readonly archiveRequested = output<void>();

  protected readonly store = inject(TaskTrackerStore);
  protected readonly templates = this.store.templates;
  protected readonly nameInput = viewChild<InputText>('nameInput');

  protected readonly projectForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    description: ['', [Validators.maxLength(500)]],
    subTasksEnabled: [false],
    subTaskAssigneesEnabled: [true],
    templateId: [null as number | null],
  });
  protected readonly isSubmitting = signal(false);
  protected readonly isEditable = computed(
    () => !this.project() || this.project()?.currentUserRole === 'Admin',
  );
  protected readonly canArchiveProject = computed(
    () => this.project()?.currentUserRole === 'Admin' && !this.project()?.isArchived,
  );
  protected readonly formValue = toSignal(
    this.projectForm.valueChanges.pipe(
      startWith(this.projectForm.getRawValue()),
      map(() => this.projectForm.getRawValue()),
    ),
  );
  protected readonly formStatus = toSignal(
    this.projectForm.statusChanges.pipe(startWith(this.projectForm.status as FormControlStatus)),
    { requireSync: true },
  );
  protected readonly isSubTaskAssigneeOverridesDisabled = computed(
    () => !this.formValue()?.subTasksEnabled,
  );
  private readonly loadedProjectId = signal<number | null>(null);

  protected readonly hasChanges = computed(() => {
    const project = this.project();
    if (!project) return true;

    const currentForm = this.formValue();
    if (!currentForm) return false;

    const nameChanged = currentForm.name !== project.name;
    const descChanged = (currentForm.description || '') !== (project.description || '');
    const subTasksChanged = currentForm.subTasksEnabled !== project.subTasksEnabled;
    const subTaskAssigneesChanged =
      currentForm.subTaskAssigneesEnabled !== project.subTaskAssigneesEnabled;

    return nameChanged || descChanged || subTasksChanged || subTaskAssigneesChanged;
  });
  readonly submitDisabled = computed(
    () =>
      !this.isEditable() ||
      this.formStatus() !== 'VALID' ||
      this.isSubmitting() ||
      !this.hasChanges(),
  );

  constructor() {
    effect(() => {
      const p = this.project();

      if (p) {
        const shouldReinitialize = this.loadedProjectId() !== p.id || !this.projectForm.dirty;

        if (shouldReinitialize) {
          this.projectForm.patchValue({
            name: p.name,
            description: p.description,
            subTasksEnabled: p.subTasksEnabled,
            subTaskAssigneesEnabled: p.subTaskAssigneesEnabled,
          });
          this.projectForm.markAsPristine();
          this.projectForm.markAsUntouched();
        }

        this.loadedProjectId.set(p.id);
      } else {
        this.projectForm.reset({ subTasksEnabled: false, subTaskAssigneesEnabled: true });
        this.projectForm.markAsPristine();
        this.projectForm.markAsUntouched();
        this.loadedProjectId.set(null);
      }

      setTimeout(() => {
        const input = this.nameInput();
        if (input) {
          const activeElement = document.activeElement as HTMLElement | null;
          const isEditableElement =
            activeElement?.tagName === 'INPUT' ||
            activeElement?.tagName === 'TEXTAREA' ||
            activeElement?.isContentEditable;
          if (isEditableElement) {
            return;
          }
          const el = document.getElementById(input.inputId());
          el?.focus();
        }
      }, 50);
    });
    effect(() => {
      const subTasksEnabled = this.formValue()?.subTasksEnabled ?? false;
      const subTaskAssigneesControl = this.projectForm.controls.subTaskAssigneesEnabled;

      if (!this.isEditable()) {
        if (this.projectForm.enabled) {
          this.projectForm.disable({ emitEvent: false });
        }
        return;
      }

      if (this.projectForm.disabled) {
        this.projectForm.enable({ emitEvent: false });
      }

      if (subTasksEnabled && subTaskAssigneesControl.disabled) {
        subTaskAssigneesControl.enable({ emitEvent: false });
      }
      if (!subTasksEnabled && subTaskAssigneesControl.enabled) {
        subTaskAssigneesControl.disable({ emitEvent: false });
      }
    });
  }

  protected onSubmit() {
    if (this.projectForm.invalid || !this.isEditable()) return;

    this.isSubmitting.set(true);
    this.submitted.emit(this.projectForm.getRawValue() as Partial<Project>);
  }
  submit() {
    this.onSubmit();
  }

  protected onDelete() {
    this.deleted.emit();
  }

  protected onArchive() {
    this.archiveRequested.emit();
  }
}
