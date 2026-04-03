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
import { ActivatedRoute } from '@angular/router';
import {
  ColDef,
  ColumnState,
  GridApi,
  GridOptions,
  GridReadyEvent,
  ITextFilterParams,
} from 'ag-grid-community';
import { ExcelExportParams } from 'ag-grid-enterprise';
import { EmailSubscriptionService } from 'app/modules/newProjects/services/email-subscription';
import { NewProjectsService } from 'app/modules/newProjects/services/new-projects';
import { EmailSubscriptionViewModel } from 'app/modules/newProjects/viewmodels/email-subscription';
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
import { EmailSubscriptionDialog } from 'app/modules/newProjects/components/email-subscription-dialog';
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
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { endOfWeek, format, parse, startOfWeek, subMonths } from 'date-fns';

type ViewState = 'Projects' | 'Proposals';

type ViewCacheKeys = {
  profitCenters: CacheKeys;
  gridColumnState: CacheKeys;
  gridFilterModel: CacheKeys;
  levelCodes: Record<number, CacheKeys>;
};

const viewLabels: Record<ViewState, string> = {
  Projects: 'Projects',
  Proposals: 'Proposals',
};
const viewCacheKeys: Record<ViewState, ViewCacheKeys> = {
  Projects: {
    profitCenters: CacheKeys.NewProjectsProjectsSelectedProfitCenters,
    gridColumnState: CacheKeys.NewProjectsProjectsGridColumnState,
    gridFilterModel: CacheKeys.NewProjectsProjectsGridFilterModel,
    levelCodes: {
      1: CacheKeys.NewProjectsProjectsLevelOneOrgCodes,
      2: CacheKeys.NewProjectsProjectsLevelTwoOrgCodes,
      3: CacheKeys.NewProjectsProjectsLevelThreeOrgCodes,
      4: CacheKeys.NewProjectsProjectsLevelFourOrgCodes,
      5: CacheKeys.NewProjectsProjectsLevelFiveOrgCodes,
    },
  },
  Proposals: {
    profitCenters: CacheKeys.NewProjectsProposalsSelectedProfitCenters,
    gridColumnState: CacheKeys.NewProjectsProposalsGridColumnState,
    gridFilterModel: CacheKeys.NewProjectsProposalsGridFilterModel,
    levelCodes: {
      1: CacheKeys.NewProjectsProposalsLevelOneOrgCodes,
      2: CacheKeys.NewProjectsProposalsLevelTwoOrgCodes,
      3: CacheKeys.NewProjectsProposalsLevelThreeOrgCodes,
      4: CacheKeys.NewProjectsProposalsLevelFourOrgCodes,
      5: CacheKeys.NewProjectsProposalsLevelFiveOrgCodes,
    },
  },
};

type OrgLevelState = {
  level: OrgLevelNumber;
  filtering: WritableSignal<boolean>;
  allCodes: WritableSignal<FlattenedOrgCode[]>;
  levelCodes: WritableSignal<OrgLevelCode[]>;
  selectedCodesByView: Record<ViewState, WritableSignal<OrgLevelCode[]>>;
  selectedCodes: Signal<OrgLevelCode[]>;
  label: Signal<string>;
};

@Component({
  selector: 'app-new-projects-index',
  imports: [
    DateRangePicker,
    EmailSubscriptionDialog,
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
          [showHelp]="false">
          @if (canManageSubscriptions()) {
            <div class="flex w-full flex-wrap items-center gap-2">
              @for (state of subscriptionStates(); track state.view) {
                <div class="indicator">
                  @if (state.status === 'Subscribed') {
                    <span class="indicator-item badge badge-success">
                      <app-icon iconCode="check" [size]="12" />
                    </span>
                  }
                  <button
                    (click)="openSubscriptionDialog(state.view)"
                    class="btn btn-sm"
                    [class.btn-primary]="viewState() === state.view"
                    [class.btn-soft]="viewState() !== state.view"
                    type="button">
                    <app-icon [iconCode]="state.subscription ? 'edit' : 'mail'" />
                    {{ state.label }} Email
                  </button>
                </div>
              }
            </div>
          }
        </app-nav-bar>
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
              Reset {{ viewState() }}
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
    @if (canManageSubscriptions()) {
      <app-email-subscription-dialog
        [(visible)]="subscribing"
        [currentFilterConfig]="buildCurrentFilterConfig(subscriptionDialogView())"
        [chargeType]="subscriptionDialogChargeType()"
        [existingSubscription]="editableSubscription()"
        [subscriptionLabel]="subscriptionDialogViewLabel()"
        (saved)="onSubscriptionSaved()" />
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class NewProjectsIndexComponent implements OnInit {
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly cacheService = inject(CacheService);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly emailSubscriptionService = inject(EmailSubscriptionService);
  private readonly newProjectsService = inject(NewProjectsService);
  private readonly telemetryContextService = inject(TelemetryContextService);

  protected canManageSubscriptions = signal(false);
  protected selectedDate = signal<string>(new Date().toISOString());
  protected startDate = signal<Date>(this.getMondayOfWeek(this.selectedDate()));
  protected endDate = signal<Date>(this.getFollowingSunday(this.selectedDate()));
  protected maxDate = signal<Date>(this.getFollowingSunday(new Date().toISOString()));
  protected minDate = computed(() => {
    subMonths(this.maxDate(), 3);
  });
  protected viewState = signal<ViewState>('Projects');
  protected filteringByProfitCenter = signal<boolean>(false);
  protected selectedOrgCodesByView = {
    Projects: signal<FlattenedOrgCode[]>([]),
    Proposals: signal<FlattenedOrgCode[]>([]),
  };
  protected selectedOrgCodes = computed(() => this.selectedOrgCodesByView[this.viewState()]());
  protected gridFilterModelsByView = {
    Projects: signal<Record<string, unknown>>(this.getDefaultGridFilterModel()),
    Proposals: signal<Record<string, unknown>>(this.getDefaultGridFilterModel()),
  };
  protected orgLevelStates: OrgLevelState[] = [1, 2, 3, 4, 5].map((level) => {
    const l = level as OrgLevelNumber;
    const selectedCodesByView = {
      Projects: signal<OrgLevelCode[]>([]),
      Proposals: signal<OrgLevelCode[]>([]),
    };
    return {
      level: l,
      filtering: signal(false),
      allCodes: signal<FlattenedOrgCode[]>([]),
      levelCodes: signal<OrgLevelCode[]>([]),
      selectedCodesByView,
      selectedCodes: computed(() => selectedCodesByView[this.viewState()]()),
      label: computed(() => this.orgLevels().find((x) => x.level === l)?.label || `Level ${l}`),
    };
  });

  protected activeOrgLevelStates = computed(() => {
    const levels = this.orgLevels().map((l) => l.level);
    return this.orgLevelStates.filter((s) => levels.includes(s.level));
  });
  protected orgCodeHierarchy = signal<OrgCodeNode[]>([]);
  protected flattenedOrgCodes = signal<FlattenedOrgCode[]>([]);
  protected projectSummaries = signal<ProjectSummaryWithProfitCenter[]>([]);
  protected activeDataset = computed(() =>
    this.projectSummaries().filter(
      (x) => x.chargeType === this.getChargeTypeForView(this.viewState()),
    ),
  );
  protected projectsToDisplay = computed(() => {
    let projectSummaries = this.activeDataset();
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

    return projectSummaries;
  });
  protected exporting = signal(false);
  protected exportDescription = signal(true);
  protected orgFilterUpdated = signal<boolean>(false);
  protected orgLevels = signal<OrgLevel[]>([]);
  protected subscribing = signal(false);
  protected subscriptionDialogView = signal<ViewState>('Projects');
  protected subscriptions = signal<EmailSubscriptionViewModel[]>([]);
  protected subscriptionsByView = computed(() => {
    const sorted = this.subscriptions()
      .slice()
      .sort((a, b) => b.modifiedUtc - a.modifiedUtc);

    return {
      Projects: sorted.find((x) => this.getChargeTypeFromSubscription(x) === 'R') ?? null,
      Proposals: sorted.find((x) => this.getChargeTypeFromSubscription(x) === 'P') ?? null,
    } as Record<ViewState, EmailSubscriptionViewModel | null>;
  });
  protected editableSubscription = computed(
    () => this.subscriptionsByView()[this.subscriptionDialogView()],
  );
  protected subscriptionDialogChargeType = computed(() =>
    this.getChargeTypeForView(this.subscriptionDialogView()),
  );
  protected subscriptionDialogViewLabel = computed(() => viewLabels[this.subscriptionDialogView()]);
  protected subscriptionStates = computed(() =>
    (['Projects', 'Proposals'] as ViewState[]).map((view) => {
      const subscription = this.subscriptionsByView()[view];
      return {
        view,
        label: viewLabels[view],
        subscription,
        status: subscription ? (subscription.isActive ? 'Subscribed' : 'Paused') : 'Not Subscribed',
      };
    }),
  );
  protected gridStateChanged = signal<number>(0);
  protected hasSettingsSaved = computed(() => {
    this.gridStateChanged();
    const hasOrgFilters =
      this.selectedOrgCodes().length > 0 ||
      this.activeOrgLevelStates().some((state) => state.selectedCodes().length > 0);

    if (hasOrgFilters) {
      return true;
    }

    const cacheKeys = this.getViewCacheKeys(this.viewState());
    const columnState = this.cacheService.retrieve<ColumnState[]>(cacheKeys.gridColumnState);
    const filterModel = this.cacheService.retrieve<unknown>(cacheKeys.gridFilterModel);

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
    const initialView = this.getInitialView();
    this.viewState.set(initialView);
    this.subscriptionDialogView.set(initialView);
    this.loadCachedGridFilterModels();
    this.currentUserService.getUser().subscribe({
      next: (user) => {
        const canManageSubscriptions = user.claims.includes('NEWPROJECTS_SUBSCRIPTION');
        this.canManageSubscriptions.set(canManageSubscriptions);
        if (canManageSubscriptions) {
          this.loadSubscriptions();
          return;
        }
        this.subscriptions.set([]);
      },
      error: () => {
        this.canManageSubscriptions.set(false);
        this.subscriptions.set([]);
      },
    });
    this.telemetryContextService.recordAction('submit', 'Loaded New Projects View');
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
        this.orgLevelsInitialized = true;
        this.loadCachedOrgFilters(flattenedOrgCodes);
        this.loadProjects();
      },
      error: () => {
        this.loadProjects();
        this.orgLevelsInitialized = true;
      },
    });
    this.newProjectsService.getOrgCodeHierarchy().subscribe({
      next: (orgCodeHierarchy) => {
        this.orgCodeHierarchy.set(orgCodeHierarchy);
      },
    });
  }

  updateSelectedOrgCodes(
    view: ViewState,
    flattenedOrgCodes: FlattenedOrgCode[],
    selectedOrgCodeIds: string[],
  ) {
    const selectedOrgCodes = flattenedOrgCodes.filter((x) =>
      selectedOrgCodeIds.includes(x.fullCode),
    );
    this.selectedOrgCodesByView[view].set(selectedOrgCodes);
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

  onGridReady(event: GridReadyEvent) {
    this.gridApi = event.api;
    this.restoreGridState(this.viewState());
  }

  loadProjects() {
    this.telemetryContextService.setOperationContext(
      'NewProjects.Project.LoadByDateRange',
      'newProjects',
    );
    this.telemetryContextService.recordAction('submit', 'Loaded New Projects Dataset');
    this.newProjectsService
      .getProjectSummariesForDateRange(this.startDate(), this.endDate())
      .subscribe({
        next: (results) => {
          this.projectSummaries.set(results);
          this.projectsLoaded = true;
          setTimeout(() => this.restoreGridState(this.viewState()), 0);
        },
      });
  }

  protected resetSettings() {
    const view = this.viewState();
    const cacheKeys = this.getViewCacheKeys(view);
    this.telemetryContextService.recordAction('click', 'Reset New Projects Settings');
    this.isInitialLoad = true;
    this.cacheService.store(cacheKeys.profitCenters, []);
    this.selectedOrgCodesByView[view].set([]);
    this.orgLevelStates.forEach((state) => {
      this.cacheService.store(cacheKeys.levelCodes[state.level], []);
      state.selectedCodesByView[view].set([]);
    });
    this.cacheService.store(cacheKeys.gridColumnState, []);
    this.cacheService.store(cacheKeys.gridFilterModel, null);
    this.gridFilterModelsByView[view].set(this.getDefaultGridFilterModel());

    if (this.gridApi) {
      this.gridApi.resetColumnState();
      this.gridApi.setFilterModel(this.getDefaultGridFilterModel());
    }

    setTimeout(() => {
      this.isInitialLoad = false;
      this.gridStateChanged.update((x) => x + 1);
    }, 0);
  }

  clearOrgCodeFilter() {
    const view = this.viewState();
    this.cacheService.store(this.getViewCacheKeys(view).profitCenters, []);
    this.updateSelectedOrgCodes(view, this.flattenedOrgCodes(), []);
    this.telemetryContextService.recordAction('apply-filter', 'Cleared Profit Center Filter');
    this.filteringByProfitCenter.set(false);
  }

  saveOrgCodeFilter(selectedOrgCodeIds: string[]) {
    const view = this.viewState();
    this.cacheService.store(this.getViewCacheKeys(view).profitCenters, selectedOrgCodeIds);
    this.updateSelectedOrgCodes(view, this.flattenedOrgCodes(), selectedOrgCodeIds);
    this.telemetryContextService.recordAction('apply-filter', 'Saved Profit Center Filter');
    this.filteringByProfitCenter.set(false);
  }

  dateRangeSelected(range: { startDate: Date; endDate: Date }) {
    this.telemetryContextService.recordAction('apply-filter', 'Updated New Projects Date Range');
    this.startDate.set(range.startDate);
    this.endDate.set(range.endDate);
    this.loadProjects();
  }

  updateViewState(state: ViewState) {
    if (state === this.viewState()) {
      return;
    }

    this.persistGridState();
    this.telemetryContextService.recordAction('click', `Changed New Projects View to ${state}`);
    this.viewState.set(state);
    this.subscriptionDialogView.set(state);
    setTimeout(() => this.restoreGridState(state), 0);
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
      const view = this.viewState();
      this.telemetryContextService.recordAction(
        'apply-filter',
        `Cleared New Projects Org Level ${level} Filter`,
      );
      state.filtering.set(false);
      this.cacheService.store(this.getViewCacheKeys(view).levelCodes[level], []);
      state.selectedCodesByView[view].set([]);
    }
  }

  saveSelectedLevelOrgCodes(level: OrgLevelNumber, selectedOrgLevelCodes: OrgLevelCode[]) {
    const state = this.orgLevelStates.find((s) => s.level === level);
    if (state) {
      const view = this.viewState();
      this.telemetryContextService.recordAction(
        'apply-filter',
        `Saved New Projects Org Level ${level} Filter`,
      );
      state.filtering.set(false);
      this.cacheService.store(this.getViewCacheKeys(view).levelCodes[level], selectedOrgLevelCodes);
      state.selectedCodesByView[view].set(selectedOrgLevelCodes);
    }
  }

  exportAsExcel() {
    this.telemetryContextService.setOperationContext('NewProjects.Project.Export', 'newProjects');
    this.telemetryContextService.recordAction('submit', 'Exported New Projects Grid to Excel');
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

  private persistGridState(view = this.viewState()) {
    if (!this.gridApi || this.isInitialLoad) {
      return;
    }

    const cacheKeys = this.getViewCacheKeys(view);
    const filterModel = this.gridApi.getFilterModel() as Record<string, unknown>;
    this.cacheService.store(cacheKeys.gridColumnState, this.gridApi.getColumnState());
    this.cacheService.store(cacheKeys.gridFilterModel, filterModel);
    this.gridFilterModelsByView[view].set(filterModel);
    this.gridStateChanged.update((x) => x + 1);
  }

  private restoreGridState(view: ViewState) {
    if (!this.gridApi || !this.orgLevelsInitialized || !this.projectsLoaded) {
      return;
    }

    const cacheKeys = this.getViewCacheKeys(view);
    const columnState = this.cacheService.retrieve<ColumnState[]>(cacheKeys.gridColumnState) ?? [];
    const filterModel =
      this.gridFilterModelsByView[view]() ||
      this.cacheService.retrieve<Record<string, unknown>>(cacheKeys.gridFilterModel) ||
      this.getDefaultGridFilterModel();

    this.isInitialLoad = true;

    if (columnState && columnState.length) {
      this.gridApi.applyColumnState({ state: columnState, applyOrder: true });
    } else {
      this.gridApi.resetColumnState();
    }

    this.gridApi.setFilterModel(filterModel);
    this.gridFilterModelsByView[view].set(filterModel);
    setTimeout(() => {
      this.isInitialLoad = false;
      this.gridStateChanged.update((x) => x + 1);
    }, 0);
  }

  protected buildCurrentFilterConfig(view = this.subscriptionDialogView()): unknown {
    const orgLevelStates: Record<number, unknown[]> = {};
    const orgLevelLabels: Record<number, string> = {};
    this.activeOrgLevelStates().forEach((state) => {
      const selectedCodes = state.selectedCodesByView[view]();
      if (selectedCodes.length > 0) {
        orgLevelStates[state.level] = selectedCodes;
        orgLevelLabels[state.level] = state.label();
      }
    });

    return {
      agGridFilterModel: this.gridFilterModelsByView[view](),
      agGridFieldLabels: this.buildAgGridFieldLabels(),
      profitCenters: this.selectedOrgCodesByView[view]().map((x) => x.fullCode),
      orgLevels: orgLevelStates,
      orgLevelLabels,
    };
  }

  private buildAgGridFieldLabels(): Record<string, string> {
    return this.colDefs.reduce<Record<string, string>>((acc, colDef) => {
      const field = colDef.field;
      if (!field || typeof field !== 'string') {
        return acc;
      }
      const headerName = colDef.headerName?.trim();
      acc[field] = headerName && headerName.length ? headerName : this.formatGridFieldName(field);
      return acc;
    }, {});
  }

  private formatGridFieldName(field: string): string {
    return field
      .replace(/([A-Z])/g, ' $1')
      .replace(/^./, (s) => s.toUpperCase())
      .trim();
  }

  protected openSubscriptionDialog(view: ViewState): void {
    if (!this.canManageSubscriptions()) {
      return;
    }

    this.subscriptionDialogView.set(view);
    this.subscribing.set(true);
  }

  protected onSubscriptionSaved(): void {
    this.loadSubscriptions();
  }

  private loadCachedGridFilterModels(): void {
    (['Projects', 'Proposals'] as ViewState[]).forEach((view) => {
      const cacheKeys = this.getViewCacheKeys(view);
      const filterModel =
        this.cacheService.retrieve<Record<string, unknown>>(cacheKeys.gridFilterModel) ??
        this.getDefaultGridFilterModel();
      this.gridFilterModelsByView[view].set(filterModel);
    });
  }

  private loadCachedOrgFilters(flattenedOrgCodes: FlattenedOrgCode[]): void {
    (['Projects', 'Proposals'] as ViewState[]).forEach((view) => {
      const cacheKeys = this.getViewCacheKeys(view);
      const selectedOrgCodeIds =
        this.cacheService.retrieve<string[]>(cacheKeys.profitCenters) ?? [];
      this.updateSelectedOrgCodes(view, flattenedOrgCodes, selectedOrgCodeIds);

      this.orgLevelStates.forEach((state) => {
        const cached =
          this.cacheService.retrieve<OrgLevelCode[]>(cacheKeys.levelCodes[state.level]) ?? [];
        state.selectedCodesByView[view].set(cached);
      });
    });
  }

  private getChargeTypeForView(view: ViewState): 'R' | 'P' {
    return view === 'Projects' ? 'R' : 'P';
  }

  private getChargeTypeFromSubscription(subscription: EmailSubscriptionViewModel): 'R' | 'P' {
    const filterConfig = subscription.filterConfig as Partial<{ chargeType: string }> | undefined;
    return filterConfig?.chargeType === 'P' ? 'P' : 'R';
  }

  private getViewCacheKeys(view: ViewState): ViewCacheKeys {
    return viewCacheKeys[view];
  }

  private getDefaultGridFilterModel(): Record<string, unknown> {
    return {
      contract: {
        filterType: 'number',
        type: 'greaterThan',
        filter: 5000,
      },
    };
  }

  private getInitialView(): ViewState {
    const requestedView = this.activatedRoute.snapshot.queryParamMap
      .get('view')
      ?.trim()
      .toLowerCase();
    return requestedView === 'proposals' ? 'Proposals' : 'Projects';
  }

  protected loadSubscriptions(): void {
    if (!this.canManageSubscriptions()) {
      this.subscriptions.set([]);
      return;
    }

    this.emailSubscriptionService.getSubscriptions().subscribe({
      next: (subscriptions) => {
        this.subscriptions.set(subscriptions);
      },
    });
  }
}
