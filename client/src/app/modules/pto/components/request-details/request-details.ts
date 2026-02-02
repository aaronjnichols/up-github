import { HttpClient } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { Button } from 'app/components/button/button';
import { DetailItem } from 'app/components/detail-item/detail-item';
import { Icon } from 'app/components/icon/icon';
import { RequestsService } from 'app/modules/pto/services/requests-service/requests-service';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { FileAttachmentViewModel } from 'app/services/files/viewmodels/file-attachment';

@Component({
  selector: 'app-request-details',
  imports: [DetailItem, Icon, Button],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="">
      <div class="flex gap-x-2 py-4">
        <div class="flex w-1/2 flex-col gap-y-4">
          <app-detail-item
            itemTitle="Date Requested"
            itemValue="{{ getDateString(selectedRequestData()?.requestDate!) }}" />
          <app-detail-item
            itemTitle="Start Date"
            itemValue="{{ getDateString(selectedRequestData()?.startDate!) }}" />
        </div>
        <div class="flex w-1/2 flex-col gap-y-4">
          <app-detail-item
            itemTitle="Total Hours"
            itemValue="{{ selectedRequestData()?.totalHours }}" />
          <app-detail-item
            itemTitle="End Date"
            itemValue="{{ getDateString(selectedRequestData()?.endDate!) }}" />
        </div>
      </div>
      <div class="flex">
        <app-detail-item itemTitle="Notes" itemValue="{{ selectedRequestData()?.employeeNotes }}" />
      </div>
      <div class="flex gap-x-2 py-4">
        <div class="flex w-1/2 flex-col gap-y-4">
          <app-detail-item
            itemTitle="Approved By"
            itemValue="{{ selectedRequestData()?.approvedBy }}" />
        </div>
        <div class="flex w-1/2 flex-col gap-y-4">
          <app-detail-item
            itemTitle="Approval Date"
            itemValue="{{ getDateString(selectedRequestData()?.approvedDate!) }}" />
        </div>
      </div>
      @if (selectedRequestData()?.approvedNotes) {
        <div class="flex">
          <app-detail-item
            itemTitle="Approval Notes"
            [itemValue]="selectedRequestData()?.approvedNotes!" />
        </div>
      }
      @if (filesToDisplay().length > 0) {
        <div class="my-4 flex flex-col">
          <span class="text-base-content-200">File attachments:</span>
          <ul class="ml-4 list-inside">
            @for (file of filesToDisplay(); track file.uniqueId) {
              <li class="row flex gap-1">
                <app-icon iconCode="file_save" />
                <button class="cursor-pointer text-info-600 underline" (click)="downloadFile(file)">
                  {{ file.fileName }}
                </button>
              </li>
            }
          </ul>
        </div>
      }
      <div class="flex justify-end">
        <app-button color="Neutral" type="button" text="Close" (click)="this.dialogClosed.emit()" />
      </div>
    </div>
  `,
})
export class RequestDetails implements OnInit {
  private requestsService = inject(RequestsService);
  private http = inject(HttpClient);

  readonly selectedRequestData = input<PTORequest | null>(null);

  readonly errorMessage = output<string>();
  readonly dialogClosed = output<void>();

  protected filesToDisplay = signal<FileAttachmentViewModel[]>([]);

  ngOnInit() {
    this.requestsService.getAttachmentsById(this.selectedRequestData()!.id!).subscribe({
      next: (attachments) => {
        if (attachments) {
          this.filesToDisplay.set(attachments);
        }
      },
    });
  }

  getDateString(unixMs: number) {
    if (!unixMs) {
      return '';
    }
    const date = new Date(unixMs);
    const timeStr = date.toISOString().split('T')[1];
    if (timeStr.startsWith('00:00:00')) {
      return date.toISOString().split('T')[0];
    }
    const datePart = date.toLocaleDateString();
    const timePart = date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
    return `${datePart} ${timePart}`;
  }

  downloadFile(file: FileAttachmentViewModel) {
    return this.http.get(file.azureUri, { responseType: 'blob' }).subscribe({
      next: (blob) => {
        const url = window.URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = file.fileName;
        link.click();
        window.URL.revokeObjectURL(url);
      },
    });
  }
}
