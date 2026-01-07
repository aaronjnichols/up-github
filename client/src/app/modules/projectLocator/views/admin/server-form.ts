import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { InputText } from 'app/components/input-text/input-text';
import {
  ProjectLocatorService,
  ServerViewModel,
} from 'app/modules/projectLocator/services/project-locator.service';

@Component({
  selector: 'app-server-form',
  imports: [Button, ReactiveFormsModule, InputText],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="form" (ngSubmit)="onSubmit()">
      <div class="flex flex-col space-y-2">
        <app-input-text
          id="name"
          name="name"
          label="Server Name"
          placeholder="SERVER01"
          [formControl]="form.controls.name" />
        <app-input-text
          id="description"
          name="description"
          label="Description"
          placeholder="Server description..."
          [formControl]="form.controls.description" />
      </div>
      <div class="divider my-6"></div>
      <div class="flex justify-end gap-3">
        <app-button text="Cancel" color="Neutral" (click)="onCancel()" />
        <app-button
          text="Save"
          color="Primary"
          type="submit"
          [disabled]="form.invalid || isSubmitting()"
          [loading]="isSubmitting()" />
      </div>
      @if (errorMessage()) {
        <div class="mt-4 alert flex justify-between alert-soft alert-error">
          {{ errorMessage() }}
          <app-button
            icon="close"
            text=""
            class="self-start"
            classes="btn-ghost btn-sm btn-circle"
            color="Default"
            (click)="errorMessage.set(null)" />
        </div>
      }
    </form>
  `,
})
export class ServerForm implements OnInit {
  private readonly fb = new FormBuilder();
  private readonly projectLocatorService = inject(ProjectLocatorService);

  readonly server = input.required<ServerViewModel>();

  readonly submitted = output<ServerViewModel>();
  readonly cancelled = output<void>();

  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly form = this.fb.group({
    name: ['', [Validators.required]],
    description: [''],
  });

  ngOnInit(): void {
    const server = this.server();
    this.form.patchValue({
      name: server?.name ?? '',
      description: server?.description ?? '',
    });
  }

  protected onSubmit(): void {
    if (this.form.valid) {
      this.isSubmitting.set(true);
      this.form.disable();
      this.errorMessage.set(null);
      const formValue = this.form.getRawValue();
      const server: ServerViewModel = {
        ...(this.server() ?? {}),
        name: formValue.name ?? '',
        description: formValue.description ?? '',
      } as ServerViewModel;

      if (server.id) {
        this.projectLocatorService.updateServer(server).subscribe({
          next: (savedServer) => {
            this.isSubmitting.set(false);
            this.submitted.emit(savedServer);
          },
          error: (e: unknown) => {
            this.isSubmitting.set(false);
            this.form.enable();
            this.errorMessage.set(this.getErrorMessage(e));
          },
        });
      } else {
        this.projectLocatorService.addServer(server).subscribe({
          next: (savedServer) => {
            this.isSubmitting.set(false);
            this.submitted.emit(savedServer);
          },
          error: (e: unknown) => {
            this.isSubmitting.set(false);
            this.form.enable();
            this.errorMessage.set(this.getErrorMessage(e));
          },
        });
      }
    } else {
      this.errorMessage.set('Please verify the form is correct before submitting.');
    }
  }

  private getErrorMessage(e: unknown): string {
    if (e instanceof HttpErrorResponse) {
      if (typeof e.error === 'string') return e.error;
      if (e.error?.message) return e.error.message;
      if (e.error?.title) return e.error.title;
      return e.message || 'An error occurred. Please try again.';
    }
    return 'An unexpected error occurred.';
  }

  protected onCancel(): void {
    this.cancelled.emit();
  }
}
