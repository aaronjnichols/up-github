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
      unitOfMeasureId: 1,
      createdUtc: 0,
      createdBy: 'user1',
      modifiedUtc: 0,
      modifiedBy: 'user1',
    },
  ];

  beforeEach(async () => {
    const spy = jasmine.createSpyObj('EsgDashboardService', [
      'getChartTypes',
      'getChartsByDashboard',
      'addChart',
      'updateChart',
      'removeChart',
      'getChartMetrics',
      'addChartMetric',
      'removeChartMetric',
      'addDashboard',
      'updateDashboard',
      'removeDashboard',
    ]);

    spy.getChartMetrics.and.returnValue(of([]));
    spy.getChartTypes.and.returnValue(of([]));
    spy.getChartsByDashboard.and.returnValue(of([]));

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
});
