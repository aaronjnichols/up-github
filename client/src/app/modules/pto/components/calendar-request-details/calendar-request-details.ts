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
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTOHoliday } from 'app/modules/pto/viewmodels/pto-holiday';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';
import { FileAttachmentViewModel } from 'app/services/files/viewmodels/file-attachment';

@Component({
  selector: 'app-calendar-request-details',
  imports: [Button, DetailItem, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="">
      @if (requestType() === 'request') {
        <div class="flex gap-x-2 py-4">
          <div class="flex w-1/2 flex-col gap-y-4">
            <app-detail-item
              itemTitle="Request Date"
              [itemValue]="getDateString(request()?.requestDate!)" />
            <app-detail-item
              itemTitle="Start Date"
              [itemValue]="getDateString(request()?.startDate!)" />
          </div>
          <div class="flex w-1/2 flex-col gap-y-4">
            <app-detail-item itemTitle="Total Hours" [itemValue]="request()?.totalHours!" />
            <app-detail-item
              itemTitle="End Date"
              [itemValue]="getDateString(request()?.endDate!)" />
          </div>
        </div>
        <div class="flex">
          <app-detail-item itemTitle="Notes" [itemValue]="request()?.employeeNotes!" />
        </div>
        @if (request()?.isApproved) {
          <div class="flex gap-x-2 py-4">
            <div class="flex w-1/2 flex-col gap-y-4">
              <app-detail-item itemTitle="Approved By" [itemValue]="request()?.approvedBy!" />
            </div>
            <div class="flex w-1/2 flex-col gap-y-4">
              <app-detail-item
                itemTitle="Approved Date"
                [itemValue]="getDateString(request()?.approvedDate!)" />
            </div>
          </div>
          @if (request()?.approvedNotes) {
            <div class="flex">
              <app-detail-item itemTitle="Approval Notes" [itemValue]="request()?.approvedNotes!" />
            </div>
          }
        }

        <div class="my-4 flex flex-auto">
          <div class="mt-1">
            <app-button
              classes="btn-sm"
              (click)="addAttendee()"
              text="Add to my Outlook calendar"
              icon="person_add" />
          </div>
        </div>

        @if (filesToDisplay().length > 0) {
          <div class="my-4 flex flex-col">
            <span class="text-base-content-200">Download Attachments:</span>
            <ul class="ml-4 list-inside">
              @for (file of filesToDisplay(); track file.id) {
                <li class="row flex gap-1">
                  <app-icon iconCode="file_save" />
                  <button
                    class="cursor-pointer text-info-600 underline"
                    (click)="downloadFile(file)">
                    {{ file.fileName }}
                  </button>
                </li>
              }
            </ul>
          </div>
        }
      } @else if (requestType() === 'history') {
        <div class="flex">
          <div class="flex w-1/2 flex-col gap-y-4 py-2">
            <app-detail-item
              itemTitle="Date (Week of)"
              itemValue="{{ getDateString(history()?.transactionDate!) }}" />
            <app-detail-item
              itemTitle="Vacation/Sick Hrs"
              itemValue="{{ history()?.ptoStandard }}" />
          </div>
          <div class="flex w-1/2 flex-col gap-y-4 py-2">
            <app-detail-item itemTitle="Notes" itemValue="{{ history()?.timesheetComment }}" />
            <app-detail-item itemTitle="Holiday/Other Hrs" itemValue="{{ history()?.ptoOther }}" />
          </div>
        </div>
      } @else if (requestType() === 'holiday') {
        <div class="flex">
          <div class="flex w-full flex-col gap-y-4 py-2">
            <app-detail-item itemTitle="Holiday Name" [itemValue]="holiday()?.name!.toString()" />
          </div>
          <div class="flex w-full flex-col gap-y-4 py-2">
            <app-detail-item itemTitle="Holiday Date" [itemValue]="getDateOnly(holiday()?.date!)" />
          </div>
        </div>
      } @else {
        <span>
          Error Loading Request Details. Please refresh and try again.
          <br />
          If this error continues, please contact IT support.
        </span>
      }
      <div class="flex justify-end">
        <app-button type="button" color="Neutral" text="Close" (click)="this.dialogClosed.emit()" />
      </div>
    </div>
  `,
})
export class CalendarRequestDetails implements OnInit {
  private http = inject(HttpClient);
  private requestsService = inject(RequestsService);

  requestData = input<PTORequest | PTOHistory | PTOHoliday | null>(null);
  requestType = input<'request' | 'history' | 'holiday' | null>();

  dialogClosed = output<void>();

  request = signal<PTORequest | null>(null);
  history = signal<PTOHistory | null>(null);
  holiday = signal<PTOHoliday | null>(null);
  filesToDisplay = signal<FileAttachmentViewModel[]>([]);

  ngOnInit(): void {
    if (this.requestType() === 'request') {
      this.request.set(this.requestData() as PTORequest);
      this.requestsService.getAttachmentsById((this.requestData()! as PTORequest).id!).subscribe({
        next: (attachments) => {
          if (attachments) {
            this.filesToDisplay.set(attachments);
          }
        },
      });
    } else if (this.requestType() === 'history') {
      this.history.set(this.requestData() as PTOHistory);
    } else if (this.requestType() === 'holiday') {
      this.holiday.set(this.requestData() as PTOHoliday);
    }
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

  getDateOnly(unixMs: number) {
    if (!unixMs) {
      return '';
    }
    return new Date(unixMs).toUTCString().split(' 00:00:00 GMT')[0];
  }

  addAttendee() {
    if (this.requestType() !== 'request' || !this.requestData()) {
      return;
    }
    this.requestsService.addAttendeeToEvent(this.requestData() as PTORequest).subscribe();
  }

  downloadFile(file: FileAttachmentViewModel) {
    if (this.requestType() !== 'request') {
      return;
    }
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
