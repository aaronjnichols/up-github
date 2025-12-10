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
      <div class="flex py-4 gap-x-2">
        <div class="flex flex-col gap-y-4 w-1/2">
          <app-detail-item
            itemTitle="Date Requested"
            itemValue="{{ getDateString(selectedRequestData()?.requestDate!) }}"
          />
          <app-detail-item
            itemTitle="Start Date"
            itemValue="{{ getDateString(selectedRequestData()?.startDate!) }}"
          />
        </div>
        <div class="flex flex-col gap-y-4 w-1/2">
          <app-detail-item
            itemTitle="Total Hours"
            itemValue="{{ selectedRequestData()?.totalHours }}"
          />
          <app-detail-item
            itemTitle="End Date"
            itemValue="{{ getDateString(selectedRequestData()?.endDate!) }}"
          />
        </div>
      </div>
      <div class="flex">
        <app-detail-item itemTitle="Notes" itemValue="{{ selectedRequestData()?.employeeNotes }}" />
      </div>
      <div class="flex py-4 gap-x-2">
        <div class="flex flex-col gap-y-4 w-1/2">
          <app-detail-item
            itemTitle="Approved By"
            itemValue="{{ selectedRequestData()?.approvedBy }}"
          />
        </div>
        <div class="flex flex-col gap-y-4 w-1/2">
          <app-detail-item
            itemTitle="Approval Date"
            itemValue="{{ getDateString(selectedRequestData()?.approvedDate!) }}"
          />
        </div>
      </div>
      @if (selectedRequestData()?.approvedNotes) {
        <div class="flex">
          <app-detail-item
            itemTitle="Approval Notes"
            [itemValue]="selectedRequestData()?.approvedNotes!"
          />
        </div>
      }
      @if (filesToDisplay().length > 0) {
        <div class="flex flex-col my-4">
          <span class="text-base-content-200">File attachments:</span>
          <ul class="list-inside ml-4">
            @for (file of filesToDisplay(); track file.uniqueId) {
              <li class="row flex gap-1">
                <app-icon iconCode="file_save" />
                <button class="text-info-600 underline cursor-pointer" (click)="downloadFile(file)">
                  {{ file.fileName }}
                </button>
              </li>
            }
          </ul>
        </div>
      }
      <div class="flex justify-end">
        <app-button
          color="Secondary"
          type="button"
          text="Close"
          (click)="this.dialogClosed.emit()"
        />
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

  getDateString(date: Date) {
    const str = String(date + 'Z');
    if (str.split('T')[1] === '00:00:00Z') {
      return str.split('T')[0];
    }
    return new Date(str).toLocaleString();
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
