import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { InputText } from 'app/components/input-text/input-text';
import { TextArea } from 'app/components/textarea/textarea';
import { DocumentProcessorService } from 'app/modules/documentProcessor/services/document-processor.service';
import { DocumentGroupResponse } from 'app/modules/documentProcessor/viewmodels/document-group.viewmodel';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';

@Component({
  selector: 'app-document-group-create-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Button, CommonModule, InputText, ReactiveFormsModule, TextArea],
  template: `
    <div class="flex flex-col gap-4">
      <app-input-text label="Name" [formControl]="nameControl" placeholder="Enter group name" />

      <app-textarea
        label="Description"
        [formControl]="descriptionControl"
        placeholder="Enter group description"
        [required]="true" />

      <app-textarea
        label="Search Hint"
        [formControl]="searchHintControl"
        placeholder="Enter search hint (optional)" />

      <div class="mt-4 card-actions justify-end">
        <app-button
          text="Create Group"
          color="Primary"
          [disabled]="nameControl.invalid || descriptionControl.invalid || isProcessing()"
          (click)="createGroup()" />
      </div>
    </div>
  `,
})
export class DocumentGroupCreateForm {
  private readonly documentProcessorService = inject(DocumentProcessorService);
  private readonly telemetryContextService = inject(TelemetryContextService);

  /** Emitted when a document group is successfully created */
  readonly groupCreated = output<DocumentGroupResponse>();
  /** Emitted when an error occurs during group creation */
  readonly errorOccurred = output<string>();
  /** Emitted when the processing state changes */
  readonly processingChanged = output<boolean>();

  protected readonly nameControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required],
  });
  protected readonly descriptionControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required],
  });
  protected readonly searchHintControl = new FormControl('', {
    nonNullable: true,
  });
  protected readonly isProcessing = signal(false);

  protected createGroup() {
    if (this.nameControl.invalid || this.descriptionControl.invalid) return;
    this.telemetryContextService.recordAction('save', 'Created Document Group');
    this.isProcessing.set(true);
    this.processingChanged.emit(true);
    this.documentProcessorService
      .createDocumentGroup({
        name: this.nameControl.value,
        description: this.descriptionControl.value,
        searchHint: this.searchHintControl.value || null,
      })
      .subscribe({
        next: (group) => {
          this.isProcessing.set(false);
          this.processingChanged.emit(false);
          this.groupCreated.emit(group);
        },
        error: (err) => {
          this.isProcessing.set(false);
          this.processingChanged.emit(false);
          this.errorOccurred.emit(err.message);
        },
      });
  }
}
