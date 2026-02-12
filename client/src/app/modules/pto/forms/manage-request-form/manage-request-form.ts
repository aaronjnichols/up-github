import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { FormBuilder, FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Button } from 'app/components/button/button';
import { TextArea } from 'app/components/textarea/textarea';
import { ToastService } from 'app/components/toast/toast.service';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { Store } from 'app/modules/pto/services/store';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { FileAttachmentViewModel } from 'app/services/files/viewmodels/file-attachment';

type IPTOManagementForm = {
  notes: FormControl<string | null>;
};

@Component({
  selector: 'app-manage-request-form',
  imports: [Button, ReactiveFormsModule, TextArea],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="ptoManagementForm" (ngSubmit)="submitManagementForm()">
      @if (selectedRequestToManageAction() !== 'delete') {
        <div class="mb-4">
          <app-textarea
            [formControl]="ptoManagementForm.controls.notes"
            placeholder="Add some notes! (Optional)" />
        </div>
      } @else {
        <div class="my-8 text-center">
          <h3 class="font-medium">Are you sure you want to delete this request?</h3>
        </div>
      }
      <div class="row flex justify-between gap-3">
        <app-button color="Neutral" text="Cancel" (click)="this.dialogClosed.emit()" />
        <app-button
          [color]="selectedRequestToManageAction() === 'approve' ? 'Success' : 'Error'"
          type="submit"
          [text]="
            selectedRequestToManageAction() === 'approve'
              ? 'Approve Request'
              : selectedRequestToManageAction() === 'deny'
                ? 'Deny Request'
                : 'Delete Request'
          " />
      </div>
    </form>
  `,
})
export class ManageRequestForm {
  private fb = inject(FormBuilder);
  private requestsService = inject(RequestsService);
  private store = inject(Store);
  private toastService = inject(ToastService);

  dialogClosed = output<void>();
  errorMessage = output<string>();

  selectedRequestData = input<PTORequest | null>(null);
  selectedRequestToManageAction = input<'approve' | 'deny' | 'delete' | 'null'>('null');
  selectedRequestFile = input<FileAttachmentViewModel | null>(null);

  ptoManagementForm: FormGroup<IPTOManagementForm> = this.fb.group({
    notes: new FormControl<string>(''),
  });

  submitManagementForm() {
    const formValue = this.ptoManagementForm.value;
    if (this.selectedRequestToManageAction() === 'approve') {
      this.selectedRequestData()!.approvedNotes = formValue.notes as string;
      this.selectedRequestData()!.approvedBy =
        this.store.currentEmployee().firstName + ' ' + this.store.currentEmployee().lastName;
      this.selectedRequestData()!.approvedDate = Date.now();
      this.requestsService.approvePTORequest(this.selectedRequestData()!).subscribe({
        next: (response) => {
          this.ptoManagementForm.reset();
          this.dialogClosed.emit();
          this.store.approveRequest(response as PTORequest);
          this.toastService.success(
            'Request Approved',
            'The PTO request has been successfully approved.',
          );
        },
        error: (e: unknown) => {
          console.log(e);
          this.toastService.error('Approval Failed', 'Failed to approve PTO request.');
        },
      });
    } else if (this.selectedRequestToManageAction() === 'deny') {
      this.selectedRequestData()!.deletedNotes = formValue.notes as string;
      this.selectedRequestData()!.deletedBy =
        this.store.currentEmployee().firstName + ' ' + this.store.currentEmployee().lastName;
      this.selectedRequestData()!.deletedDate = Date.now();
      this.requestsService.denyPTORequest(this.selectedRequestData()!).subscribe({
        next: () => {
          this.ptoManagementForm.reset();
          this.dialogClosed.emit();
          this.store.removeRequest(this.selectedRequestData()!.id!);
          this.toastService.success(
            'Request Denied',
            'The PTO request has been successfully denied.',
          );
        },
        error: (e: unknown) => {
          console.log(e);
          this.toastService.error('Denial Failed', 'Failed to deny PTO request.');
        },
      });
    } else if (this.selectedRequestToManageAction() === 'delete') {
      this.selectedRequestData()!.deletedNotes = 'Deleted';
      this.selectedRequestData()!.deletedBy =
        this.store.currentEmployee().firstName + ' ' + this.store.currentEmployee().lastName;
      this.selectedRequestData()!.deletedDate = Date.now();
      this.requestsService.denyPTORequest(this.selectedRequestData()!).subscribe({
        next: () => {
          this.ptoManagementForm.reset();
          this.dialogClosed.emit();
          this.store.removeRequest(this.selectedRequestData()!.id!);
          this.toastService.success(
            'Request Deleted',
            'The PTO request has been successfully deleted.',
          );
        },
        error: (e: unknown) => {
          console.log(e);
          this.toastService.error('Deletion Failed', 'Failed to delete PTO request.');
        },
      });
    }
    this.ptoManagementForm.enable();
  }
}
