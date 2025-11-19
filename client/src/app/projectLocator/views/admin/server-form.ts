import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from '../../../components/button/button';
import { InputText } from '../../../components/input-text/input-text';
import { ProjectLocatorService, ServerViewModel } from '../../services/project-locator.service';

@Component({
  selector: 'app-server-form',
  imports: [Button, CommonModule, ReactiveFormsModule, InputText],
  template: `
    <form [formGroup]="form" (ngSubmit)="onSubmit()">
      <div class="flex flex-col space-y-2">
        <app-input-text
          id="name"
          name="name"
          label="Server Name"
          placeholder="SERVER01"
          [formControl]="form.controls.name"
        />
        <app-input-text
          id="description"
          name="description"
          label="Description"
          placeholder="Server description..."
          [formControl]="form.controls.description"
        />
      </div>
      <div class="divider my-6"></div>
      <div class="flex gap-3 justify-end">
        <app-button text="Cancel" color="Neutral" (click)="onCancel()" />
        <app-button
          text="Save"
          color="Primary"
          type="submit"
          [disabled]="form.invalid || isSubmitting()"
          [loading]="isSubmitting()"
        />
      </div>
      @if (errorMessage()) {
        <div class="alert alert-error alert-soft mt-4 flex justify-between">
          {{ errorMessage() }}
          <app-button
            icon="close"
            text=""
            class="self-start"
            classes="btn-ghost btn-sm btn-circle"
            color="Default"
            (click)="errorMessage.set(null)"
          />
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

            if (e instanceof HttpErrorResponse) {
              this.errorMessage.set(e.error);
            }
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

            if (e instanceof HttpErrorResponse) {
              this.errorMessage.set(e.error);
            }
          },
        });
      }
    } else {
      this.errorMessage.set('Please verify the form is correct before submitting.');
    }
  }

  protected onCancel(): void {
    this.cancelled.emit();
  }
}
