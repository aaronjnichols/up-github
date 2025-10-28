import { Component, inject, input, output } from '@angular/core';
import { FormBuilder, FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Button } from '../../../components/button/button';
import { RequestsService } from '../../services/requests-service/requests-service';
import { Store } from '../../services/store';
import { PTORequest } from '../../viewmodels/pto-request';

interface IPTOManagementForm {
  notes: FormControl<string | null>;
}

@Component({
  selector: 'app-manage-request-form',
  imports: [Button, ReactiveFormsModule],
  template: `
    <form [formGroup]="ptoManagementForm" (ngSubmit)="submitManagementForm()">
      @if (selectedRequestToManageAction() !== 'delete') {
        <div class="my-2">
          <label for="notes" class="block font-medium">Notes</label>
          <textarea
            [formControl]="ptoManagementForm.controls.notes"
            class="border w-full px-2"
            style="height: 8rem;"
          ></textarea>
        </div>
      } @else {
        <div class="text-center mb-5">
          <span class="font-medium">Are you sure you want to delete this request?</span>
        </div>
      }
      <div class="flex row gap-3 justify-between">
        <app-button color="Secondary" text="Cancel" (click)="this.dialogClosed.emit()" />
        <app-button
          color="Primary"
          type="submit"
          [text]="
            selectedRequestToManageAction() === 'approve'
              ? 'Approve Request'
              : selectedRequestToManageAction() === 'deny'
                ? 'Deny Request'
                : 'Delete Request'
          "
        />
      </div>
    </form>
  `,
})
export class ManageRequestForm {
  private fb = inject(FormBuilder);
  private requestsService = inject(RequestsService);
  private store = inject(Store);

  dialogClosed = output<void>();
  errorMessage = output<string>();

  selectedRequestData = input<PTORequest | null>(null);
  selectedRequestToManageAction = input<'approve' | 'deny' | 'delete' | 'null'>('null');

  ptoManagementForm: FormGroup<IPTOManagementForm> = this.fb.group({
    notes: new FormControl<string>(''),
  });

  submitManagementForm() {
    const formValue = this.ptoManagementForm.value;
    if (this.selectedRequestToManageAction() === 'approve') {
      this.selectedRequestData()!.approvedNotes = formValue.notes as string;
      this.selectedRequestData()!.approvedBy =
        this.store.currentEmployee().firstName + ' ' + this.store.currentEmployee().lastName;
      this.requestsService.approvePTORequest(this.selectedRequestData()!).subscribe({
        next: (response) => {
          this.ptoManagementForm.reset();
          this.dialogClosed.emit();
          this.store.approveRequest(response as PTORequest);
        },
        error: (e: unknown) => {
          console.log(e);
        },
      });
    } else if (this.selectedRequestToManageAction() === 'deny') {
      this.selectedRequestData()!.deletedNotes = formValue.notes as string;
      this.requestsService.denyPTORequest(this.selectedRequestData()!).subscribe({
        next: () => {
          this.ptoManagementForm.reset();
          this.dialogClosed.emit();
          this.store.removeRequest(this.selectedRequestData()!.id!);
        },
        error: (e: unknown) => {
          console.log(e);
        },
      });
    } else if (this.selectedRequestToManageAction() === 'delete') {
      this.requestsService.deletePTORequest(this.selectedRequestData()!.id!).subscribe({
        next: () => {
          this.ptoManagementForm.reset();
          this.dialogClosed.emit();
          this.store.removeRequest(this.selectedRequestData()!.id!);
        },
        error: (e: unknown) => {
          console.log(e);
        },
      });
    }
    this.ptoManagementForm.enable();
  }
}
