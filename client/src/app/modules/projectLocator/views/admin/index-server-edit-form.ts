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
import { Checkbox } from 'app/components/checkbox/checkbox';
import { InputText } from 'app/components/input-text/input-text';
import { TextArea } from 'app/components/textarea/textarea';
import {
  IndexServerBindingModel,
  IndexServerViewModel,
  ProjectLocatorService,
} from 'app/modules/projectLocator/services/project-locator.service';

@Component({
  selector: 'app-index-server-edit-form',
  imports: [Button, Checkbox, ReactiveFormsModule, InputText, TextArea],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="editForm" (ngSubmit)="onSave()" class="flex flex-col gap-y-4">
      <app-input-text
        [formControl]="editForm.controls.name"
        label="Name"
        placeholder="Server Name" />
      <app-textarea
        [formControl]="editForm.controls.description"
        label="Description"
        placeholder="Server Description" />
      <app-input-text
        [formControl]="editForm.controls.url"
        label="URL"
        patternError="URL must start with http:// or https://"
        placeholder="http://server:port" />
      <app-checkbox [formControl]="editForm.controls.isEnabled" label="Enabled" />
      <div class="divider"></div>
      <div class="flex justify-end gap-2">
        <app-button
          text="Cancel"
          color="Neutral"
          (click)="onCancel()"
          [disabled]="isSubmitting()" />
        <app-button
          text="Save Changes"
          type="submit"
          color="Primary"
          [disabled]="!editForm.valid || isSubmitting()"
          [loading]="isSubmitting()" />
      </div>
    </form>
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
  `,
})
export class IndexServerEditForm implements OnInit {
  private readonly projectLocatorService = inject(ProjectLocatorService);
  readonly server = input<IndexServerViewModel | null>(null);
  readonly submitted = output<IndexServerViewModel>();
  readonly cancelled = output<void>();

  protected readonly isSubmitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  private readonly formBuilder = new FormBuilder();
  protected readonly editForm = this.formBuilder.group({
    name: ['', Validators.required],
    description: [''],
    url: ['', [Validators.required, Validators.pattern(/^https?:\/\/.+/)]],
    isEnabled: [true],
  });

  ngOnInit(): void {
    const serverData = this.server();
    this.editForm.setValue({
      name: serverData?.name ?? '',
      description: serverData?.description ?? '',
      url: serverData?.url ?? '',
      isEnabled: serverData?.isEnabled ?? true,
    });
  }

  protected onCancel(): void {
    this.cancelled.emit();
  }

  protected onSave(): void {
    if (!this.editForm.valid || !this.server()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.editForm.disable();

    const { name, description, url, isEnabled } = this.editForm.value;

    this.saveServerChanges({
      id: this.server()!.id,
      name: name ?? '',
      description: description ?? '',
      url: url ?? '',
      isEnabled: isEnabled ?? false,
    });
  }

  private saveServerChanges(indexServer: Partial<IndexServerViewModel>) {
    if (indexServer.id) {
      this.projectLocatorService
        .updateIndexServer(indexServer.id!, {
          id: indexServer.id!,
          isEnabled: indexServer.isEnabled!,
          name: indexServer.name!,
          description: indexServer.description,
          url: indexServer.url!,
        })
        .subscribe({
          next: (updatedIndexServer) => {
            this.submitted.emit(updatedIndexServer);
          },
          error: (e: unknown) => {
            this.errorMessage.set(this.getErrorMessage(e));
            this.isSubmitting.set(false);
            this.editForm.enable();
          },
        });
    } else {
      const indexServerBindingModel: IndexServerBindingModel = {
        name: indexServer.name!,
        description: indexServer.description,
        url: indexServer.url!,
        isEnabled: indexServer.isEnabled!,
      };
      this.projectLocatorService.addIndexServer(indexServerBindingModel).subscribe({
        next: (newIndexServer) => {
          this.submitted.emit(newIndexServer);
        },
        error: (e: unknown) => {
          this.errorMessage.set(this.getErrorMessage(e));
          this.isSubmitting.set(false);
          this.editForm.enable();
        },
      });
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
}
