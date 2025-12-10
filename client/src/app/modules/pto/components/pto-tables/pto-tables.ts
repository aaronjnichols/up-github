import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { ColDef } from 'ag-grid-community';
import { Table } from 'app/components/table/table';
import { RequestActionsRenderer } from 'app/modules/pto/components/request-actions-renderer/request-actions-renderer';
import { RequestNameRenderer } from 'app/modules/pto/components/request-name-renderer/request-name-renderer';
import { RequestOutlookRenderer } from 'app/modules/pto/components/request-outlook-renderer/request-outlook-renderer';
import { Store } from 'app/modules/pto/services/store';
import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';

@Component({
  selector: 'app-pto-tables',
  imports: [Table],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-col mb-5">
      <div class="my-5" id="summaryTable">
        <h3>
          YTD PTO Summary For
          <span class="text-info-700">{{ store.currentUserName() }}</span>
        </h3>
        <app-table class="" [rowData]="store.employeeSummaries()" [columnDefs]="summaryColDef" />
      </div>
      <div class="my-5" id="pendingTable">
        <h3>
          Pending PTO Requests For <span class="text-info-700">{{ store.currentUserName() }}</span>
        </h3>
        <app-table
          class=""
          [rowData]="store.pendingRequests()"
          [columnDefs]="pendingColDef"
          [pinnedData]="pinnedPendingData()"
          (displayedRowsChanged)="refreshPendingFooter($event)"
        />
      </div>
      <div class="my-5" id="approvedTable">
        <h3>
          Approved PTO Requests For
          <span class="text-info-700">{{ store.currentUserName() }}</span>
        </h3>
        <app-table
          class=""
          [rowData]="store.approvedRequests()"
          [columnDefs]="approvedColDef"
          [pinnedData]="pinnedApprovedData()"
          (displayedRowsChanged)="refreshApprovedFooter($event)"
        />
      </div>
      <div class="my-5" id="historyTable">
        <h3>
          Recent PTO Taken By <span class="text-info-700">{{ store.currentUserName() }}</span>
        </h3>
        <app-table
          class=""
          [rowData]="store.historicalRequests()"
          [columnDefs]="historicalColDef"
          [pinnedData]="pinnedHistoricalData()"
          (displayedRowsChanged)="refreshHistoricalFooter($event)"
        />
      </div>
    </div>
  `,
})
export class PTOTables {
  store = inject(Store);

  selectedRequestData = input<PTORequest | null>(null);

  managementActionSelected = output<'approve' | 'deny' | 'delete' | 'null'>();
  managementFormVisible = output<boolean>();
  requestDataSelected = output<PTORequest>();
  requestFormVisible = output<boolean>();
  requestDetailsVisible = output<boolean>();

  pinnedPendingData = signal<PTORequest[]>([]);
  pinnedApprovedData = signal<PTORequest[]>([]);
  pinnedHistoricalData = signal<PTOHistory[]>([]);

  summaryColDef: ColDef<PTOEmployee>[] = [
    {
      headerName: 'Name',
      field: 'firstName',
      valueGetter: (params) => params.data?.firstName + ' ' + params.data?.lastName,
      tooltipValueGetter: (params) => `Office: ${params.data?.office}`,
      headerTooltip:
        'Data shown in this table is refreshed nightly from Deltek Vision. There may be some differences from the bi-weekly Time Analysis report.',
    },
    {
      headerName: 'Balance (Hourly)',
      field: 'ptoBalance',
      filter: false,
      headerTooltip: 'Remaining PTO Balance - for hourly staff use.',
    },
    {
      headerName: 'Standard PTO',
      field: 'ytdptoStandard',
      filter: false,
      headerTooltip:
        'Total hours of standard PTO taken this year. Includes typical time off such as vacations and sick leave.',
    },
    {
      headerName: 'Other PTO',
      field: 'ytdptoOther',
      filter: false,
      headerTooltip:
        'Total hours of non-standard PTO taken this year. Includes standard/floating holidays, bereavement leave, jury duty.',
    },
    {
      headerName: 'Scheduled',
      field: 'ptoScheduled',
      filter: false,
      headerTooltip: 'Upcoming PTO hrs that have been approved, but not yet taken.',
    },
    {
      headerName: 'Used + Scheduled',
      field: 'ptoUsedAndScheduled',
      filter: false,
      headerTooltip: 'Total PTO hrs used and scheduled.',
    },
    {
      headerName: 'Util Target',
      field: 'utilizationTarget',
      filter: false,
      valueFormatter: (params) => (params.value * 100).toFixed(2).toString() + '%',
      headerTooltip: 'Personal utilization target %.',
    },
    {
      headerName: 'Util Actual',
      field: 'utilizationActual',
      filter: false,
      valueFormatter: (params) => (params.value * 100).toFixed(2).toString() + '%',
      headerTooltip: 'Current, calculated utilization %.',
    },
    {
      headerName: 'Util Delta',
      field: 'utilizationDelta',
      filter: false,
      cellClassRules: {
        'bg-green-100 text-green-800': (params) => params.value > 0.0049,
        'bg-yellow-100 text-yellow-800': (params) => params.value > -0.05 && params.value < -0.0049,
        'bg-orange-300 text-orange-800': (params) => params.value <= -0.05,
      },
      valueFormatter: (params) => (params.value * 100).toFixed(2).toString() + ' %',
      headerTooltip:
        'Difference between target and actual utilization %. Met or surpassed goals will show as positive number, undermet goals will show as negative. See the legend above for color coding.',
    },
  ];

  pendingColDef: ColDef<PTORequest>[] = [
    {
      headerName: 'Name',
      field: 'firstName',
      cellRenderer: RequestNameRenderer,
      cellRendererParams: {
        onClick: (request: PTORequest) => {
          this.requestDataSelected.emit(request);
          this.requestFormVisible.emit(true);
        },
      },
      headerTooltip: 'Click on the name in this column to edit the PTO request details.',
    },
    {
      headerName: 'Request Date',
      field: 'requestDateUnix',
      valueFormatter: (params) => (params.value ? new Date(params.value).toLocaleDateString() : ''),
      tooltipValueGetter: (params) =>
        `Requested at: ${new Date(params.data!.requestDateUnix!).toLocaleTimeString()}`,
      headerTooltip:
        'Date when the PTO request was submitted. Hover the cell to see the exact time.',
    },
    {
      headerName: 'Start Date',
      field: 'startDateUnix',
      valueFormatter: (params) => (params.value ? new Date(params.value).toLocaleDateString() : ''),
      tooltipValueGetter: (params) =>
        `Starts at: ${new Date(params.data!.startDateUnix!).toLocaleTimeString()}`,
      headerTooltip:
        'Date when the requested PTO event will begin. Hover over the cell to see the exact time.',
    },
    {
      headerName: 'End Date',
      field: 'endDateUnix',
      valueFormatter: (params) => (params.value ? new Date(params.value).toLocaleDateString() : ''),
      tooltipValueGetter: (params) =>
        `Ends at: ${new Date(params.data!.endDateUnix!).toLocaleTimeString()}`,
      headerTooltip:
        'Date when the requested PTO event will end. Hover over the cell to see the exact time.',
    },
    {
      headerName: 'Scheduled Hrs',
      field: 'totalHours',
      filter: false,
      headerTooltip:
        'Length of the PTO event defined in work hours. Does not include weekends or standard holidays.',
    },
    { headerName: 'Notes', field: 'employeeNotes', sortable: false },
    {
      headerName: 'Manage',
      sortable: false,
      filter: false,
      minWidth: 250,
      cellRenderer: RequestActionsRenderer,
      cellRendererParams: {
        onApprove: (request: PTORequest) => {
          this.requestDataSelected.emit(request);
          this.managementActionSelected.emit('approve');
          this.managementFormVisible.emit(true);
        },
        onDeny: (request: PTORequest) => {
          this.requestDataSelected.emit(request);
          this.managementActionSelected.emit('deny');
          this.managementFormVisible.emit(true);
        },
        onDelete: (request: PTORequest) => {
          this.requestDataSelected.emit(request);
          this.managementActionSelected.emit('delete');
          this.managementFormVisible.emit(true);
        },
      },
      headerTooltip: 'These actions allow for management of pending PTO requests.',
    },
  ];

  approvedColDef: ColDef<PTORequest>[] = [
    {
      headerName: 'Name',
      field: 'firstName',
      cellRenderer: RequestNameRenderer,
      cellRendererParams: {
        onClick: (request: PTORequest) => {
          this.requestDataSelected.emit(request);
          this.requestDetailsVisible.emit(true);
        },
      },
      headerTooltip:
        'Click on the name in this column to view the PTO request details. File attachments can be downloaded from this window.',
    },
    {
      headerName: 'Start Date',
      field: 'startDate',
      valueFormatter: (params) => (params.value ? new Date(params.value).toLocaleDateString() : ''),
      tooltipValueGetter: (params) =>
        `Starts at: ${new Date(params.data!.startDateUnix!).toLocaleTimeString()}`,
      headerTooltip:
        'Date when the approved PTO event will begin. Hover over the cell to see the exact time.',
    },
    {
      headerName: 'End Date',
      field: 'endDate',
      valueFormatter: (params) => (params.value ? new Date(params.value).toLocaleDateString() : ''),
      tooltipValueGetter: (params) =>
        `Ends at: ${new Date(params.data!.endDateUnix!).toLocaleTimeString()}`,
      headerTooltip:
        'Date when the approved PTO event will end. Hover over the cell to see the exact time.',
    },
    {
      headerName: 'Scheduled Hrs',
      field: 'totalHours',
      filter: false,
      headerTooltip:
        'Length of the PTO event defined in work hours. Does not include weekends or standard holidays.',
    },
    { headerName: 'Notes', field: 'employeeNotes', sortable: false },
    {
      headerName: 'Approved Date',
      field: 'approvedDate',
      valueFormatter: (params) => (params.value ? new Date(params.value).toLocaleDateString() : ''),
      tooltipValueGetter: (params) => `Approved By: ${params.data?.approvedBy}`,
      headerTooltip:
        'Date when the PTO request was approved. Hover over the cell to see the approving user.',
    },
    { headerName: 'Approval Notes', field: 'approvedNotes', filter: false },
    {
      headerName: 'Add To Calendar',
      sortable: false,
      filter: false,
      cellRenderer: RequestOutlookRenderer,
      headerTooltip: 'Add this event to your Outlook calendar.',
    },
  ];

  historicalColDef: ColDef<PTOHistory>[] = [
    {
      headerName: 'Name',
      field: 'firstName',
      valueGetter: (params) =>
        params.data?.lastName === undefined
          ? params.data?.firstName + ''
          : params.data.firstName + ' ' + params.data.lastName,
      headerTooltip: 'The data within this table has been verified by Vision timesheet data.',
    },
    {
      headerName: 'Date (Week of)',
      field: 'transactionDate',
      valueFormatter: (params) => (params.value ? new Date(params.value).toLocaleDateString() : ''),
    },
    {
      headerName: 'Vacation/Sick',
      field: 'ptoStandard',
      filter: false,
      valueFormatter: (params) => params.value.toFixed(1),
      headerTooltip:
        'Hours of standard PTO taken during this PTO event. Includes typical time off such as vacations and sick leave.',
    },
    {
      headerName: 'Holiday/Other',
      field: 'ptoOther',
      filter: false,
      valueFormatter: (params) => params.value.toFixed(1),
      headerTooltip:
        'Hours of non-standard PTO taken during this PTO event. Includes standard/floating holidays, bereavement leave, jury duty.',
    },
    { headerName: 'Notes', field: 'timesheetComment', sortable: false },
  ];

  refreshApprovedFooter(displayedRows: PTORequest[]) {
    if (displayedRows.length === 0) {
      this.pinnedApprovedData.set([]);
      return;
    }

    const total: Partial<PTORequest> = {
      firstName: 'Total Hours: ',
      totalHours: 0,
    };

    displayedRows.forEach((x) => {
      total.totalHours! += x.totalHours;
    });

    this.pinnedApprovedData.set([total as PTORequest]);
  }

  refreshPendingFooter(displayedRows: PTORequest[]) {
    if (displayedRows.length === 0) {
      this.pinnedPendingData.set([]);
      return;
    }

    const total: Partial<PTORequest> = {
      firstName: 'Total Hours: ',
      totalHours: 0,
    };

    displayedRows.forEach((x) => {
      total.totalHours! += x.totalHours;
    });

    this.pinnedPendingData.set([total as PTORequest]);
  }

  refreshHistoricalFooter(displayedRows: PTOHistory[]) {
    if (displayedRows.length === 0) {
      this.pinnedHistoricalData.set([]);
      return;
    }

    const total: Partial<PTOHistory> = {
      firstName: 'Total Hours: ',
      ptoStandard: 0,
      ptoOther: 0,
    };

    displayedRows.forEach((x) => {
      total.ptoStandard! += x.ptoStandard;
      total.ptoOther! += x.ptoOther;
    });

    this.pinnedHistoricalData.set([total as PTOHistory]);
  }
}
