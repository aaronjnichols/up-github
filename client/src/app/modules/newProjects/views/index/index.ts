import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
  Signal,
  WritableSignal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  ColDef,
  ColumnState,
  GridApi,
  GridOptions,
  GridReadyEvent,
  ITextFilterParams,
} from 'ag-grid-community';
import { ExcelExportParams } from 'ag-grid-enterprise';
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

const levelCacheKeys: Record<number, CacheKeys> = {
  1: CacheKeys.NewProjectsLevelOneOrgCodes,
  2: CacheKeys.NewProjectsLevelTwoOrgCodes,
  3: CacheKeys.NewProjectsLevelThreeOrgCodes,
  4: CacheKeys.NewProjectsLevelFourOrgCodes,
  5: CacheKeys.NewProjectsLevelFiveOrgCodes,
};

type OrgLevelState = {
  level: OrgLevelNumber;
  filtering: WritableSignal<boolean>;
  allCodes: WritableSignal<FlattenedOrgCode[]>;
  levelCodes: WritableSignal<OrgLevelCode[]>;
  selectedCodes: WritableSignal<OrgLevelCode[]>;
  label: Signal<string>;
  cacheKey: CacheKeys;
};

@Component({
  selector: 'app-new-projects-index',
  imports: [
    DateRangePicker,
    FormsModule,
    Icon,
    LevelFilter,
    Modal,
    NavBar,
    OrgCodeFilter,
    PageComponent,
    Table,
  ],
  template: `
    <app-page>
      <ng-template #navBar>
        <app-nav-bar
          [pageTitle]="'New Projects/Proposals'"
          [showFeedback]="true"
          [showHelp]="false" />
      </ng-template>
      <div class="flex h-full flex-auto flex-col space-y-2 px-2 py-2">
        <div class="flex justify-between">
          <div class="flex flex-wrap items-center gap-2">
            <app-date-range-picker
              [startDate]="startDate()"
              [endDate]="endDate()"
              [maxDate]="maxDate()"
              (dateRangeSelected)="dateRangeSelected($event)" />
            <button
              (click)="filteringByProfitCenter.set(true)"
              [disabled]="!orgCodeHierarchy().length"
              class="btn btn-soft btn-sm"
              type="button">
              Filter by Profit Center
              @if (selectedOrgCodes().length) {
                <span class="badge badge-xs badge-info">{{ selectedOrgCodes().length }}</span>
              }
            </button>
            @for (state of activeOrgLevelStates(); track state.level) {
              <button
                (click)="filterByOrgLevel(state.level)"
                class="btn btn-soft btn-sm"
                type="button">
                Filter by {{ state.label() }}
                @if (state.selectedCodes().length) {
                  <span class="badge badge-xs badge-info">{{ state.selectedCodes().length }}</span>
                }
              </button>
            }
            <button
              (click)="exporting.set(true)"
              [disabled]="!projectsToDisplay().length"
              class="btn ml-2 btn-sm btn-neutral">
              <app-icon iconCode="download" />
              Export
            </button>
            <button
              (click)="resetSettings()"
              [disabled]="!hasSettingsSaved()"
              class="btn btn-sm btn-neutral">
              <app-icon iconCode="restart_alt" />
              Reset Settings
            </button>
          </div>
          <div class="flex">
            <button
              (click)="updateViewState('Projects')"
              class="btn rounded-r-none"
              [class.btn-active]="viewState() === 'Projects'"
              [class.btn-primary]="viewState() === 'Projects'"
              type="button"
              title="View Project">
              Projects
            </button>
            <button
              (click)="updateViewState('Proposals')"
              class="btn rounded-l-none"
              [class.btn-active]="viewState() === 'Proposals'"
              [class.btn-primary]="viewState() === 'Proposals'"
              type="button"
              title="View Proposals">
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
            [gridOptions]="gridOptions"
            (gridReadyEvent)="onGridReady($event)" />
        } @else {
          <div class="flex flex-auto flex-col items-center justify-center">
            <span class="loading loading-xl loading-spinner"></span>
          </div>
        }
      </div>
    </app-page>
    <app-modal [(visible)]="exporting">
      <div class="mb-4 flex items-center gap-4">
        <app-icon iconCode="table_convert" class="text-4xl!" />
        <h2 class="text-2xl font-semibold">Export {{ viewState() }}</h2>
      </div>
      <div class="my-4 flex items-center">
        <input
          type="checkbox"
          [(ngModel)]="exportDescription"
          id="exportDescription"
          class="checkbox" />
        <label for="exportDescription" class="ml-2"> Include Description </label>
      </div>
      <ng-template #footer>
        <div class="flex justify-end">
          <button (click)="exporting.set(false)" class="btn mr-2 flex flex-col btn-neutral">
            Cancel
          </button>
          <button (click)="exportAsExcel()" class="btn flex flex-col btn-primary">
            Export Excel
          </button>
        </div>
      </ng-template>
    </app-modal>
    @if (orgCodeHierarchy().length) {
      <app-org-code-filter
        [(visible)]="filteringByProfitCenter"
        [orgCodeHierarchy]="orgCodeHierarchy()"
        [selectedOrgCodes]="selectedOrgCodes()"
        (cleared)="clearOrgCodeFilter()"
        (saved)="saveOrgCodeFilter($event)" />
    }
    @for (state of activeOrgLevelStates(); track state.level) {
      <app-level-filter
        [(visible)]="state.filtering"
        [title]="state.label()"
        [orgCodes]="state.levelCodes()"
        [selectedOrgCodes]="state.selectedCodes()"
        (cleared)="clearSelectedLevelOrgCodes(state.level)"
        (closed)="state.filtering.set(false)"
        (saved)="saveSelectedLevelOrgCodes(state.level, $event)" />
    }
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
  protected orgLevelStates: OrgLevelState[] = [1, 2, 3, 4, 5].map((level) => {
    const l = level as OrgLevelNumber;
    return {
      level: l,
      filtering: signal(false),
      allCodes: signal<FlattenedOrgCode[]>([]),
      levelCodes: signal<OrgLevelCode[]>([]),
      selectedCodes: signal<OrgLevelCode[]>([]),
      label: computed(() => this.orgLevels().find((x) => x.level === l)?.label || `Level ${l}`),
      cacheKey: levelCacheKeys[l],
    };
  });

  protected activeOrgLevelStates = computed(() => {
    const levels = this.orgLevels().map((l) => l.level);
    return this.orgLevelStates.filter((s) => levels.includes(s.level));
  });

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

    this.orgLevelStates.forEach((state) => {
      const selectedCodes = state.selectedCodes();
      if (selectedCodes.length > 0) {
        const codes = selectedCodes.map((x) => x.code);
        const levelKey = `level${state.level}Code` as keyof ProjectSummaryWithProfitCenter;
        projectSummaries = projectSummaries.filter((project) => {
          const val = project[levelKey];
          return typeof val === 'string' && codes.includes(val);
        });
      }
    });

    if (this.viewState() === 'Projects') {
      return projectSummaries.filter((x) => x.chargeType === 'R');
    } else {
      return projectSummaries.filter((x) => x.chargeType === 'P');
    }
  });
  protected viewState = signal<ViewState>('Projects');
  protected exporting = signal(false);
  protected exportDescription = signal(true);
  protected orgFilterUpdated = signal<boolean>(false);
  protected orgLevels = signal<OrgLevel[]>([]);
  protected gridStateChanged = signal<number>(0);
  protected hasSettingsSaved = computed(() => {
    this.gridStateChanged();
    const hasOrgFilters =
      this.selectedOrgCodes().length > 0 ||
      this.activeOrgLevelStates().some((state) => state.selectedCodes().length > 0);

    if (hasOrgFilters) {
      return true;
    }

    const columnState = this.cacheService.retrieve<ColumnState[]>(
      CacheKeys.NewProjectsGridColumnState,
    );
    const filterModel = this.cacheService.retrieve<unknown>(CacheKeys.NewProjectsGridFilterModel);

    return (columnState && columnState.length > 0) || filterModel !== null;
  });
  protected gridOptions: GridOptions<ProjectSummaryWithProfitCenter> = {
    animateRows: true,
    rowGroupPanelShow: 'always',
    pivotPanelShow: 'always',
    grandTotalRow: 'bottom',
    sideBar: {
      toolPanels: [
        {
          id: 'columns',
          labelDefault: 'Columns',
          labelKey: 'columns',
          iconKey: 'columns',
          toolPanel: 'agColumnsToolPanel',
        },
        {
          id: 'filters',
          labelDefault: 'Filters',
          labelKey: 'filters',
          iconKey: 'filter',
          toolPanel: 'agFiltersToolPanel',
        },
      ],
      defaultToolPanel: '',
      position: 'right',
    },
    statusBar: {
      statusPanels: [
        { statusPanel: 'agTotalAndFilteredRowCountComponent' },
        {
          statusPanel: 'agAggregationComponent',
          statusPanelParams: { aggFuncs: ['sum', 'avg'] },
        },
      ],
    },
    onColumnMoved: (event) => {
      if (this.isUserEvent(event.source)) this.persistGridState();
    },
    onColumnPinned: (event) => {
      if (this.isUserEvent(event.source)) this.persistGridState();
    },
    onColumnVisible: (event) => {
      if (this.isUserEvent(event.source)) this.persistGridState();
    },
    onColumnResized: (event) => {
      if (this.isUserEvent(event.source)) this.persistGridState();
    },
    onSortChanged: (event) => {
      if (this.isUserEvent(event.source)) this.persistGridState();
    },
    onFilterChanged: () => {
      this.persistGridState();
    },
    onColumnRowGroupChanged: (event) => {
      if (this.isUserEvent(event.source)) this.persistGridState();
    },
    onColumnPivotChanged: (event) => {
      if (this.isUserEvent(event.source)) this.persistGridState();
    },
  };
  private gridApi: GridApi<ProjectSummary> | null = null;
  private isInitialLoad = true;
  private orgLevelsInitialized = false;
  private projectsLoaded = false;
  private hasRestoredGridState = false;

  colDefs: ColDef<ProjectSummaryWithProfitCenter>[] = [
    {
      field: 'profitCenter',
      headerName: 'Profit Center',
      tooltipField: 'profitCenter',
      minWidth: 150,
      filter: 'agSetColumnFilter',
    },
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
      enableValue: true,
      aggFunc: 'sum',
      allowedAggFuncs: ['sum', 'avg', 'min', 'max'],
      valueFormatter: (params) => this.formatCurrency(params.value),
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
      filterParams: {
        buttons: ['reset', 'apply'],
        suppressAndOrCondition: true,
      },
      valueFormatter: (params) => this.formatDateValue(params.value),
    },
    {
      field: 'seniorVP',
      tooltipField: 'seniorVP',
      minWidth: 150,
    },
    {
      field: 'regionalVP',
      tooltipField: 'regionalVP',
      minWidth: 150,
    },
    {
      field: 'seniorDirector',
      tooltipField: 'seniorDirector',
      minWidth: 150,
    },
    {
      field: 'director',
      tooltipField: 'director',
      minWidth: 150,
    },
  ];

  defaultColDef: ColDef<ProjectSummary> = {
    filter: true,
    floatingFilter: true,
    filterParams: { buttons: ['reset'] } as ITextFilterParams,
    minWidth: 120,
    suppressHeaderMenuButton: true,
    enableRowGroup: true,
    enablePivot: true,
    enableValue: true,
  };

  ngOnInit(): void {
    this.newProjectsService.getFlattenedOrgCodes().subscribe({
      next: (flattenedOrgCodes) => {
        const uniqueLevels = new Map<OrgLevelNumber, string>();

        const levelCodesMap: Record<number, FlattenedOrgCode[]> = {
          1: [],
          2: [],
          3: [],
          4: [],
          5: [],
        };

        flattenedOrgCodes.forEach((x) => {
          uniqueLevels.set(x.level, x.levelLabel);
          if (levelCodesMap[x.level]) {
            levelCodesMap[x.level].push(x);
          }
        });

        this.orgLevelStates.forEach((state) => {
          const codes = levelCodesMap[state.level] || [];
          state.allCodes.set(codes.sort((a, b) => a.name.localeCompare(b.name)));
          state.levelCodes.set(this.getOrgLevelCodes(state.level));
        });

        const sortedOrgLevels = Array.from(uniqueLevels.entries()).sort((a, b) => a[0] - b[0]);
        this.orgLevels.set(sortedOrgLevels.map(([level, label]) => ({ level, label })));
        const orgLevelColumns: ColDef<ProjectSummaryWithProfitCenter>[] = [];

        for (let index = 0; index < sortedOrgLevels.length; index++) {
          const level = index + 1;
          orgLevelColumns.push({
            headerName: sortedOrgLevels[index][1],
            field: `level${level}` as keyof ProjectSummaryWithProfitCenter,
            minWidth: 120,
            width: 150,
            tooltipField: `level${level}` as keyof ProjectSummaryWithProfitCenter,
            filter: 'agSetColumnFilter',
          });
        }

        this.colDefs = [...orgLevelColumns, ...this.colDefs];
        this.flattenedOrgCodes.set(flattenedOrgCodes);
        this.loadProjects();
        this.orgLevelsInitialized = true;
        this.tryRestoreGridState();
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
        this.orgLevelsInitialized = true;
        this.tryRestoreGridState();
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
    const state = this.orgLevelStates.find((s) => s.level === level);
    const orgCodes = state ? state.allCodes() : [];

    const orgCodeMap = new Map<string, string>();

    orgCodes.forEach((x) => {
      orgCodeMap.set(x.code, x.name);
    });

    return Array.from(orgCodeMap.entries()).map(([code, name]) => ({ code, label: name }));
  }

  loadOrgLevelFilters() {
    this.orgLevelStates.forEach((state) => {
      const cached = this.cacheService.retrieve<OrgLevelCode[]>(state.cacheKey);
      state.selectedCodes.set(cached ?? []);
    });
  }

  onGridReady(event: GridReadyEvent) {
    this.gridApi = event.api;
    this.isInitialLoad = true;
    this.tryRestoreGridState();
  }

  loadProjects() {
    this.newProjectsService
      .getProjectSummariesForDateRange(this.startDate(), this.endDate())
      .subscribe({
        next: (results) => {
          this.projectSummaries.set(results);
          this.projectsLoaded = true;
          setTimeout(() => this.tryRestoreGridState(), 0);
        },
      });
  }

  protected resetSettings() {
    this.isInitialLoad = true;
    this.cacheService.store(CacheKeys.NewProjectsSelectedProfitCenters, []);
    this.orgLevelStates.forEach((state) => {
      this.cacheService.store(state.cacheKey, []);
      state.selectedCodes.set([]);
    });
    this.cacheService.store(CacheKeys.NewProjectsGridColumnState, []);
    this.cacheService.store(CacheKeys.NewProjectsGridFilterModel, null);

    this.selectedOrgCodes.set([]);

    if (this.gridApi) {
      this.gridApi.resetColumnState();
      this.gridApi.setFilterModel({
        contract: {
          filterType: 'number',
          type: 'greaterThan',
          filter: 5000,
        },
      });
    }

    setTimeout(() => {
      this.isInitialLoad = false;
      this.gridStateChanged.update((x) => x + 1);
    }, 0);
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
    const state = this.orgLevelStates.find((s) => s.level === level);
    if (state) {
      state.filtering.set(!state.filtering());
    }
  }

  clearSelectedLevelOrgCodes(level: OrgLevelNumber) {
    const state = this.orgLevelStates.find((s) => s.level === level);
    if (state) {
      state.filtering.set(false);
      this.cacheService.store(state.cacheKey, []);
      state.selectedCodes.set([]);
    }
  }

  saveSelectedLevelOrgCodes(level: OrgLevelNumber, selectedOrgLevelCodes: OrgLevelCode[]) {
    const state = this.orgLevelStates.find((s) => s.level === level);
    if (state) {
      state.filtering.set(false);
      this.cacheService.store(state.cacheKey, selectedOrgLevelCodes);
      state.selectedCodes.set(selectedOrgLevelCodes);
    }
  }

  exportAsExcel() {
    const dateRange = `${format(this.startDate(), 'MM-dd-yyyy')}_to_${format(this.endDate(), 'MM-dd-yyyy')}`;
    const fileName =
      this.viewState() === 'Projects'
        ? `NewProjects_${dateRange}.xlsx`
        : `NewProposals_${dateRange}.xlsx`;

    const exportParams: ExcelExportParams = {
      fileName: fileName,
      sheetName: this.viewState(),
      exportAsExcelTable: true,
      skipPinnedBottom: true,
      processCellCallback: (params) => {
        if (params.value == null) {
          return '';
        }

        const columnId = params.column.getColId();

        if (columnId === 'contract') {
          return this.formatCurrency(Number(params.value));
        }

        if (columnId === 'stageDate') {
          return this.formatDateValue(params.value);
        }

        return params.value;
      },
      columnKeys: this.exportDescription()
        ? undefined
        : this.colDefs.filter((col) => col.field !== 'description').map((col) => col.field!),
    };

    this.gridApi?.exportDataAsExcel(exportParams);

    this.exporting.set(false);
  }

  private formatCurrency(value: number | null | undefined): string {
    if (value == null) {
      return '';
    }

    const hasDecimals = value % 1 !== 0;

    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
      minimumFractionDigits: hasDecimals ? 2 : 0,
      maximumFractionDigits: 2,
    }).format(value);
  }

  private formatDateValue(value: Date | string | null | undefined): string {
    if (!value) {
      return '';
    }

    const dateValue =
      value instanceof Date ? value : parse(value as string, 'yyyy-MM-dd', new Date());
    return format(dateValue, 'MM/dd/yyyy');
  }

  private isUserEvent(source: string | undefined): boolean {
    if (!source || source === 'api' || source === 'flex' || source === 'autosizeColumns') {
      return false;
    }
    return true;
  }

  private persistGridState() {
    if (!this.gridApi || this.isInitialLoad) {
      return;
    }

    this.cacheService.store(CacheKeys.NewProjectsGridColumnState, this.gridApi.getColumnState());
    this.cacheService.store(CacheKeys.NewProjectsGridFilterModel, this.gridApi.getFilterModel());
    this.gridStateChanged.update((x) => x + 1);
  }

  private restoreGridState() {
    if (!this.gridApi) {
      return;
    }

    const columnState = this.cacheService.retrieve<ColumnState[]>(
      CacheKeys.NewProjectsGridColumnState,
    );
    const filterModel = this.cacheService.retrieve<unknown>(CacheKeys.NewProjectsGridFilterModel);

    if (columnState && columnState.length) {
      this.gridApi.applyColumnState({ state: columnState, applyOrder: true });
    }

    if (filterModel && Object.keys(filterModel).length > 0) {
      this.gridApi.setFilterModel(filterModel);
    } else {
      this.gridApi.setFilterModel({
        contract: {
          filterType: 'number',
          type: 'greaterThan',
          filter: 5000,
        },
      });
    }
  }

  private tryRestoreGridState() {
    if (
      !this.gridApi ||
      !this.orgLevelsInitialized ||
      !this.projectsLoaded ||
      this.hasRestoredGridState
    ) {
      return;
    }

    this.hasRestoredGridState = true;
    this.restoreGridState();
    setTimeout(() => {
      this.isInitialLoad = false;
      this.gridStateChanged.update((x) => x + 1);
    }, 0);
  }
}
