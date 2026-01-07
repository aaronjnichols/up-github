import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { NO_ERRORS_SCHEMA, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { GridApi, GridReadyEvent } from 'ag-grid-community';
import { NewProjectsService } from 'app/modules/newProjects/services/new-projects';
import NewProjectsIndexComponent from 'app/modules/newProjects/views/index/index';
import { CacheKeys, CacheService } from 'app/services/cache/cache-service';
import { of } from 'rxjs';

describe('NewProjectsIndexComponent', () => {
  let component: NewProjectsIndexComponent;
  let fixture: ComponentFixture<NewProjectsIndexComponent>;
  let cacheService: CacheService;

  beforeEach(async () => {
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

  it('should reset settings', () => {
    const storeSpy = vi.spyOn(cacheService, 'store');
    const gridApiMock = {
      resetColumnState: vi.fn(),
      setFilterModel: vi.fn(),
      getColumnState: vi.fn().mockReturnValue([]),
      getFilterModel: vi.fn().mockReturnValue({}),
    } as unknown as GridApi;

    component.onGridReady({ api: gridApiMock } as GridReadyEvent);

    (component as unknown as { resetSettings: () => void }).resetSettings();

    expect(storeSpy).toHaveBeenCalledWith(CacheKeys.NewProjectsSelectedProfitCenters, []);
    expect(storeSpy).toHaveBeenCalledWith(CacheKeys.NewProjectsGridColumnState, []);
    expect(storeSpy).toHaveBeenCalledWith(CacheKeys.NewProjectsGridFilterModel, null);
    expect(gridApiMock.resetColumnState).toHaveBeenCalled();
    expect(gridApiMock.setFilterModel).toHaveBeenCalledWith({
      contract: {
        filterType: 'number',
        type: 'greaterThan',
        filter: 5000,
      },
    });
  });

  it('should correctly report if settings are saved', () => {
    const comp = component as unknown as {
      hasSettingsSaved: () => boolean;
      gridApi: GridApi;
      persistGridState: () => void;
      resetSettings: () => void;
      isInitialLoad: boolean;
    };

    // Initially no settings saved
    expect(comp.hasSettingsSaved()).toBe(false);

    // Mock grid state change
    const gridApiMock = {
      getColumnState: vi.fn().mockReturnValue([{ colId: 'name', hide: true }]),
      getFilterModel: vi.fn().mockReturnValue({ name: { filterType: 'text', filter: 'test' } }),
      resetColumnState: vi.fn(),
      setFilterModel: vi.fn(),
    } as unknown as GridApi;

    comp.gridApi = gridApiMock;
    comp.isInitialLoad = false;
    comp.persistGridState();

    expect(comp.hasSettingsSaved()).toBe(true);

    // Reset settings
    comp.resetSettings();
    expect(comp.hasSettingsSaved()).toBe(false);
  });

  it('should stay disabled on load if no customizations are stored', () => {
    const comp = component as unknown as {
      hasSettingsSaved: () => boolean;
      onGridReady: (event: GridReadyEvent) => void;
    };

    const gridApiMock = {
      setFilterModel: vi.fn(),
      getColumnState: vi.fn().mockReturnValue([]),
      getFilterModel: vi.fn().mockReturnValue({}),
      applyColumnState: vi.fn(),
    } as unknown as GridApi;

    // Clear cache to ensure no settings are stored
    vi.spyOn(cacheService, 'retrieve').mockReturnValue(null);

    comp.onGridReady({ api: gridApiMock } as GridReadyEvent);

    expect(comp.hasSettingsSaved()).toBe(false);
  });
});
