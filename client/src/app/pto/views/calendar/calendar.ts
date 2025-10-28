import { CommonModule } from '@angular/common';
import { Component, computed, inject, OnInit, signal, viewChild } from '@angular/core';
import { FullCalendarComponent, FullCalendarModule } from '@fullcalendar/angular';
import { CalendarOptions, EventInput } from '@fullcalendar/core/index.js';
import dayGridPlugin from '@fullcalendar/daygrid';
import timeGridPlugin from '@fullcalendar/timegrid';
import { Modal } from '../../../components/modal/modal';
import { CalendarRequestDetails } from '../../components/calendar-request-details/calendar-request-details';
import { CalendarTourDriver } from '../../components/calendar-tour-driver/calendar-tour-driver';
import { PtoNavBar } from '../../components/nav-bar/nav-bar';
import { Store } from '../../services/store';
import { PTOHistory } from '../../viewmodels/pto-history';
import { PTOHoliday } from '../../viewmodels/pto-holiday';
import { PTORequest } from '../../viewmodels/pto-request';

@Component({
  selector: 'app-calendar',
  imports: [
    CommonModule,
    FullCalendarModule,
    CalendarRequestDetails,
    Modal,
    PtoNavBar,
    CalendarTourDriver,
  ],
  template: `
    <div class="h-dvh flex flex-col">
      <app-pto-nav-bar id="header" (startTour)="startTour()" />

      <main class="flex flex-col flex-1 min-h-0 px-4 py-6">
        <div class="flex justify-between items-center">
          <div id="status-legend" class="flex gap-2 mt-2">
            <span class="legend-item bg-lime-500 text-green-950">Holiday</span>
            <span class="legend-item bg-blue-400 text-blue-950">Historical PTO</span>
            <span class="legend-item bg-rose-300 text-rose-950">Approved PTO</span>
            <span class="legend-item bg-zinc-400 text-zinc-950">Pending PTO</span>
          </div>

          <div id="downstream-toggle" class="flex flex-col items-center">
            <span>Include Indirect Team</span>
            <div class="flex items-center">
              <div class="tabs rounded-md border">
                <button
                  type="button"
                  class="tab rounded-l-md"
                  [class.tab-active]="!isDownstream()"
                  [class.bg-base-300]="!isDownstream()"
                  [class.bg-base-100]="isDownstream()"
                  (click)="loadDownstreamData()"
                  [disabled]="store.loadingDownstream()"
                >
                  <h3>No</h3>
                </button>
                <button
                  type="button"
                  class="tab rounded-r-md"
                  [class.tab-active]="isDownstream()"
                  [class.bg-base-300]="isDownstream()"
                  [class.bg-base-100]="!isDownstream()"
                  (click)="loadDownstreamData()"
                  [disabled]="store.loadingDownstream()"
                >
                  <h3>Yes</h3>
                </button>
              </div>
            </div>
          </div>
        </div>

        <div class="flex flex-col flex-1 min-h-0">
          <full-calendar id="calendar" class="mt-3" [options]="calendarOptions()"> </full-calendar>
        </div>
      </main>

      <app-modal [(visible)]="detailsVisible" (closed)="selectedRequest.set(null)">
        @if (detailsVisible()) {
          <app-calendar-request-details
            [requestData]="selectedRequest()"
            [requestType]="selectedRequestType()"
            (dialogClosed)="detailsVisible.set(false)"
          />
        }
      </app-modal>

      <app-calendar-tour-driver #tourDriver />
    </div>
  `,
})
export class Calendar implements OnInit {
  store = inject(Store);

  calendar = viewChild.required<FullCalendarComponent>('calendarRef');
  tourDriver = viewChild.required<CalendarTourDriver>('tourDriver');

  currentDataSet = signal<'core' | 'downstream'>('core');
  detailsVisible = signal(false);
  selectedRequest = signal<PTORequest | PTOHistory | PTOHoliday | null>(null);
  selectedRequestType = signal<'request' | 'history' | 'holiday' | null>(null);

  isDownstream = computed(() => this.currentDataSet() === 'downstream');

  private convertRequestsToEvents = (requests: PTORequest[]): EventInput[] =>
    (requests ?? []).map((request) => ({
      title: `PTO - ${request.firstName} ${request.lastName}`,
      start: this.getLocalDate(request.startDate),
      end: this.getLocalDate(request.endDate),
      backgroundColor: request.isApproved ? '#fda4af' : '#a1a1aa',
      displayEventTime: false,
      displayEventEnd: false,
      extendedProps: { request },
    }));

  private convertHistoriesToEvents = (histories: PTOHistory[]): EventInput[] =>
    (histories ?? []).map((history) => ({
      title: `Past PTO - ${history.firstName} ${history.lastName}`,
      start: history.transactionDate,
      allDay: true,
      backgroundColor: '#60a5fa',
      displayEventTime: false,
      extendedProps: { history },
    }));

  private convertHolidaysToEvents = (holidays: PTOHoliday[]): EventInput[] =>
    (holidays ?? []).map((holiday) => ({
      title: `Holiday - ${holiday.description ?? ''}`,
      start: holiday.holidayDate,
      allDay: true,
      backgroundColor: '#84cc16',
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
    this.store.loadCalendarData();
  }

  loadDownstreamData(): void {
    if (this.store.isSupervisor()) {
      if (this.currentDataSet() == 'core') {
        this.store.loadDownstreamData(this.store.currentEmployee().employeeNumber, 'self');
        this.currentDataSet.set('downstream');
      } else if (this.currentDataSet() == 'downstream') {
        this.store.loadCalendarData();
        this.currentDataSet.set('core');
      }
    } else {
      if (this.currentDataSet() == 'core') {
        this.store.impersonateCoreData(this.store.currentEmployee().supervisorNumber);
        this.currentDataSet.set('downstream');
      } else if (this.currentDataSet() == 'downstream') {
        this.store.loadCalendarData();
        this.currentDataSet.set('core');
      }
    }
  }

  getLocalDate(date: Date) {
    const localDate = new Date(String(date + 'Z')).toLocaleString();
    return new Date(localDate);
  }

  startTour(): void {
    this.tourDriver().startTour();
  }
}
