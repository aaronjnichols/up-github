import { Component, input, OnInit, output, signal } from '@angular/core';
import { Button } from '../../../components/button/button';
import { PTOHistory } from '../../viewmodels/pto-history';
import { PTOHoliday } from '../../viewmodels/pto-holiday';
import { PTORequest } from '../../viewmodels/pto-request';

@Component({
  selector: 'app-calendar-request-details',
  imports: [Button],
  template: `
    <div class="card">
      <span class="card-title text-2xl"
        ><u>{{
          requestType() === 'request' || requestType() === 'history'
            ? 'PTO Request Details'
            : 'Holiday Details'
        }}</u></span
      >
      <span class="card-body">
        @if (requestType() === 'request') {
          <div class="text-lg">
            <b>Requested By:</b> {{ request()?.firstName }} {{ request()?.lastName }}
          </div>
          <div class="text-lg">
            <b>Request Date:</b> {{ getDatestring(request()?.requestDate!) }}
          </div>
          <div class="text-lg">
            <b>Start Date:</b>
            {{
              getDatestring(request()?.startDate!) + ' at ' + getTimestring(request()?.startDate!)
            }}
          </div>
          <div class="text-lg">
            <b>End Date:</b>
            {{ getDatestring(request()?.endDate!) + ' at ' + getTimestring(request()?.endDate!) }}
          </div>
          <div class="text-lg"><b>Total Hours:</b> {{ request()?.totalHours }}</div>
          <div class="text-lg"><b>Notes:</b> {{ request()?.employeeNotes }}</div>
          @if (request()?.isApproved) {
            <div class="text-lg"><b>Approved By:</b> {{ request()?.approvedBy }}</div>
            <div class="text-lg">
              <b>Approved Date:</b>
              {{
                getDatestring(request()?.approvedDate!) +
                  ' at ' +
                  getTimestring(request()?.approvedDate!)
              }}
            </div>
            <div class="text-lg"><b>Approval Notes:</b> {{ request()?.approvedNotes }}</div>
          }
        } @else if (requestType() === 'history') {
          <div class="text-lg">
            <b>Requested By:</b> {{ history()?.firstName }} {{ history()?.lastName }}
          </div>
          <div class="text-lg">
            <b>Date (Week of):</b>
            {{ getDatestring(history()?.transactionDate!) }}
          </div>
          <div class="text-lg"><b>Vacation/Sick Hrs:</b> {{ history()?.ptoStandard }}</div>
          <div class="text-lg"><b>Holiday/Other Hrs:</b> {{ history()?.ptoOther }}</div>
          <div class="text-lg"><b>Notes:</b> {{ history()?.timesheetComment }}</div>
        } @else if (requestType() === 'holiday') {
          <div class="text-lg"><b>Holiday Name:</b> {{ holiday()?.description }}</div>
          <div class="text-lg">
            <b>Holiday Date:</b> {{ getDatestring(holiday()?.holidayDate!) }}
          </div>
        } @else {
          <span
            >Error Loading Request Details. Please refresh and try again.
            <br />
            If this error continues, please contact IT support.</span
          >
        }
      </span>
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
export class CalendarRequestDetails implements OnInit {
  requestData = input<PTORequest | PTOHistory | PTOHoliday | null>(null);
  requestType = input<'request' | 'history' | 'holiday' | null>();

  dialogClosed = output<void>();

  request = signal<PTORequest | null>(null);
  history = signal<PTOHistory | null>(null);
  holiday = signal<PTOHoliday | null>(null);

  ngOnInit(): void {
    if (this.requestType() === 'request') {
      this.request.set(this.requestData() as PTORequest);
    } else if (this.requestType() === 'history') {
      this.history.set(this.requestData() as PTOHistory);
    } else if (this.requestType() === 'holiday') {
      this.holiday.set(this.requestData() as PTOHoliday);
    }
  }

  getDatestring(date: Date) {
    const str = String(date + 'Z');
    return new Date(str).toLocaleDateString();
  }

  getTimestring(date: Date) {
    const str = String(date + 'Z');
    return new Date(str).toLocaleTimeString();
  }
}
