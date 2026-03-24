import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { NO_ERRORS_SCHEMA, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { GridApi, GridReadyEvent } from 'ag-grid-community';
import { EmailSubscriptionService } from 'app/modules/newProjects/services/email-subscription';
import { NewProjectsService } from 'app/modules/newProjects/services/new-projects';
import { EmailSubscriptionViewModel } from 'app/modules/newProjects/viewmodels/email-subscription';
import NewProjectsIndexComponent from 'app/modules/newProjects/views/index/index';
import { CacheKeys, CacheService } from 'app/services/cache/cache-service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of } from 'rxjs';

describe('NewProjectsIndexComponent', () => {
  let component: NewProjectsIndexComponent;
  let fixture: ComponentFixture<NewProjectsIndexComponent>;
  let cacheService: CacheService;
  let activatedRouteMock: { snapshot: { queryParamMap: ReturnType<typeof convertToParamMap> } };
  let currentUserServiceMock: { getUser: ReturnType<typeof vi.fn> };
  let emailSubscriptionServiceMock: { getSubscriptions: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    localStorage.clear();
    activatedRouteMock = {
      snapshot: {
        queryParamMap: convertToParamMap({}),
      },
    };
    currentUserServiceMock = {
      getUser: vi.fn().mockReturnValue(of({ id: 'test-id', name: 'Test User', claims: [] })),
    };
    emailSubscriptionServiceMock = {
      getSubscriptions: vi.fn().mockReturnValue(of([])),
    };

    const newProjectsServiceMock = {
      getFlattenedOrgCodes: () => of([]),
      getOrgCodeHierarchy: () => of([]),
      getProjectSummariesForDateRange: () => of([]),
    };

    await TestBed.configureTestingModule({
      imports: [NewProjectsIndexComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
        { provide: ActivatedRoute, useValue: activatedRouteMock },
        { provide: CurrentUserService, useValue: currentUserServiceMock },
        { provide: EmailSubscriptionService, useValue: emailSubscriptionServiceMock },
        { provide: NewProjectsService, useValue: newProjectsServiceMock },
      ],
      schemas: [NO_ERRORS_SCHEMA],
    })
      .overrideComponent(NewProjectsIndexComponent, {
        set: {
          imports: [],
          schemas: [NO_ERRORS_SCHEMA],
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(NewProjectsIndexComponent);
    component = fixture.componentInstance;
    cacheService = TestBed.inject(CacheService);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should reset only the active tab settings', () => {
    const storeSpy = vi.spyOn(cacheService, 'store');
    const gridApiMock = {
      resetColumnState: vi.fn(),
      setFilterModel: vi.fn(),
      getColumnState: vi.fn().mockReturnValue([]),
      getFilterModel: vi.fn().mockReturnValue({}),
      applyColumnState: vi.fn(),
    } as unknown as GridApi;

    const access = component as unknown as {
      orgLevelsInitialized: boolean;
      projectsLoaded: boolean;
      resetSettings: () => void;
    };
    access.orgLevelsInitialized = true;
    access.projectsLoaded = true;

    component.onGridReady({ api: gridApiMock } as GridReadyEvent);
    access.resetSettings();

    expect(storeSpy).toHaveBeenCalledWith(CacheKeys.NewProjectsProjectsSelectedProfitCenters, []);
    expect(storeSpy).toHaveBeenCalledWith(CacheKeys.NewProjectsProjectsGridColumnState, []);
    expect(storeSpy).toHaveBeenCalledWith(CacheKeys.NewProjectsProjectsGridFilterModel, null);
    expect(gridApiMock.resetColumnState).toHaveBeenCalled();
    expect(gridApiMock.setFilterModel).toHaveBeenCalledWith({
      contract: {
        filterType: 'number',
        type: 'greaterThan',
        filter: 5000,
      },
    });
  });

  it('should correctly report if active tab settings are saved', () => {
    const access = component as unknown as {
      hasSettingsSaved: () => boolean;
      gridApi: GridApi;
      persistGridState: () => void;
      resetSettings: () => void;
      isInitialLoad: boolean;
    };

    expect(access.hasSettingsSaved()).toBe(false);

    const gridApiMock = {
      getColumnState: vi.fn().mockReturnValue([{ colId: 'name', hide: true }]),
      getFilterModel: vi.fn().mockReturnValue({ name: { filterType: 'text', filter: 'test' } }),
      resetColumnState: vi.fn(),
      setFilterModel: vi.fn(),
      applyColumnState: vi.fn(),
    } as unknown as GridApi;

    access.gridApi = gridApiMock;
    access.isInitialLoad = false;
    access.persistGridState();

    expect(access.hasSettingsSaved()).toBe(true);

    access.resetSettings();

    expect(access.hasSettingsSaved()).toBe(false);
  });

  it('should restore each tab filter model independently when switching tabs', () => {
    vi.useFakeTimers();
    const projectsFilter = {
      projectName: { filterType: 'text', type: 'contains', filter: 'Alpha' },
    };
    const proposalsFilter = { client: { filterType: 'text', type: 'contains', filter: 'Beta' } };
    const gridApiMock = {
      setFilterModel: vi.fn(),
      getColumnState: vi.fn().mockReturnValue([]),
      getFilterModel: vi.fn().mockReturnValue(projectsFilter),
      applyColumnState: vi.fn(),
      resetColumnState: vi.fn(),
    } as unknown as GridApi;

    const access = component as unknown as {
      gridFilterModelsByView: {
        Projects: { set: (value: Record<string, unknown>) => void };
        Proposals: { set: (value: Record<string, unknown>) => void };
      };
      orgLevelsInitialized: boolean;
      projectsLoaded: boolean;
      updateViewState: (state: 'Projects' | 'Proposals') => void;
    };
    access.gridFilterModelsByView.Projects.set(projectsFilter);
    access.gridFilterModelsByView.Proposals.set(proposalsFilter);
    access.orgLevelsInitialized = true;
    access.projectsLoaded = true;

    component.onGridReady({ api: gridApiMock } as GridReadyEvent);
    expect(gridApiMock.setFilterModel).toHaveBeenLastCalledWith(projectsFilter);

    access.updateViewState('Proposals');
    vi.runAllTimers();

    expect(gridApiMock.setFilterModel).toHaveBeenLastCalledWith(proposalsFilter);

    access.updateViewState('Projects');
    vi.runAllTimers();

    expect(gridApiMock.setFilterModel).toHaveBeenLastCalledWith(projectsFilter);
    vi.useRealTimers();
  });

  it('should render separate subscription controls for projects and proposals', () => {
    const access = component as unknown as {
      canManageSubscriptions: { set: (value: boolean) => void };
      subscriptionStates: () => {
        view: 'Projects' | 'Proposals';
        label: string;
        status: 'Subscribed' | 'Paused' | 'Not Subscribed';
      }[];
    };
    access.canManageSubscriptions.set(true);

    expect(access.subscriptionStates()).toEqual([
      expect.objectContaining({
        view: 'Projects',
        label: 'Projects',
        status: 'Not Subscribed',
      }),
      expect.objectContaining({
        view: 'Proposals',
        label: 'Proposals',
        status: 'Not Subscribed',
      }),
    ]);
  });

  it('should keep subscription button highlighting tied to the active tab', () => {
    const access = component as unknown as {
      canManageSubscriptions: { set: (value: boolean) => void };
      subscriptionDialogView: () => 'Projects' | 'Proposals';
      openSubscriptionDialog: (view: 'Projects' | 'Proposals') => void;
      viewState: () => 'Projects' | 'Proposals';
    };
    access.canManageSubscriptions.set(true);

    expect(access.viewState()).toBe('Projects');
    expect(access.subscriptionDialogView()).toBe('Projects');

    access.openSubscriptionDialog('Proposals');

    expect(access.viewState()).toBe('Projects');
    expect(access.subscriptionDialogView()).toBe('Proposals');
  });

  it('should select the matching subscription for the targeted dialog view', () => {
    const now = Date.now();
    const projectsSubscription: EmailSubscriptionViewModel = {
      id: 1,
      moduleCode: 'NewProjects',
      subject: 'New Signed Projects',
      filterConfig: { chargeType: 'R' },
      subscriberDisplayName: 'Test User',
      isActive: true,
      rollingWindowDays: 1,
      timeZoneId: 'Etc/UTC',
      schedule: { type: 'daily', hour: 8, minute: 0 },
      createdUtc: now - 1000,
      modifiedUtc: now - 1000,
      consecutiveFailures: 0,
    };
    const proposalsSubscription: EmailSubscriptionViewModel = {
      ...projectsSubscription,
      id: 2,
      subject: 'New Proposals',
      filterConfig: { chargeType: 'P' },
      modifiedUtc: now,
    };

    const access = component as unknown as {
      canManageSubscriptions: { set: (value: boolean) => void };
      subscriptions: { set: (value: EmailSubscriptionViewModel[]) => void };
      openSubscriptionDialog: (view: 'Projects' | 'Proposals') => void;
      editableSubscription: () => EmailSubscriptionViewModel | null;
    };
    access.canManageSubscriptions.set(true);
    access.subscriptions.set([projectsSubscription, proposalsSubscription]);

    access.openSubscriptionDialog('Projects');
    expect(access.editableSubscription()?.id).toBe(1);

    access.openSubscriptionDialog('Proposals');
    expect(access.editableSubscription()?.id).toBe(2);
  });

  it('should show subscribed for active subscriptions', () => {
    const now = Date.now();
    const projectsSubscription: EmailSubscriptionViewModel = {
      id: 1,
      moduleCode: 'NewProjects',
      subject: 'New Signed Projects',
      filterConfig: { chargeType: 'R' },
      subscriberDisplayName: 'Test User',
      isActive: true,
      rollingWindowDays: 1,
      timeZoneId: 'Etc/UTC',
      schedule: { type: 'daily', hour: 8, minute: 0 },
      createdUtc: now - 1000,
      modifiedUtc: now - 1000,
      consecutiveFailures: 0,
    };

    const access = component as unknown as {
      subscriptionStates: () => {
        view: 'Projects' | 'Proposals';
        label: string;
        status: 'Subscribed' | 'Paused' | 'Not Subscribed';
      }[];
      subscriptions: { set: (value: EmailSubscriptionViewModel[]) => void };
    };
    access.subscriptions.set([projectsSubscription]);

    expect(access.subscriptionStates()).toEqual([
      expect.objectContaining({
        view: 'Projects',
        label: 'Projects',
        status: 'Subscribed',
      }),
      expect.objectContaining({
        view: 'Proposals',
        label: 'Proposals',
        status: 'Not Subscribed',
      }),
    ]);
  });

  it('should initialize the proposals view from the query string', () => {
    activatedRouteMock.snapshot.queryParamMap = convertToParamMap({ view: 'proposals' });

    const proposalFixture = TestBed.createComponent(NewProjectsIndexComponent);
    proposalFixture.detectChanges();

    const proposalComponent = proposalFixture.componentInstance as unknown as {
      viewState: () => 'Projects' | 'Proposals';
    };

    expect(proposalComponent.viewState()).toBe('Proposals');
  });

  it('should load subscriptions for users with the subscription claim', () => {
    currentUserServiceMock.getUser.mockReturnValue(
      of({ id: 'test-id', name: 'Test User', claims: ['NEWPROJECTS_SUBSCRIPTION'] }),
    );

    const authorizedFixture = TestBed.createComponent(NewProjectsIndexComponent);
    authorizedFixture.detectChanges();

    const access = authorizedFixture.componentInstance as unknown as {
      canManageSubscriptions: () => boolean;
    };

    expect(access.canManageSubscriptions()).toBe(true);
    expect(emailSubscriptionServiceMock.getSubscriptions).toHaveBeenCalled();
  });

  it('should not load subscriptions for users without the subscription claim', () => {
    expect(emailSubscriptionServiceMock.getSubscriptions).not.toHaveBeenCalled();

    const access = component as unknown as {
      canManageSubscriptions: () => boolean;
    };

    expect(access.canManageSubscriptions()).toBe(false);
  });
});
