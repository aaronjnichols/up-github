import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { FullCalendarComponent, FullCalendarModule } from '@fullcalendar/angular';
import { CalendarOptions, EventInput } from '@fullcalendar/core/index.js';
import dayGridPlugin from '@fullcalendar/daygrid';
import timeGridPlugin from '@fullcalendar/timegrid';
import { Modal } from 'app/components/modal/modal';
import { PageComponent } from 'app/components/page/page';
import { CalendarRequestDetails } from 'app/modules/pto/components/calendar-request-details/calendar-request-details';
import { CalendarTourDriver } from 'app/modules/pto/components/calendar-tour-driver/calendar-tour-driver';
import { PtoNavBar } from 'app/modules/pto/components/nav-bar/nav-bar';
import { Store } from 'app/modules/pto/services/store';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTOHoliday } from 'app/modules/pto/viewmodels/pto-holiday';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';

@Component({
  selector: 'app-calendar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CalendarRequestDetails,
    CalendarTourDriver,
    FullCalendarModule,
    Modal,
    PageComponent,
    PtoNavBar,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-pto-nav-bar id="header" (startTour)="startTour()" />
      </ng-template>

      <main class="flex h-full min-h-0 flex-1 flex-col px-4 py-6">
        <div class="flex items-center justify-between">
          <div id="status-legend" class="mt-2 flex gap-2">
            <span class="legend-item bg-success-200 text-neutral">Holiday</span>
            <span class="legend-item bg-info-300 text-neutral">Historical PTO</span>
            <span class="legend-item bg-error-100 text-neutral">Approved PTO</span>
            <span class="legend-item bg-secondary-300 text-neutral">Pending PTO</span>
          </div>

          <div class="flex gap-4">
            <div id="team-events-toggle" class="flex flex-col items-center">
              <span>View Team Events</span>
              <div class="flex items-center">
                <div class="tabs rounded-md border">
                  <button
                    type="button"
                    class="tab rounded-l-md"
                    [class.tab-active]="!isDownstream()"
                    [class.bg-base-300]="!isDownstream()"
                    [class.bg-base-100]="isDownstream()"
                    (click)="loadDownstreamData()"
                    [disabled]="store.loading()">
                    <h3>No</h3>
                  </button>
                  <button
                    type="button"
                    class="tab rounded-r-md"
                    [class.tab-active]="isDownstream()"
                    [class.bg-base-300]="isDownstream()"
                    [class.bg-base-100]="!isDownstream()"
                    (click)="loadDownstreamData()"
                    [disabled]="store.loading()">
                    <h3>Yes</h3>
                  </button>
                </div>
              </div>
            </div>

            @if (this.store.isDirector()) {
              <div id="director-toggle" class="flex flex-col items-center">
                <span>View Downstream Events</span>
                <div class="flex items-center">
                  <div class="tabs rounded-md border">
                    <button
                      type="button"
                      class="tab rounded-l-md"
                      [class.tab-active]="!isDirector()"
                      [class.bg-base-300]="!isDirector()"
                      [class.bg-base-100]="isDirector()"
                      (click)="loadDirectorDownstreamData()"
                      [disabled]="store.loading()">
                      <h3>No</h3>
                    </button>
                    <button
                      type="button"
                      class="tab rounded-r-md"
                      [class.tab-active]="isDirector()"
                      [class.bg-base-300]="isDirector()"
                      [class.bg-base-100]="!isDirector()"
                      (click)="loadDirectorDownstreamData()"
                      [disabled]="store.loading()">
                      <h3>Yes</h3>
                    </button>
                  </div>
                </div>
              </div>
            }
          </div>
        </div>

        <div class="flex min-h-0 flex-1 flex-col">
          <full-calendar id="calendar" class="mt-3" [options]="calendarOptions()"> </full-calendar>
        </div>
      </main>

      <app-modal
        [(visible)]="detailsVisible"
        (closed)="selectedRequest.set(null)"
        [title]="eventTitle()">
        @if (detailsVisible()) {
          <app-calendar-request-details
            [requestData]="selectedRequest()"
            [requestType]="selectedRequestType()"
            (dialogClosed)="detailsVisible.set(false)" />
        }
      </app-modal>

      <app-calendar-tour-driver #tourDriver />
    </app-page>
  `,
})
export class Calendar implements OnInit {
  store = inject(Store);

  calendar = viewChild.required<FullCalendarComponent>('calendarRef');
  tourDriver = viewChild.required<CalendarTourDriver>('tourDriver');

  currentDataSet = signal<'core' | 'downstream' | 'director'>('core');
  detailsVisible = signal(false);
  selectedRequest = signal<PTORequest | PTOHistory | PTOHoliday | null>(null);
  selectedRequestType = signal<'request' | 'history' | 'holiday' | null>(null);

  eventTitle = computed(() => {
    const request = this.selectedRequest();
    if (!request) {
      return 'PTO Event Details';
    }
    if (this.selectedRequestType() === 'request' || this.selectedRequestType() === 'history') {
      const employee = request as PTORequest | PTOHistory;
      return 'PTO Event Details for ' + employee.firstName + ' ' + employee.lastName;
    }
    return 'Holiday Details';
  });

  isDownstream = computed(() => this.currentDataSet() === 'downstream');
  isDirector = computed(() => this.currentDataSet() === 'director');

  private convertRequestsToEvents = (requests: PTORequest[]): EventInput[] =>
    (requests ?? []).map((request) => ({
      title: `PTO - ${request.firstName} ${request.lastName}`,
      start: new Date(request.startDate),
      end: new Date(request.endDate),
      backgroundColor: request.isApproved ? '#EDD0C8' : '#B5B8C4',
      displayEventTime: false,
      displayEventEnd: false,
      extendedProps: { request },
    }));

  private convertHistoriesToEvents = (histories: PTOHistory[]): EventInput[] =>
    (histories ?? []).map((history) => ({
      title: `Past PTO - ${history.firstName} ${history.lastName}`,
      start: new Date(history.transactionDate),
      allDay: true,
      backgroundColor: '#9CCDE6',
      displayEventTime: false,
      extendedProps: { history },
    }));

  private convertHolidaysToEvents = (holidays: PTOHoliday[]): EventInput[] =>
    (holidays ?? []).map((holiday) => ({
      title: `Holiday - ${holiday.name ?? ''}`,
      start: new Date(holiday.date),
      allDay: true,
      backgroundColor: '#B0DDB0',
      displayEventTime: false,
      extendedProps: { holiday },
    }));

  private approvedEvents = computed(() =>
    this.convertRequestsToEvents(this.store.approvedRequests()),
  );
  private pendingEvents = computed(() =>
    this.convertRequestsToEvents(this.store.pendingRequests()),
  );
  private historyEvents = computed(() =>
    this.convertHistoriesToEvents(this.store.historicalRequests()),
  );
  private holidayEvents = computed(() => this.convertHolidaysToEvents(this.store.holidays()));

  private allEvents = computed(() => [
    ...this.approvedEvents(),
    ...this.pendingEvents(),
    ...this.historyEvents(),
    ...this.holidayEvents(),
  ]);

  calendarOptions = computed<CalendarOptions>(() => ({
    initialView: 'dayGridMonth',
    headerToolbar: {
      left: 'timeGridWeek,dayGridMonth',
      center: 'title',
      right: 'today prev,next',
    },
    weekends: false,
    plugins: [dayGridPlugin, timeGridPlugin],
    events: this.allEvents(),
    eventTextColor: 'black',
    height: '100%',
    eventClick: (info) => {
      const props = info.event.extendedProps ?? {};
      if (props['request']) {
        this.selectedRequest.set(props['request']);
        this.selectedRequestType.set('request');
      } else if (props['history']) {
        this.selectedRequest.set(props['history']);
        this.selectedRequestType.set('history');
      } else {
        this.selectedRequest.set(props['holiday']);
        this.selectedRequestType.set('holiday');
      }

      this.detailsVisible.set(true);
    },
  }));

  ngOnInit(): void {
    this.currentDataSet.set('core');
    this.store.loadCalendarData();
  }

  loadDownstreamData(): void {
    if (this.store.isSupervisor()) {
      if (this.currentDataSet() == 'core' || this.currentDataSet() == 'director') {
        this.store.loadDownstreamData(this.store.currentEmployee().employeeNumber, 'self');
        this.currentDataSet.set('downstream');
      } else if (this.currentDataSet() == 'downstream') {
        this.store.loadCalendarData();
        this.currentDataSet.set('core');
      }
    } else {
      if (this.currentDataSet() == 'core' || this.currentDataSet() == 'director') {
        this.store.impersonateCalendarData(this.store.currentEmployee().supervisorNumber);
        this.currentDataSet.set('downstream');
      } else if (this.currentDataSet() == 'downstream') {
        this.store.loadCalendarData();
        this.currentDataSet.set('core');
      }
    }
  }

  loadDirectorDownstreamData(): void {
    if (this.store.isDirector() || this.store.isAdmin()) {
      if (this.currentDataSet() == 'core' || this.currentDataSet() == 'downstream') {
        this.store.loadDownstreamDirectorData();
        this.currentDataSet.set('director');
      } else if (this.currentDataSet() == 'director') {
        this.store.loadCalendarData();
        this.currentDataSet.set('core');
      }
    }
  }

  startTour(): void {
    this.tourDriver().startTour();
  }
}
