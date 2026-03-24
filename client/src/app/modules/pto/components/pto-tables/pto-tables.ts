import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { ColDef, GridOptions } from 'ag-grid-enterprise';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { Table } from 'app/components/table/table';
import { RequestActionsRenderer } from 'app/modules/pto/components/request-actions-renderer/request-actions-renderer';
import { RequestNameRenderer } from 'app/modules/pto/components/request-name-renderer/request-name-renderer';
import { RequestOutlookRenderer } from 'app/modules/pto/components/request-outlook-renderer/request-outlook-renderer';
import { Store } from 'app/modules/pto/services/store';
import { formatPtoDate, formatPtoTime } from 'app/modules/pto/utils/date-utils';
import { PTOEmployee } from 'app/modules/pto/viewmodels/pto-employee';
import { PTOHistory } from 'app/modules/pto/viewmodels/pto-history';
import { PTORequest } from 'app/modules/pto/viewmodels/pto-request';

@Component({
  selector: 'app-pto-tables',
  imports: [Icon, Modal, Table],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mb-5 flex flex-col">
      <div class="my-3" id="summaryTable">
        <div class="mb-1 flex items-center justify-between gap-2">
          <h3>
            YTD PTO Summary For
            <span class="text-info-700">{{ store.currentUserName() }}</span>
          </h3>
          <button
            class="btn btn-ghost btn-xs"
            type="button"
            title="Expand table"
            aria-label="Expand table"
            (click)="openFullScreenTable('summary')">
            <app-icon iconCode="open_in_full" [size]="18" />
          </button>
        </div>
        <app-table
          class="text-sm"
          [rowData]="store.employeeSummaries()"
          [columnDefs]="summaryColDef"
          [gridOptions]="denseGridOptions" />
      </div>
      <div class="my-3" id="pendingTable">
        <div class="mb-1 flex items-center justify-between gap-2">
          <h3>
            Pending PTO Requests For
            <span class="text-info-700">{{ store.currentUserName() }}</span>
          </h3>
          <button
            class="btn btn-ghost btn-xs"
            type="button"
            title="Expand table"
            aria-label="Expand table"
            (click)="openFullScreenTable('pending')">
            <app-icon iconCode="open_in_full" [size]="18" />
          </button>
        </div>
        <app-table
          class="text-sm"
          [rowData]="store.pendingRequests()"
          [columnDefs]="pendingColDef"
          [gridOptions]="denseGridOptions"
          [pinnedData]="pinnedPendingData()"
          (displayedRowsChanged)="refreshPendingFooter($event)" />
      </div>
      <div class="my-3" id="approvedTable">
        <div class="mb-1 flex items-center justify-between gap-2">
          <h3>
            Approved PTO Requests For
            <span class="text-info-700">{{ store.currentUserName() }}</span>
          </h3>
          <button
            class="btn btn-ghost btn-xs"
            type="button"
            title="Expand table"
            aria-label="Expand table"
            (click)="openFullScreenTable('approved')">
            <app-icon iconCode="open_in_full" [size]="18" />
          </button>
        </div>
        <app-table
          class="text-sm"
          [rowData]="store.approvedRequests()"
          [columnDefs]="approvedColDef"
          [gridOptions]="denseGridOptions"
          [pinnedData]="pinnedApprovedData()"
          (displayedRowsChanged)="refreshApprovedFooter($event)" />
      </div>
      <div class="my-3" id="historyTable">
        <div class="mb-1 flex items-center justify-between gap-2">
          <h3>
            Recent PTO Taken By <span class="text-info-700">{{ store.currentUserName() }}</span>
          </h3>
          <button
            class="btn btn-ghost btn-xs"
            type="button"
            title="Expand table"
            aria-label="Expand table"
            (click)="openFullScreenTable('historical')">
            <app-icon iconCode="open_in_full" [size]="18" />
          </button>
        </div>
        <app-table
          class="text-sm"
          [rowData]="store.historicalRequests()"
          [columnDefs]="historicalColDef"
          [gridOptions]="denseGridOptions"
          [pinnedData]="pinnedHistoricalData()"
          (displayedRowsChanged)="refreshHistoricalFooter($event)" />
      </div>

      <app-modal
        [(visible)]="fullScreenVisible"
        [title]="fullScreenTitle()"
        height="Full"
        width="Full"
        (closed)="selectedTable.set(null)">
        @if (selectedTable() !== null) {
          <div class="h-[78vh] min-h-0">
            <app-table
              class="text-sm"
              [rowData]="fullScreenRowData()"
              [columnDefs]="fullScreenColDef()"
              [pinnedData]="fullScreenPinnedData()"
              [gridOptions]="denseGridOptions"
              [fullScreen]="true" />
          </div>
        }
      </app-modal>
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
  fullScreenVisible = signal(false);
  selectedTable = signal<'summary' | 'pending' | 'approved' | 'historical' | null>(null);

  fullScreenTitle = computed(() => {
    switch (this.selectedTable()) {
      case 'summary':
        return `YTD PTO Summary For ${this.store.currentUserName()}`;
      case 'pending':
        return `Pending PTO Requests For ${this.store.currentUserName()}`;
      case 'approved':
        return `Approved PTO Requests For ${this.store.currentUserName()}`;
      case 'historical':
        return `Recent PTO Taken By ${this.store.currentUserName()}`;
      default:
        return '';
    }
  });

  fullScreenRowData = computed(() => {
    switch (this.selectedTable()) {
      case 'summary':
        return this.store.employeeSummaries() as unknown[];
      case 'pending':
        return this.store.pendingRequests() as unknown[];
      case 'approved':
        return this.store.approvedRequests() as unknown[];
      case 'historical':
        return this.store.historicalRequests() as unknown[];
      default:
        return [];
    }
  });

  fullScreenColDef = computed(() => {
    switch (this.selectedTable()) {
      case 'summary':
        return this.summaryColDef as ColDef<unknown>[];
      case 'pending':
        return this.pendingColDef as ColDef<unknown>[];
      case 'approved':
        return this.approvedColDef as ColDef<unknown>[];
      case 'historical':
        return this.historicalColDef as ColDef<unknown>[];
      default:
        return [];
    }
  });

  fullScreenPinnedData = computed(() => {
    switch (this.selectedTable()) {
      case 'pending':
        return this.pinnedPendingData() as unknown[];
      case 'approved':
        return this.pinnedApprovedData() as unknown[];
      case 'historical':
        return this.pinnedHistoricalData() as unknown[];
      default:
        return [];
    }
  });

  denseGridOptions: GridOptions = {
    rowHeight: 36,
    headerHeight: 36,
    groupHeaderHeight: 36,
  };

  openFullScreenTable(table: 'summary' | 'pending' | 'approved' | 'historical') {
    this.selectedTable.set(table);
    this.fullScreenVisible.set(true);
  }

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
      field: 'requestDate',
      valueFormatter: (params) => formatPtoDate(params.value as number | null | undefined),
      tooltipValueGetter: (params) => `Requested at: ${formatPtoTime(params.data?.requestDate)}`,
      headerTooltip:
        'Date when the PTO request was submitted. Hover the cell to see the exact time.',
    },
    {
      headerName: 'Start Date',
      field: 'startDate',
      valueFormatter: (params) => formatPtoDate(params.value as number | null | undefined),
      tooltipValueGetter: (params) => `Starts at: ${formatPtoTime(params.data?.startDate)}`,
      headerTooltip:
        'Date when the requested PTO event will begin. Hover over the cell to see the exact time.',
    },
    {
      headerName: 'End Date',
      field: 'endDate',
      valueFormatter: (params) => formatPtoDate(params.value as number | null | undefined),
      tooltipValueGetter: (params) => `Ends at: ${formatPtoTime(params.data?.endDate)}`,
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
      valueFormatter: (params) => formatPtoDate(params.value as number | null | undefined),
      tooltipValueGetter: (params) => `Starts at: ${formatPtoTime(params.data?.startDate)}`,
      headerTooltip:
        'Date when the approved PTO event will begin. Hover over the cell to see the exact time.',
    },
    {
      headerName: 'End Date',
      field: 'endDate',
      valueFormatter: (params) => formatPtoDate(params.value as number | null | undefined),
      tooltipValueGetter: (params) => `Ends at: ${formatPtoTime(params.data?.endDate)}`,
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
      valueFormatter: (params) => formatPtoDate(params.value as number | null | undefined),
      tooltipValueGetter: (params) => `Approved By: ${params.data?.approvedBy}`,
      headerTooltip:
        'Date when the PTO request was approved. Hover over the cell to see the approving user.',
    },
    { headerName: 'Approval Notes', field: 'approvedNotes', filter: false },
    {
      headerName: 'Actions',
      sortable: false,
      filter: false,
      minWidth: 170,
      cellRenderer: RequestOutlookRenderer,
      cellRendererParams: {
        canDelete: (request: PTORequest) =>
          request.employeeNumber === this.store.getCurrentUserEmployeeNumber(),
        onDelete: (request: PTORequest) => {
          if (request.employeeNumber !== this.store.getCurrentUserEmployeeNumber()) {
            return;
          }
          this.requestDataSelected.emit(request);
          this.managementActionSelected.emit('delete');
          this.managementFormVisible.emit(true);
        },
      },
      headerTooltip: 'Add this event to Outlook. You may also delete your own approved requests.',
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
      headerName: 'Date',
      field: 'transactionDate',
      valueFormatter: (params) => formatPtoDate(params.value as number | null | undefined),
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
