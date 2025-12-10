import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { OfficeService } from 'app/modules/projectFolderCreator/services/office.service';
import {
  CreateOfficeRequest,
  OfficeDetailViewModel,
  UpdateOfficeRequest,
} from 'app/modules/projectFolderCreator/viewmodels/office.view-model';

@Component({
  selector: 'app-office-form',
  imports: [Button, ReactiveFormsModule],
  template: `
    <form class="space-y-4" [formGroup]="form" (ngSubmit)="submit()">
      <div class="flex flex-col gap-2">
        <label class="label" for="office-name"><span>Office Name</span></label>
        <input
          id="office-name"
          class="input input-bordered"
          type="text"
          [formControl]="form.controls.name"
        />
        @if (
          form.controls.name.invalid && (form.controls.name.dirty || form.controls.name.touched)
        ) {
          <span class="text-error text-sm">Name is required</span>
        }
      </div>

      <div class="flex gap-2 justify-end">
        <app-button text="Cancel" color="Secondary" classes="btn-sm" (click)="cancelled.emit()" />
        <app-button
          type="submit"
          [text]="submitText()"
          color="Primary"
          classes="btn-sm"
          [disabled]="form.invalid || isSubmitting()"
        />
      </div>

      @if (errorMessage()) {
        <p class="text-error text-sm">{{ errorMessage() }}</p>
      }
    </form>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class OfficeFormComponent {
  private readonly fb = inject(FormBuilder);
  private readonly officeService = inject(OfficeService);

  /** Office to edit. If null, creates a new office. */
  readonly office = input<OfficeDetailViewModel | null>(null);

  /** Emitted on successful create or update with the resulting view model. */
  readonly success = output<OfficeDetailViewModel>();
  /** Emitted when user cancels the form. */
  readonly cancelled = output<void>();

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
  });
  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly submitText = signal('Save');

  constructor() {
    effect(() => {
      const o = this.office();
      if (o) {
        this.form.patchValue({ name: o.name ?? '' });
        this.submitText.set('Update');
      } else {
        this.form.reset({ name: '' });
        this.submitText.set('Create');
      }
    });
  }

  protected submit(): void {
    if (this.form.invalid || this.isSubmitting()) return;
    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const payloadName = this.form.value.name ?? '';

    const current = this.office();
    if (!current) {
      const request: CreateOfficeRequest = {
        name: payloadName,
      };
      this.officeService.create(request).subscribe({
        next: (created) => {
          this.officeService.getById(created.id).subscribe({
            next: (detail) => {
              this.success.emit(detail);
              this.isSubmitting.set(false);
            },
            error: () => {
              this.errorMessage.set('Failed to load created office');
              this.isSubmitting.set(false);
            },
          });
        },
        error: () => {
          this.errorMessage.set('Failed to create office');
          this.isSubmitting.set(false);
        },
      });
    } else {
      const request: UpdateOfficeRequest = {
        name: payloadName,
      };
      this.officeService.update(current.id, request).subscribe({
        next: (updated) => {
          this.officeService.getById(updated.id).subscribe({
            next: (detail) => {
              this.success.emit(detail);
              this.isSubmitting.set(false);
            },
            error: () => {
              this.errorMessage.set('Failed to load updated office');
              this.isSubmitting.set(false);
            },
          });
        },
        error: () => {
          this.errorMessage.set('Failed to update office');
          this.isSubmitting.set(false);
        },
      });
    }
  }
}
