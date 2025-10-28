import { formatDate } from '@angular/common';
import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormBuilder, FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Button } from '../../../components/button/button';
import { DateTimeSelect } from '../../../components/date-time-select/date-time-select';
import { RequestsService } from '../../services/requests-service/requests-service';
import { Store } from '../../services/store';
import { PTORequest } from '../../viewmodels/pto-request';

interface IPTORequestForm {
  startDate: FormControl<number | null>;
  endDate: FormControl<number | null>;
  employeeNotes: FormControl<string | null>;
  isAllDay: FormControl<boolean | null>;
}

@Component({
  selector: 'app-new-edit-request-form',
  standalone: true,
  imports: [Button, DateTimeSelect, ReactiveFormsModule],
  template: `
    <form [formGroup]="ptoRequestForm" (ngSubmit)="submitRequestForm()" (resetForm)="resetForm()">
      <div class="mt-2">
        <app-date-time-select
          (datesChanged)="formDatesChanged($event)"
          [initialStartDate]="
            selectedRequestData() ? selectedRequestData()!.startDateUnix : startDate()
          "
          [initialEndDate]="selectedRequestData() ? selectedRequestData()!.endDateUnix : endDate()"
          [initialStartTime]="startTime()"
          [initialEndTime]="endTime()"
        />
      </div>
      <div class="my-2">
        <label for="employeeNotes" class="block font-medium">Request Notes</label>
        <textarea
          [formControl]="ptoRequestForm.controls.employeeNotes"
          class="border w-full px-2"
          style="height: 8rem;"
        ></textarea>
      </div>
      <div class="flex row gap-3 justify-between">
        <app-button
          color="Secondary"
          type="button"
          text="Cancel"
          (click)="this.dialogClosed.emit()"
        />
        <app-button
          color="Success"
          type="submit"
          [disabled]="ptoRequestForm.invalid"
          [text]="selectedRequestData() ? 'Save Request' : 'Submit Request'"
        />
      </div>
    </form>
  `,
})
export class NewEditRequestForm implements OnInit {
  private fb = inject(FormBuilder);
  private requestsService = inject(RequestsService);
  private store = inject(Store);

  selectedRequestData = input<PTORequest | null>(null);

  startDate = signal<number>(this.getTimeAsUnix(8));
  endDate = signal<number>(this.getTimeAsUnix(17));
  startTime = signal<string>('08:00');
  endTime = signal<string>('17:00');

  errorMessage = output<string>();
  dialogClosed = output<void>();
  newRequestAdded = output<PTORequest>();
  requestRevised = output<PTORequest>();

  ptoRequestForm: FormGroup<IPTORequestForm> = this.fb.group({
    startDate: new FormControl<number>(Date.now()),
    endDate: new FormControl<number>(Date.now()),
    employeeNotes: new FormControl<string>(''),
    isAllDay: new FormControl<boolean>(false),
  });

  ngOnInit() {
    if (this.selectedRequestData()) {
      const startDateUnix = this.selectedRequestData()!.startDateUnix;
      const endDateUnix = this.selectedRequestData()!.endDateUnix;

      this.ptoRequestForm.patchValue({
        startDate: startDateUnix,
        endDate: endDateUnix,
        employeeNotes: this.selectedRequestData()!.employeeNotes ?? '',
      });

      this.startDate.set(startDateUnix);
      this.endDate.set(endDateUnix);

      this.startTime.set(formatDate(new Date(this.startDate()), 'HH:mm', 'en-US'));
      this.endTime.set(formatDate(new Date(this.endDate()), 'HH:mm', 'en-US'));
    }
  }

  formDatesChanged(dates: { start: number; end: number; startTime: string; endTime: string }) {
    this.startDate.set(dates.start);
    this.endDate.set(dates.end);
    this.startTime.set(dates.startTime);
    this.endTime.set(dates.endTime);

    this.ptoRequestForm.patchValue({
      startDate: this.startDate(),
      endDate: this.endDate(),
    });
  }

  submitRequestForm() {
    if (!this.ptoRequestForm.valid) {
      return;
    }

    this.ptoRequestForm.disable();
    const formValue = this.ptoRequestForm.value;
    const request: PTORequest = {
      id: 0,
      employeeNumber: this.store.currentEmployee().employeeNumber,
      firstName: this.store.currentEmployee().firstName,
      lastName: this.store.currentEmployee().lastName,
      email: this.store.currentEmployee().email,
      supervisorNumber: this.store.currentEmployee().supervisorNumber,
      supervisorFirstName: this.store.currentEmployee().supervisorFirstName,
      supervisorLastName: this.store.currentEmployee().supervisorLastName,
      requestDate: new Date(),
      requestDateUnix: Date.now(),
      startDate: new Date(formValue['startDate']!),
      startDateUnix: formValue['startDate']!,
      endDate: new Date(formValue['endDate']!),
      endDateUnix: formValue['endDate']!,
      totalHours: 0,
      employeeNotes: formValue['employeeNotes'] ?? '',
      isApproved: false,
      approvedBy: null,
      approvedDate: null,
      approvedDateUnix: 0,
      approvedNotes: null,
      isDeleted: false,
      deletedDateUnix: 0,
      deletedDate: null,
      deletedNotes: null,
    };

    if (this.selectedRequestData()) {
      const exRequestId = this.selectedRequestData()!.id ?? 0;
      const updatedRequest: PTORequest = {
        ...this.selectedRequestData()!,
        id: exRequestId,
        startDate: new Date(formValue.startDate!),
        endDate: new Date(formValue.endDate!),
        startDateUnix: formValue.startDate!,
        endDateUnix: formValue.endDate!,
        employeeNotes: formValue.employeeNotes as string,
      };
      this.requestRevised.emit(updatedRequest);

      this.requestsService.updatePTORequest(updatedRequest).subscribe({
        next: (response) => {
          this.ptoRequestForm.reset();
          this.dialogClosed.emit();
          this.store.updateRequest(response as PTORequest);
        },
        error: (e: unknown) => {
          console.log(e);
        },
      });
    } else {
      request.startDateUnix = formValue.startDate!;
      request.endDateUnix = formValue.endDate!;

      this.requestsService.addPTORequest(request).subscribe({
        next: (response) => {
          this.ptoRequestForm.reset();
          this.dialogClosed.emit();
          this.store.addNewRequest(response as PTORequest);
        },
        error: (e: unknown) => {
          console.log(e);
        },
      });
    }
    this.ptoRequestForm.enable();
  }

  resetForm() {
    this.ptoRequestForm.reset();
  }

  getTimeAsUnix(hr: number) {
    const now = new Date();
    const dateTime = new Date(now.getFullYear(), now.getMonth(), now.getDate(), hr);
    return dateTime.getTime();
  }
}
