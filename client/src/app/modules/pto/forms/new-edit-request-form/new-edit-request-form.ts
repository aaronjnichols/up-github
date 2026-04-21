import { formatDate } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import {
  FormBuilder,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Button } from 'app/components/button/button';
import { Checkbox } from 'app/components/checkbox/checkbox';
import { DateTimeSelect } from 'app/components/date-time-select/date-time-select';
import { FileInput } from 'app/components/file-input/file-input';
import { TextArea } from 'app/components/textarea/textarea';
import { ToastService } from 'app/components/toast/toast.service';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { Store } from 'app/modules/pto/services/store';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { FileAttachmentViewModel } from 'app/services/files/viewmodels/file-attachment';

type IPTORequestForm = {
  startDate: FormControl<number | null>;
  endDate: FormControl<number | null>;
  employeeNotes: FormControl<string | null>;
  isAllDay: FormControl<boolean | null>;
  createOutlookEvent: FormControl<boolean | null>;
};

@Component({
  selector: 'app-new-edit-request-form',
  standalone: true,
  imports: [Button, Checkbox, DateTimeSelect, FileInput, ReactiveFormsModule, TextArea],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="ptoRequestForm" (ngSubmit)="submitRequestForm()" (resetForm)="resetForm()">
      <div class="mt-2">
        <app-date-time-select
          (datesChanged)="formDatesChanged($event)"
          [initialStartDate]="
            selectedRequestData() ? selectedRequestData()!.startDate : startDate()
          "
          [initialEndDate]="selectedRequestData() ? selectedRequestData()!.endDate : endDate()"
          [initialStartTime]="startTime()"
          [initialEndTime]="endTime()" />
      </div>
      <div class="my-2">
        <label for="employeeNotes" class="block font-medium">Request Notes</label>
        <app-textarea
          [formControl]="ptoRequestForm.controls.employeeNotes"
          placeholder="Add some notes! (Optional)" />
      </div>
      @if (!selectedRequestData()) {
        <div class="my-2">
          <app-checkbox
            label="Create Outlook Calendar Event"
            [formControl]="ptoRequestForm.controls.createOutlookEvent" />
        </div>
      }
      <app-file-input (fileSelected)="onFileSelected($event)" />
      <div class="mb-4">
        @for (file of filesToDisplay(); track file.uniqueId) {
          <div class="my-4 flex items-center justify-between">
            <span>{{ file.fileName }}</span>
            <app-button
              color="Secondary"
              type="button"
              text="Remove"
              (click)="clearAttachment(file)" />
          </div>
        }
      </div>
      <div class="row flex justify-between gap-3">
        <app-button
          color="Neutral"
          type="button"
          text="Cancel"
          (click)="this.dialogClosed.emit()" />
        <app-button
          color="Success"
          type="submit"
          [disabled]="ptoRequestForm.invalid"
          [text]="selectedRequestData() ? 'Save Request' : 'Submit Request'" />
      </div>
    </form>
  `,
})
export class NewEditRequestForm implements OnInit {
  private fb = inject(FormBuilder);
  private requestsService = inject(RequestsService);
  private store = inject(Store);
  private toastService = inject(ToastService);

  selectedRequestData = input<PTORequest | null>(null);

  startDate = signal<number>(this.getTimeAsUnix(8));
  endDate = signal<number>(this.getTimeAsUnix(17));
  startTime = signal<string>('08:00');
  endTime = signal<string>('17:00');
  filesToDisplay = signal<FileAttachmentViewModel[]>([]);
  selectedFiles = signal<File[]>([]);

  errorMessage = output<string>();
  dialogClosed = output<void>();
  newRequestAdded = output<PTORequest>();
  requestRevised = output<PTORequest>();

  ptoRequestForm: FormGroup<IPTORequestForm> = this.fb.group({
    startDate: new FormControl<number | null>(Date.now(), Validators.required),
    endDate: new FormControl<number | null>(Date.now(), Validators.required),
    employeeNotes: new FormControl<string>(''),
    isAllDay: new FormControl<boolean>(false),
    createOutlookEvent: new FormControl<boolean>(true),
  });

  ngOnInit() {
    if (this.selectedRequestData()) {
      const startDate = this.selectedRequestData()!.startDate;
      const endDate = this.selectedRequestData()!.endDate;

      this.ptoRequestForm.patchValue({
        startDate: startDate,
        endDate: endDate,
        employeeNotes: this.selectedRequestData()!.employeeNotes ?? '',
      });

      this.startDate.set(startDate);
      this.endDate.set(endDate);

      this.startTime.set(formatDate(new Date(this.startDate()), 'HH:mm', 'en-US'));
      this.endTime.set(formatDate(new Date(this.endDate()), 'HH:mm', 'en-US'));

      if (this.selectedRequestData()) {
        this.requestsService.getAttachmentsById(this.selectedRequestData()!.id!).subscribe({
          next: (attachments) => {
            if (attachments) {
              this.filesToDisplay.set(attachments);
            }
          },
        });
      }
    }
  }

  formDatesChanged(dates: { start: number; end: number; startTime: string; endTime: string }) {
    const startDate = Number.isFinite(dates.start) ? dates.start : null;
    const endDate = Number.isFinite(dates.end) ? dates.end : null;

    if (startDate != null) {
      this.startDate.set(startDate);
    }

    if (endDate != null) {
      this.endDate.set(endDate);
    }

    this.startTime.set(dates.startTime);
    this.endTime.set(dates.endTime);

    this.ptoRequestForm.patchValue({
      startDate,
      endDate,
    });

    this.ptoRequestForm.controls.startDate.updateValueAndValidity();
    this.ptoRequestForm.controls.endDate.updateValueAndValidity();
  }

  convertFileToAttachment(file: File): FileAttachmentViewModel {
    return {
      id: 0,
      uniqueId: crypto.randomUUID(),
      fileName: file.name,
      contentType: file.type,
      azureUri: '',
    };
  }

  onFileSelected(files: File[]) {
    this.selectedFiles.update((currentFiles) => [...currentFiles, ...files]);
    files.forEach((file) => {
      this.filesToDisplay.update((displayFiles) => [
        ...displayFiles,
        this.convertFileToAttachment(file),
      ]);
    });
  }

  clearAttachment(fileToRemove: FileAttachmentViewModel) {
    this.filesToDisplay.update((files) => files.filter((file) => file !== fileToRemove));

    if (fileToRemove.id === 0) {
      this.selectedFiles.update((files) =>
        files.filter((file) => file.name !== fileToRemove.fileName),
      );
    }
  }

  submitRequestForm() {
    if (!this.ptoRequestForm.valid) {
      return;
    }

    this.ptoRequestForm.disable();
    const formValue = this.ptoRequestForm.value;
    if (!Number.isFinite(formValue['startDate']) || !Number.isFinite(formValue['endDate'])) {
      this.ptoRequestForm.enable();
      this.toastService.error('Submission Failed', 'Please enter a valid start and end date.');
      return;
    }

    const request: PTORequest = {
      id: 0,
      employeeNumber: this.store.currentEmployee().employeeNumber,
      firstName: this.store.currentEmployee().firstName,
      lastName: this.store.currentEmployee().lastName,
      email: this.store.currentEmployee().email,
      supervisorNumber: this.store.currentEmployee().supervisorNumber,
      supervisorFirstName: this.store.currentEmployee().supervisorFirstName,
      supervisorLastName: this.store.currentEmployee().supervisorLastName,
      requestDate: Date.now(),
      startDate: formValue['startDate']!,
      endDate: formValue['endDate']!,
      totalHours: 0,
      employeeNotes: formValue['employeeNotes'] ?? '',
      isApproved: false,
      approvedBy: null,
      approvedDate: null,
      approvedNotes: null,
      isDeleted: false,
      deletedBy: null,
      deletedDate: null,
      deletedNotes: null,
    };

    if (this.selectedRequestData()) {
      const exRequestId = this.selectedRequestData()!.id ?? 0;
      const updatedRequest: PTORequest = {
        ...this.selectedRequestData()!,
        id: exRequestId,
        startDate: formValue.startDate!,
        endDate: formValue.endDate!,
        employeeNotes: formValue.employeeNotes as string,
      };
      this.requestRevised.emit(updatedRequest);

      this.requestsService
        .updatePTORequest(updatedRequest, this.selectedFiles(), this.filesToDisplay())
        .subscribe({
          next: (response) => {
            this.store.updateRequest(response);
            this.toastService.success(
              'Request Updated',
              'Your PTO request has been successfully updated.',
            );
          },
          error: (e: unknown) => {
            console.log(e);
            this.toastService.error('Update Failed', 'Failed to update PTO request.');
          },
        });
    } else {
      request.startDate = formValue.startDate!;
      request.endDate = formValue.endDate!;

      this.requestsService
        .addPTORequest(request, this.selectedFiles(), formValue.createOutlookEvent ?? true)
        .subscribe({
          next: (response) => {
            this.store.addNewRequest(response);
            this.toastService.success(
              'Request Submitted',
              'Your PTO request has been successfully submitted.',
            );
          },
          error: (e: unknown) => {
            console.log(e);
            this.toastService.error('Submission Failed', 'Failed to submit PTO request.');
          },
        });
    }
    this.ptoRequestForm.reset();
    this.dialogClosed.emit();
    this.selectedFiles.set([]);
    this.filesToDisplay.set([]);
    this.ptoRequestForm.enable();
  }

  resetForm() {
    this.selectedFiles.set([]);
    this.filesToDisplay.set([]);
    this.ptoRequestForm.reset();
  }

  getTimeAsUnix(hr: number) {
    const now = new Date();
    const dateTime = new Date(now.getFullYear(), now.getMonth(), now.getDate(), hr);
    return dateTime.getTime();
  }
}
