import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ReactiveFormsModule } from '@angular/forms';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { of } from 'rxjs';
import { DashboardViewModel, MetricViewModel } from '../../../dataDashboards/viewmodels';
import { EsgDashboardManagementComponent } from './dashboard-management';

describe('EsgDashboardManagementComponent', () => {
  let component: EsgDashboardManagementComponent;
  let fixture: ComponentFixture<EsgDashboardManagementComponent>;

  const mockDashboards: DashboardViewModel[] = [
    {
      id: 1,
      applicationCode: 'ESG',
      name: 'Test Dashboard',
      description: 'A test dashboard',
      isPublic: true,
      displayOrder: 0,
      columnCount: 2,
      showDateRangePicker: false,
      createdUtc: 0,
      createdBy: 'user1',
      modifiedUtc: 0,
      modifiedBy: 'user1',
    },
  ];

  const mockMetrics: MetricViewModel[] = [
    {
      id: 1,
      categoryId: 1,
      name: 'Revenue',
      dataType: 'Numeric',
      unitOfMeasureId: 1,
      createdUtc: 0,
      createdBy: 'user1',
      modifiedUtc: 0,
      modifiedBy: 'user1',
    },
  ];

  beforeEach(async () => {
    const spy = {
      getChartTypes: vi.fn(),
      getChartsByDashboard: vi.fn(),
      getChartById: vi.fn(),
      addChart: vi.fn(),
      updateChart: vi.fn(),
      removeChart: vi.fn(),
      getChartMetrics: vi.fn(),
      addChartMetric: vi.fn(),
      removeChartMetric: vi.fn(),
      addDashboard: vi.fn(),
      updateDashboard: vi.fn(),
      removeDashboard: vi.fn(),
      getSectionsByDashboard: vi.fn().mockReturnValue(of([])),
      addSection: vi.fn().mockReturnValue(of({})),
      updateSection: vi.fn().mockReturnValue(of({})),
      getCardsByDashboard: vi.fn().mockReturnValue(of([])),
      getCardById: vi.fn().mockReturnValue(of(null)),
      getDateOptionsByDashboard: vi.fn().mockReturnValue(of([])),
      getDateOptionsBySection: vi.fn().mockReturnValue(of([])),
      getTableById: vi.fn().mockReturnValue(of(null)),
      getTablesByDashboard: vi.fn().mockReturnValue(of([])),
      getCardTypes: vi.fn().mockReturnValue(of([])),
    };

    spy.getChartMetrics.mockReturnValue(of([]));
    spy.getChartTypes.mockReturnValue(of([]));
    spy.getChartsByDashboard.mockReturnValue(of([]));

    await TestBed.configureTestingModule({
      imports: [EsgDashboardManagementComponent, ReactiveFormsModule],
      providers: [{ provide: DataDashboardService, useValue: spy }],
    }).compileComponents();

    fixture = TestBed.createComponent(EsgDashboardManagementComponent);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('dashboards', mockDashboards);
    fixture.componentRef.setInput('metrics', mockMetrics);
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should include textColor when saving a section', () => {
    const service = TestBed.inject(DataDashboardService);
    (
      component as unknown as { currentDashboard: { set: (v: DashboardViewModel) => void } }
    ).currentDashboard.set(mockDashboards[0]);

    const formValue = {
      title: 'New Section',
      description: 'Section Description',
      columnCount: 2,
      columnSpan: 2,
      isCollapsible: true,
      isCollapsedByDefault: false,
      backgroundColor: 'bg-primary',
      borderStyle: 'solid',
      borderColor: 'border-base-100',
      showBorder: true,
      titleJustify: 'center',
      descriptionJustify: 'left',
      textColor: 'text-error',
      padding: 'p-4',
      isActive: true,
    };

    (component as unknown as { saveSection: (v: typeof formValue) => void }).saveSection(formValue);

    expect(service.addSection).toHaveBeenCalledWith(
      expect.objectContaining({
        textColor: 'text-error',
      }),
    );
  });

  it('should request inactive dashboard content explicitly for admin management', () => {
    const service = TestBed.inject(DataDashboardService);

    (
      component as unknown as { openChartsDialog: (v: DashboardViewModel) => void }
    ).openChartsDialog(mockDashboards[0]);

    expect(service.getCardsByDashboard).toHaveBeenCalledWith(mockDashboards[0].id, true);
    expect(service.getChartsByDashboard).toHaveBeenCalledWith(mockDashboards[0].id, true);
    expect(service.getTablesByDashboard).toHaveBeenCalledWith(mockDashboards[0].id, true);
  });
});
