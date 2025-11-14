import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ColDef, GridApi, GridReadyEvent, ITextFilterParams } from 'ag-grid-community';
import { NewProjectsService } from '../../services/new-projects';
import { ProjectSummary } from '../../viewmodels/project-summary';

import { endOfWeek, format, parse, startOfWeek, subMonths } from 'date-fns';
import { DateRangePicker } from '../../../components/date-range-picker/date-range-picker';
import { Icon } from '../../../components/icon/icon';
import { Modal } from '../../../components/modal/modal';
import { NavBar } from '../../../components/nav-bar/nav-bar';
import { PageComponent } from '../../../components/page/page';
import { Table } from '../../../components/table/table';

type ViewState = 'Projects' | 'Proposals';

@Component({
  selector: 'app-new-projects-index',
  imports: [FormsModule, DateRangePicker, NavBar, PageComponent, Table, Icon, Modal],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar
          [pageTitle]="'New Projects/Proposals'"
          [showFeedback]="false"
          [showHelp]="false"
        />
      </ng-template>
      <div class="flex flex-col flex-auto space-y-4 py-2 px-2 h-full">
        <div class="flex justify-between">
          <div class="flex">
            <app-date-range-picker
              [startDate]="startDate()"
              [endDate]="endDate()"
              [maxDate]="maxDate()"
              (dateRangeSelected)="dateRangeSelected($event)"
            />
            <button
              (click)="exporting.set(true)"
              [disabled]="!projectsToDisplay().length"
              class="btn btn-neutral ml-2"
            >
              <app-icon iconCode="download" />
              Export
            </button>
          </div>
          <div>
            <button
              (click)="updateViewState('Projects')"
              class="btn rounded-r-none"
              [class.btn-active]="viewState() === 'Projects'"
              [class.btn-primary]="viewState() === 'Projects'"
              type="button"
              title="View Project"
            >
              Projects
            </button>
            <button
              (click)="updateViewState('Proposals')"
              class="btn rounded-l-none"
              [class.btn-active]="viewState() === 'Proposals'"
              [class.btn-primary]="viewState() === 'Proposals'"
              type="button"
              title="View Proposals"
            >
              Proposals
            </button>
          </div>
        </div>

        <app-table
          style="height: 100%; width: 100%;"
          [columnDefs]="colDefs"
          [rowData]="projectsToDisplay()"
          [defaultColumnDefs]="defaultColDef"
          [enableCellTextSelection]="true"
          [fullScreen]="true"
          [pinnedData]="footerRowData()"
          (displayedRowsChanged)="onDisplayedRowsChanged($event)"
          (gridReadyEvent)="onGridReady($event)"
        />
      </div>
    </app-page>
    <app-modal [(visible)]="exporting">
      <div class="flex items-center mb-4 gap-4">
        <app-icon iconCode="table_convert" class="text-4xl!" />
        <h2 class="text-2xl font-semibold">Export {{ viewState() }}</h2>
      </div>
      <div class="my-4 flex items-center">
        <input
          type="checkbox"
          [(ngModel)]="exportDescription"
          id="exportDescription"
          class="checkbox"
        />
        <label for="exportDescription" class="ml-2">
          Include Description (may disrupt formatting)
        </label>
      </div>
      <div class="flex justify-end">
        <button (click)="exporting.set(false)" class="btn btn-neutral flex flex-col mr-2">
          Cancel
        </button>
        <button (click)="exportAsCsv()" class="btn btn-primary flex flex-col">Export CSV</button>
      </div>
    </app-modal>
  `,
})
export default class NewProjectsIndexComponent implements OnInit {
  private readonly newProjectsService = inject(NewProjectsService);

  protected selectedDate = signal<string>(new Date().toISOString());
  protected startDate = signal<Date>(this.getMondayOfWeek(this.selectedDate()));
  protected endDate = signal<Date>(this.getFollowingSunday(this.selectedDate()));
  protected maxDate = signal<Date>(this.getFollowingSunday(new Date().toISOString()));
  protected minDate = computed(() => {
    subMonths(this.maxDate(), 3);
  });
  protected projectSummaries = signal<ProjectSummary[]>([]);
  protected projectsToDisplay = computed(() => {
    if (this.viewState() === 'Projects') {
      return this.projectSummaries().filter((x) => x.chargeType === 'R');
    } else {
      return this.projectSummaries().filter((x) => x.chargeType === 'P');
    }
  });
  protected filteredRowCount = signal<number>(0);
  protected totalContractAmount = signal<number>(0);
  protected viewState = signal<ViewState>('Projects');
  protected exporting = signal(false);
  protected exportDescription = signal(false);
  private gridApi: GridApi<ProjectSummary> | null = null;

  protected footerRowData = computed(() => [
    {
      projectManager: `Total: ${this.filteredRowCount()} rows`,
      contact: '',
      client: '',
      project: '',
      projectName: '',
      location: '',
      contract: this.totalContractAmount(),
      description: '',
      stageDate: '',
    } as ProjectSummary,
  ]);

  colDefs: ColDef<ProjectSummary>[] = [
    {
      field: 'projectManager',
      tooltipField: 'projectManager',
      filter: 'agTextColumnFilter',
      minWidth: 150,
    },
    {
      field: 'contact',
      tooltipField: 'contact',
      minWidth: 150,
    },
    {
      field: 'client',
      tooltipField: 'client',
      minWidth: 150,
    },
    {
      field: 'project',
      tooltipField: 'project',
      minWidth: 150,
    },
    {
      field: 'projectName',
      tooltipField: 'projectName',
      minWidth: 150,
    },
    {
      field: 'location',
      tooltipField: 'location',
      minWidth: 150,
    },
    {
      field: 'contract',
      tooltipField: 'contract',
      minWidth: 150,
      filter: 'agNumberColumnFilter',
      filterParams: {
        buttons: ['reset'],
      },
      valueFormatter: (params) => {
        if (params.value == null) {
          return '';
        }

        const hasDecimals = params.value % 1 !== 0;

        return new Intl.NumberFormat('en-US', {
          style: 'currency',
          currency: 'USD',
          minimumFractionDigits: hasDecimals ? 2 : 0,
          maximumFractionDigits: 2,
        }).format(params.value);
      },
    },
    {
      field: 'description',
      tooltipField: 'description',
      minWidth: 150,
    },
    {
      field: 'stageDate',
      tooltipField: 'stageDate',
      minWidth: 150,
      filter: 'agDateColumnFilter',
      valueGetter: (params) =>
        params.data?.stageDate ? parse(params.data!.stageDate, 'yyyy-MM-dd', new Date()) : '',
      valueFormatter: (params) => (params.value ? format(params.value, 'MM/dd/yyyy') : ''),
    },
  ];

  defaultColDef: ColDef<ProjectSummary> = {
    cellStyle: (params) =>
      params.node?.rowPinned === 'bottom'
        ? { fontWeight: '500', backgroundColor: '#fafafb', borderTop: '2px solid #ccc' }
        : null,
    filter: true,
    floatingFilter: true,
    filterParams: { buttons: ['reset'] } as ITextFilterParams,
    suppressHeaderMenuButton: true,
  };

  ngOnInit(): void {
    this.loadProjects();
  }

  onGridReady(event: GridReadyEvent) {
    this.gridApi = event.api;

    this.gridApi.setFilterModel({
      contract: {
        filterType: 'number',
        type: 'greaterThan',
        filter: 5000,
      },
    });
  }

  onDisplayedRowsChanged(rows: ProjectSummary[]): void {
    this.filteredRowCount.set(rows.length);
    this.totalContractAmount.set(rows.reduce((sum, row) => sum + (row.contract ?? 0), 0));
  }

  loadProjects() {
    this.newProjectsService
      .getProjectSummariesForDateRange(this.startDate(), this.endDate())
      .subscribe({
        next: (results) => {
          this.projectSummaries.set(results);
        },
      });
  }

  dateRangeSelected(range: { startDate: Date; endDate: Date }) {
    this.startDate.set(range.startDate);
    this.endDate.set(range.endDate);
    this.loadProjects();
  }

  updateViewState(state: ViewState) {
    this.viewState.set(state);
  }

  getMondayOfWeek(date: string) {
    return startOfWeek(new Date(date), { weekStartsOn: 1 });
  }

  getFollowingSunday(date: string) {
    return endOfWeek(new Date(date), { weekStartsOn: 1 });
  }

  exportAsCsv() {
    const dateRange = `${format(this.startDate(), 'MM-dd-yyyy')}_to_${format(this.endDate(), 'MM-dd-yyyy')}`;
    const fileName =
      this.viewState() === 'Projects'
        ? `NewProjects_${dateRange}.csv`
        : `NewProposals_${dateRange}.csv`;

    this.gridApi?.exportDataAsCsv({
      fileName: fileName,
      skipPinnedBottom: true,
      columnKeys: this.exportDescription()
        ? undefined
        : this.colDefs.filter((col) => col.field !== 'description').map((col) => col.field!),
    });
    this.exporting.set(false);
  }
}
