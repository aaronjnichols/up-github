import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ColDef, GridApi, GridReadyEvent, ITextFilterParams } from 'ag-grid-community';
import { NewProjectsService } from 'app/modules/newProjects/services/new-projects';
import {
  ProjectSummary,
  ProjectSummaryWithProfitCenter,
} from 'app/modules/newProjects/viewmodels/project-summary';

import { DateRangePicker } from 'app/components/date-range-picker/date-range-picker';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { NavBar } from 'app/components/nav-bar/nav-bar';
import { PageComponent } from 'app/components/page/page';
import { Table } from 'app/components/table/table';
import { LevelFilter } from 'app/modules/newProjects/components/level-filter';
import { OrgCodeFilter } from 'app/modules/newProjects/components/org-code-filter';
import {
  OrgLevel,
  OrgLevelCode,
  OrgLevelNumber,
} from 'app/modules/newProjects/viewmodels/org-code';
import { FlattenedOrgCode } from 'app/modules/newProjects/viewmodels/org-code-flattened';
import { OrgCodeNode } from 'app/modules/newProjects/viewmodels/org-code-node';
import { CacheKeys, CacheService } from 'app/services/cache/cache-service';
import { endOfWeek, format, parse, startOfWeek, subMonths } from 'date-fns';

type ViewState = 'Projects' | 'Proposals';

@Component({
  selector: 'app-new-projects-index',
  imports: [
    FormsModule,
    DateRangePicker,
    NavBar,
    PageComponent,
    Table,
    Icon,
    Modal,
    OrgCodeFilter,
    LevelFilter,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar
          [pageTitle]="'New Projects/Proposals'"
          [showFeedback]="false"
          [showHelp]="false"
        />
      </ng-template>
      <div class="flex flex-col flex-auto space-y-2 py-2 px-2 h-full">
        <div class="flex justify-between">
          <div class="flex flex-wrap items-center gap-2">
            <app-date-range-picker
              [startDate]="startDate()"
              [endDate]="endDate()"
              [maxDate]="maxDate()"
              (dateRangeSelected)="dateRangeSelected($event)"
            />
            <button
              (click)="exporting.set(true)"
              [disabled]="!projectsToDisplay().length"
              class="btn btn-neutral btn-sm ml-2"
            >
              <app-icon iconCode="download" />
              Export
            </button>
            <button
              (click)="filteringByProfitCenter.set(true)"
              [disabled]="!orgCodeHierarchy().length"
              class="btn btn-soft btn-sm"
              type="button"
            >
              Filter by Profit Center
              @if (selectedOrgCodes().length) {
                <span class="badge badge-xs badge-info">{{ selectedOrgCodes().length }}</span>
              }
            </button>
            @for (orgLevel of orgLevels(); track orgLevel.level) {
              <button
                (click)="filterByOrgLevel(orgLevel.level)"
                class="btn btn-soft btn-sm"
                type="button"
              >
                Filter By {{ orgLevel.label }}
                @if (orgLevel.level === 1 && selectedLevelOneOrgCodes().length) {
                  <span class="badge badge-xs badge-info">{{
                    selectedLevelOneOrgCodes().length
                  }}</span>
                }
                @if (orgLevel.level === 2 && selectedLevelTwoOrgCodes().length) {
                  <span class="badge badge-xs badge-info">{{
                    selectedLevelTwoOrgCodes().length
                  }}</span>
                }
                @if (orgLevel.level === 3 && selectedLevelThreeOrgCodes().length) {
                  <span class="badge badge-xs badge-info">{{
                    selectedLevelThreeOrgCodes().length
                  }}</span>
                }
                @if (orgLevel.level === 4 && selectedLevelFourOrgCodes().length) {
                  <span class="badge badge-xs badge-info">{{
                    selectedLevelFourOrgCodes().length
                  }}</span>
                }
                @if (orgLevel.level === 5 && selectedLevelFiveOrgCodes().length) {
                  <span class="badge badge-xs badge-info">{{
                    selectedLevelFiveOrgCodes().length
                  }}</span>
                }
              </button>
            }
          </div>
          <div class="flex">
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

        @if (flattenedOrgCodes().length) {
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
        } @else {
          <div class="flex flex-col flex-auto justify-center items-center">
            <span class="loading loading-spinner loading-xl"></span>
          </div>
        }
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
    @if (orgCodeHierarchy().length) {
      <app-org-code-filter
        [(visible)]="filteringByProfitCenter"
        [orgCodeHierarchy]="orgCodeHierarchy()"
        [selectedOrgCodes]="selectedOrgCodes()"
        (cleared)="clearOrgCodeFilter()"
        (saved)="saveOrgCodeFilter($event)"
      />
    }
    <app-level-filter
      [(visible)]="filteringByLevelOne"
      [title]="levelOneLabel()"
      [orgCodes]="levelOneOrgLevelCodes()"
      [selectedOrgCodes]="selectedLevelOneOrgCodes()"
      (cleared)="clearSelectedLevelOrgCodes(1)"
      (closed)="filteringByLevelOne.set(false)"
      (saved)="saveSelectedLevelOrgCodes(1, $event)"
    />
    <app-level-filter
      [(visible)]="filteringByLevelTwo"
      [title]="levelTwoLabel()"
      [orgCodes]="levelTwoOrgLevelCodes()"
      [selectedOrgCodes]="selectedLevelTwoOrgCodes()"
      (cleared)="clearSelectedLevelOrgCodes(2)"
      (closed)="filteringByLevelTwo.set(false)"
      (saved)="saveSelectedLevelOrgCodes(2, $event)"
    />
    <app-level-filter
      [(visible)]="filteringByLevelThree"
      [title]="levelThreeLabel()"
      [orgCodes]="levelThreeOrgLevelCodes()"
      [selectedOrgCodes]="selectedLevelThreeOrgCodes()"
      (cleared)="clearSelectedLevelOrgCodes(3)"
      (closed)="filteringByLevelThree.set(false)"
      (saved)="saveSelectedLevelOrgCodes(3, $event)"
    />
    <app-level-filter
      [(visible)]="filteringByLevelFour"
      [title]="levelFourLabel()"
      [orgCodes]="levelFourOrgLevelCodes()"
      [selectedOrgCodes]="selectedLevelFourOrgCodes()"
      (cleared)="clearSelectedLevelOrgCodes(4)"
      (closed)="filteringByLevelFour.set(false)"
      (saved)="saveSelectedLevelOrgCodes(4, $event)"
    />
    <app-level-filter
      [(visible)]="filteringByLevelFive"
      [title]="levelFiveLabel()"
      [orgCodes]="levelFiveOrgLevelCodes()"
      [selectedOrgCodes]="selectedLevelFiveOrgCodes()"
      (cleared)="clearSelectedLevelOrgCodes(5)"
      (closed)="filteringByLevelFive.set(false)"
      (saved)="saveSelectedLevelOrgCodes(5, $event)"
    />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class NewProjectsIndexComponent implements OnInit {
  private readonly cacheService = inject(CacheService);
  private readonly newProjectsService = inject(NewProjectsService);

  protected selectedDate = signal<string>(new Date().toISOString());
  protected startDate = signal<Date>(this.getMondayOfWeek(this.selectedDate()));
  protected endDate = signal<Date>(this.getFollowingSunday(this.selectedDate()));
  protected maxDate = signal<Date>(this.getFollowingSunday(new Date().toISOString()));
  protected minDate = computed(() => {
    subMonths(this.maxDate(), 3);
  });
  protected filteringByProfitCenter = signal<boolean>(false);
  protected filteringByLevelOne = signal<boolean>(false);
  protected filteringByLevelTwo = signal<boolean>(false);
  protected filteringByLevelThree = signal<boolean>(false);
  protected filteringByLevelFour = signal<boolean>(false);
  protected filteringByLevelFive = signal<boolean>(false);
  protected levelOneOrgCodes = signal<FlattenedOrgCode[]>([]);
  protected levelTwoOrgCodes = signal<FlattenedOrgCode[]>([]);
  protected levelThreeOrgCodes = signal<FlattenedOrgCode[]>([]);
  protected levelFourOrgCodes = signal<FlattenedOrgCode[]>([]);
  protected levelFiveOrgCodes = signal<FlattenedOrgCode[]>([]);
  protected levelOneOrgLevelCodes = signal<OrgLevelCode[]>([]);
  protected levelTwoOrgLevelCodes = signal<OrgLevelCode[]>([]);
  protected levelThreeOrgLevelCodes = signal<OrgLevelCode[]>([]);
  protected levelFourOrgLevelCodes = signal<OrgLevelCode[]>([]);
  protected levelFiveOrgLevelCodes = signal<OrgLevelCode[]>([]);
  protected selectedLevelOneOrgCodes = signal<OrgLevelCode[]>([]);
  protected selectedLevelTwoOrgCodes = signal<OrgLevelCode[]>([]);
  protected selectedLevelThreeOrgCodes = signal<OrgLevelCode[]>([]);
  protected selectedLevelFourOrgCodes = signal<OrgLevelCode[]>([]);
  protected selectedLevelFiveOrgCodes = signal<OrgLevelCode[]>([]);
  protected orgCodeHierarchy = signal<OrgCodeNode[]>([]);
  protected flattenedOrgCodes = signal<FlattenedOrgCode[]>([]);
  protected selectedOrgCodes = signal<FlattenedOrgCode[]>([]);
  protected projectSummaries = signal<ProjectSummaryWithProfitCenter[]>([]);
  protected projectsToDisplay = computed(() => {
    let projectSummaries = this.projectSummaries();
    const selectedProfitCenterIds = this.selectedOrgCodes().map((x) => x.fullCode);

    if (selectedProfitCenterIds.length) {
      projectSummaries = projectSummaries.filter((project) =>
        selectedProfitCenterIds.includes(project.profitCenter),
      );
    }
    const selectedLevelOneOrgCodes = this.selectedLevelOneOrgCodes().map((x) => x.code);
    if (selectedLevelOneOrgCodes.length) {
      projectSummaries = projectSummaries.filter(
        (project) => project.level1Code && selectedLevelOneOrgCodes.includes(project.level1Code),
      );
    }
    const selectedLevelTwoOrgCodes = this.selectedLevelTwoOrgCodes().map((x) => x.code);
    if (selectedLevelTwoOrgCodes.length) {
      projectSummaries = projectSummaries.filter(
        (project) => project.level2Code && selectedLevelTwoOrgCodes.includes(project.level2Code),
      );
    }
    const selectedLevelThreeOrgCodes = this.selectedLevelThreeOrgCodes().map((x) => x.code);
    if (selectedLevelThreeOrgCodes.length) {
      projectSummaries = projectSummaries.filter(
        (project) => project.level3Code && selectedLevelThreeOrgCodes.includes(project.level3Code),
      );
    }
    const selectedLevelFourOrgCodes = this.selectedLevelFourOrgCodes().map((x) => x.code);
    if (selectedLevelFourOrgCodes.length) {
      projectSummaries = projectSummaries.filter(
        (project) => project.level4Code && selectedLevelFourOrgCodes.includes(project.level4Code),
      );
    }
    const selectedLevelFiveOrgCodes = this.selectedLevelFiveOrgCodes().map((x) => x.code);
    if (selectedLevelFiveOrgCodes.length) {
      projectSummaries = projectSummaries.filter(
        (project) => project.level5Code && selectedLevelFiveOrgCodes.includes(project.level5Code),
      );
    }

    if (this.viewState() === 'Projects') {
      return projectSummaries.filter((x) => x.chargeType === 'R');
    } else {
      return projectSummaries.filter((x) => x.chargeType === 'P');
    }
  });
  protected filteredRowCount = signal<number>(0);
  protected totalContractAmount = signal<number>(0);
  protected viewState = signal<ViewState>('Projects');
  protected exporting = signal(false);
  protected exportDescription = signal(false);
  protected orgFilterUpdated = signal<boolean>(false);
  protected orgLevels = signal<OrgLevel[]>([]);
  protected levelOneLabel = computed(() => {
    return this.orgLevels().find((x) => x.level === 1)?.label || 'Level 1';
  });
  protected levelTwoLabel = computed(() => {
    return this.orgLevels().find((x) => x.level === 2)?.label || 'Level 2';
  });
  protected levelThreeLabel = computed(() => {
    return this.orgLevels().find((x) => x.level === 3)?.label || 'Level 3';
  });
  protected levelFourLabel = computed(() => {
    return this.orgLevels().find((x) => x.level === 4)?.label || 'Level 4';
  });
  protected levelFiveLabel = computed(() => {
    return this.orgLevels().find((x) => x.level === 5)?.label || 'Level 5';
  });
  private gridApi: GridApi<ProjectSummary> | null = null;

  protected footerRowData = computed(() => [
    {
      level1: `Total: ${this.filteredRowCount()} rows`,
      projectManager: '',
      contact: '',
      client: '',
      project: '',
      projectName: '',
      location: '',
      contract: this.totalContractAmount(),
      description: '',
      stageDate: '',
    } as ProjectSummaryWithProfitCenter,
  ]);

  colDefs: ColDef<ProjectSummaryWithProfitCenter>[] = [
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
    this.newProjectsService.getFlattenedOrgCodes().subscribe({
      next: (flattenedOrgCodes) => {
        const uniqueLevels = new Map<OrgLevelNumber, string>();

        const levelOneOrgCodes: FlattenedOrgCode[] = [];
        const levelTwoOrgCodes: FlattenedOrgCode[] = [];
        const levelThreeOrgCodes: FlattenedOrgCode[] = [];
        const levelFourOrgCodes: FlattenedOrgCode[] = [];
        const levelFiveOrgCodes: FlattenedOrgCode[] = [];

        flattenedOrgCodes.forEach((x) => {
          uniqueLevels.set(x.level, x.levelLabel);
          if (x.level === 1) {
            levelOneOrgCodes.push(x);
          }
          if (x.level === 2) {
            levelTwoOrgCodes.push(x);
          }
          if (x.level === 3) {
            levelThreeOrgCodes.push(x);
          }
          if (x.level === 4) {
            levelFourOrgCodes.push(x);
          }
          if (x.level === 5) {
            levelFiveOrgCodes.push(x);
          }
        });

        this.levelOneOrgCodes.set(levelOneOrgCodes.sort((a, b) => a.name.localeCompare(b.name)));
        this.levelTwoOrgCodes.set(levelTwoOrgCodes.sort((a, b) => a.name.localeCompare(b.name)));
        this.levelThreeOrgCodes.set(
          levelThreeOrgCodes.sort((a, b) => a.name.localeCompare(b.name)),
        );
        this.levelFourOrgCodes.set(levelFourOrgCodes.sort((a, b) => a.name.localeCompare(b.name)));
        this.levelFiveOrgCodes.set(levelFiveOrgCodes.sort((a, b) => a.name.localeCompare(b.name)));

        this.levelOneOrgLevelCodes.set(this.getOrgLevelCodes(1));
        this.levelTwoOrgLevelCodes.set(this.getOrgLevelCodes(2));
        this.levelThreeOrgLevelCodes.set(this.getOrgLevelCodes(3));
        this.levelFourOrgLevelCodes.set(this.getOrgLevelCodes(4));
        this.levelFiveOrgLevelCodes.set(this.getOrgLevelCodes(5));

        const sortedOrgLevels = Array.from(uniqueLevels.entries()).sort((a, b) => a[0] - b[0]);
        this.orgLevels.set(sortedOrgLevels.map(([level, label]) => ({ level, label })));
        const orgLevelColumns: ColDef<ProjectSummaryWithProfitCenter>[] = [];

        for (let index = 0; index < sortedOrgLevels.length; index++) {
          const level = index + 1;
          orgLevelColumns.push({
            headerName: sortedOrgLevels[index][1],
            field: `level${level}` as keyof ProjectSummaryWithProfitCenter,
            minWidth: 100,
            width: 150,
            tooltipField: `level${level}` as keyof ProjectSummaryWithProfitCenter,
          });
        }

        this.colDefs = [...orgLevelColumns, ...this.colDefs];
        this.flattenedOrgCodes.set(flattenedOrgCodes);
        this.loadProjects();
        const cachedSelectedOrgCodes = this.cacheService.retrieve<string[]>(
          CacheKeys.NewProjectsSelectedProfitCenters,
        );

        if (cachedSelectedOrgCodes && cachedSelectedOrgCodes.length) {
          this.updateSelectedOrgCodes(flattenedOrgCodes, cachedSelectedOrgCodes);
        }

        this.loadOrgLevelFilters();
      },
      error: () => {
        // Even though the org codes failed to load, we can still load the projects.
        this.loadProjects();
      },
    });
    this.newProjectsService.getOrgCodeHierarchy().subscribe({
      next: (orgCodeHierarchy) => {
        this.orgCodeHierarchy.set(orgCodeHierarchy);
      },
    });
  }

  updateSelectedOrgCodes(flattenedOrgCodes: FlattenedOrgCode[], selectedOrgCodeIds: string[]) {
    const selectedOrgCodes = flattenedOrgCodes.filter((x) =>
      selectedOrgCodeIds.includes(x.fullCode),
    );
    this.selectedOrgCodes.set(selectedOrgCodes);
  }

  getOrgLevelCodes(level: OrgLevelNumber): OrgLevelCode[] {
    let orgCodes: FlattenedOrgCode[] = [];

    switch (level) {
      case 1:
        orgCodes = this.levelOneOrgCodes();
        break;
      case 2:
        orgCodes = this.levelTwoOrgCodes();
        break;
      case 3:
        orgCodes = this.levelThreeOrgCodes();
        break;
      case 4:
        orgCodes = this.levelFourOrgCodes();
        break;
      case 5:
        orgCodes = this.levelFiveOrgCodes();
        break;
    }

    const orgCodeMap = new Map<string, string>();

    orgCodes.forEach((x) => {
      orgCodeMap.set(x.code, x.name);
    });

    return Array.from(orgCodeMap.entries()).map(([code, name]) => ({ code, label: name }));
  }

  loadOrgLevelFilters() {
    const cachedLevelOneOrgCodes = this.cacheService.retrieve<OrgLevelCode[]>(
      CacheKeys.NewProjectsLevelOneOrgCodes,
    );

    this.selectedLevelOneOrgCodes.set(cachedLevelOneOrgCodes ?? []);

    const cachedLevelTwoOrgCodes = this.cacheService.retrieve<OrgLevelCode[]>(
      CacheKeys.NewProjectsLevelTwoOrgCodes,
    );
    this.selectedLevelTwoOrgCodes.set(cachedLevelTwoOrgCodes ?? []);

    const cachedLevelThreeOrgCodes = this.cacheService.retrieve<OrgLevelCode[]>(
      CacheKeys.NewProjectsLevelThreeOrgCodes,
    );
    this.selectedLevelThreeOrgCodes.set(cachedLevelThreeOrgCodes ?? []);

    const cachedLevelFourOrgCodes = this.cacheService.retrieve<OrgLevelCode[]>(
      CacheKeys.NewProjectsLevelFourOrgCodes,
    );
    this.selectedLevelFourOrgCodes.set(cachedLevelFourOrgCodes ?? []);

    const cachedLevelFiveOrgCodes = this.cacheService.retrieve<OrgLevelCode[]>(
      CacheKeys.NewProjectsLevelFiveOrgCodes,
    );
    this.selectedLevelFiveOrgCodes.set(cachedLevelFiveOrgCodes ?? []);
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

  clearOrgCodeFilter() {
    this.cacheService.store(CacheKeys.NewProjectsSelectedProfitCenters, []);
    this.updateSelectedOrgCodes(this.flattenedOrgCodes(), []);
    this.filteringByProfitCenter.set(false);
  }

  saveOrgCodeFilter(selectedOrgCodeIds: string[]) {
    this.cacheService.store(CacheKeys.NewProjectsSelectedProfitCenters, selectedOrgCodeIds);
    this.updateSelectedOrgCodes(this.flattenedOrgCodes(), selectedOrgCodeIds);
    this.filteringByProfitCenter.set(false);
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

  filterByOrgLevel(level: OrgLevelNumber) {
    switch (level) {
      case 1:
        this.filteringByLevelOne.set(!this.filteringByLevelOne());
        break;
      case 2:
        this.filteringByLevelTwo.set(!this.filteringByLevelTwo());
        break;
      case 3:
        this.filteringByLevelThree.set(!this.filteringByLevelThree());
        break;
      case 4:
        this.filteringByLevelFour.set(!this.filteringByLevelFour());
        break;
      case 5:
        this.filteringByLevelFive.set(!this.filteringByLevelFive());
        break;
    }
  }

  clearSelectedLevelOrgCodes(level: OrgLevelNumber) {
    switch (level) {
      case 1:
        this.filteringByLevelOne.set(false);
        this.cacheService.store(CacheKeys.NewProjectsLevelOneOrgCodes, []);
        this.selectedLevelOneOrgCodes.set([]);
        break;
      case 2:
        this.filteringByLevelTwo.set(false);
        this.cacheService.store(CacheKeys.NewProjectsLevelTwoOrgCodes, []);
        this.selectedLevelTwoOrgCodes.set([]);
        break;
      case 3:
        this.filteringByLevelThree.set(false);
        this.cacheService.store(CacheKeys.NewProjectsLevelThreeOrgCodes, []);
        this.selectedLevelThreeOrgCodes.set([]);
        break;
      case 4:
        this.filteringByLevelFour.set(false);
        this.cacheService.store(CacheKeys.NewProjectsLevelFourOrgCodes, []);
        this.selectedLevelFourOrgCodes.set([]);
        break;
      case 5:
        this.filteringByLevelFive.set(false);
        this.cacheService.store(CacheKeys.NewProjectsLevelFiveOrgCodes, []);
        this.selectedLevelFiveOrgCodes.set([]);
        break;
    }
  }

  saveSelectedLevelOrgCodes(level: OrgLevelNumber, selectedOrgLevelCodes: OrgLevelCode[]) {
    switch (level) {
      case 1:
        this.filteringByLevelOne.set(false);
        this.cacheService.store(CacheKeys.NewProjectsLevelOneOrgCodes, selectedOrgLevelCodes);
        this.selectedLevelOneOrgCodes.set(selectedOrgLevelCodes);
        break;
      case 2:
        this.filteringByLevelTwo.set(false);
        this.cacheService.store(CacheKeys.NewProjectsLevelTwoOrgCodes, selectedOrgLevelCodes);
        this.selectedLevelTwoOrgCodes.set(selectedOrgLevelCodes);
        break;
      case 3:
        this.filteringByLevelThree.set(false);
        this.cacheService.store(CacheKeys.NewProjectsLevelThreeOrgCodes, selectedOrgLevelCodes);
        this.selectedLevelThreeOrgCodes.set(selectedOrgLevelCodes);
        break;
      case 4:
        this.filteringByLevelFour.set(false);
        this.cacheService.store(CacheKeys.NewProjectsLevelFourOrgCodes, selectedOrgLevelCodes);
        this.selectedLevelFourOrgCodes.set(selectedOrgLevelCodes);
        break;
      case 5:
        this.filteringByLevelFive.set(false);
        this.cacheService.store(CacheKeys.NewProjectsLevelFiveOrgCodes, selectedOrgLevelCodes);
        this.selectedLevelFiveOrgCodes.set(selectedOrgLevelCodes);
        break;
    }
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
