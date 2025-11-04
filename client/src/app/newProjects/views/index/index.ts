import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ColDef, GridApi, GridReadyEvent, ITextFilterParams } from 'ag-grid-community';
import { NewProjectsService } from '../../services/new-projects';
import { ProjectSummary } from '../../viewmodels/project-summary';

import { endOfWeek, format, parse, startOfWeek, subMonths } from 'date-fns';
import { DateRangePicker } from '../../../components/date-range-picker/date-range-picker';
import { NavBar } from '../../../components/nav-bar/nav-bar';
import { PageComponent } from '../../../components/page/page';
import { Table } from '../../../components/table/table';

type ViewState = 'Projects' | 'Proposals';

@Component({
  selector: 'app-new-projects-index',
  imports: [FormsModule, DateRangePicker, NavBar, PageComponent, Table],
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
          <app-date-range-picker
            [startDate]="startDate()"
            [endDate]="endDate()"
            [maxDate]="maxDate()"
            (dateRangeSelected)="dateRangeSelected($event)"
          />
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
}
