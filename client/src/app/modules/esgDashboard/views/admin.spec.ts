/* eslint-disable @typescript-eslint/no-explicit-any */

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { of, throwError } from 'rxjs';
import {
  CategoryViewModel,
  ChartTypeViewModel,
  DashboardViewModel,
  DataPointViewModel,
  MetricViewModel,
  UnitOfMeasureViewModel,
  ValueTypeViewModel,
} from '../../dataDashboards/viewmodels';
import { EsgDashboardAdminView } from './admin';

describe('EsgDashboardAdminView', () => {
  let component: EsgDashboardAdminView;
  let fixture: ComponentFixture<EsgDashboardAdminView>;
  let mockCurrentUserService: jasmine.SpyObj<CurrentUserService>;
  let mockDataDashboardService: jasmine.SpyObj<DataDashboardService>;

  beforeEach(async () => {
    mockCurrentUserService = jasmine.createSpyObj('CurrentUserService', [], {
      getUser: jasmine
        .createSpy('getUser')
        .and.returnValue(of({ name: 'Test User', claims: ['ESG_DASHBOARD_ADMIN'] })),
    });
    mockDataDashboardService = jasmine.createSpyObj('DataDashboardService', [
      'getCategories',
      'getMetrics',
      'getValueTypes',
      'getUnitOfMeasures',
      'getDataPoints',
      'getDashboards',
      'getChartTypes',
    ]);

    await TestBed.configureTestingModule({
      imports: [EsgDashboardAdminView],
      providers: [
        { provide: CurrentUserService, useValue: mockCurrentUserService },
        { provide: DataDashboardService, useValue: mockDataDashboardService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EsgDashboardAdminView);
    component = fixture.componentInstance;

    mockDataDashboardService.getCategories.and.returnValue(of([]));
    mockDataDashboardService.getMetrics.and.returnValue(of([]));
    mockDataDashboardService.getValueTypes.and.returnValue(of([]));
    mockDataDashboardService.getUnitOfMeasures.and.returnValue(of([]));
    mockDataDashboardService.getDataPoints.and.returnValue(of([]));
    mockDataDashboardService.getDashboards.and.returnValue(of([]));
    mockDataDashboardService.getChartTypes.and.returnValue(of([]));
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize admin status on init', () => {
    component.ngOnInit();
    expect((component as any).isAdmin()).toBe(true);
    expect(mockCurrentUserService.getUser).toHaveBeenCalled();
  });

  it('should not load data if not admin', () => {
    mockCurrentUserService.getUser.and.returnValue(of({ name: 'Test', claims: [] }));
    component.ngOnInit();
    expect((component as any).isAdmin()).toBe(false);
    expect(mockDataDashboardService.getCategories).not.toHaveBeenCalled();
  });

  it('should load data successfully', () => {
    mockDataDashboardService.getCategories.and.returnValue(of<CategoryViewModel[]>([]));
    mockDataDashboardService.getMetrics.and.returnValue(of<MetricViewModel[]>([]));
    mockDataDashboardService.getValueTypes.and.returnValue(of<ValueTypeViewModel[]>([]));
    mockDataDashboardService.getUnitOfMeasures.and.returnValue(of<UnitOfMeasureViewModel[]>([]));
    mockDataDashboardService.getDataPoints.and.returnValue(of<DataPointViewModel[]>([]));
    mockDataDashboardService.getDashboards.and.returnValue(of<DashboardViewModel[]>([]));
    mockDataDashboardService.getChartTypes.and.returnValue(of<ChartTypeViewModel[]>([]));

    component.ngOnInit();
    expect((component as any).isLoading()).toBe(false);
    expect((component as any).categories()).toEqual([]);
    expect((component as any).metrics()).toEqual([]);
    expect((component as any).valueTypes()).toEqual([]);
    expect((component as any).unitOfMeasures()).toEqual([]);
    expect((component as any).dataPoints()).toEqual([]);
    expect((component as any).dashboards()).toEqual([]);
    expect((component as any).chartTypes()).toEqual([]);
  });

  it('should handle load data error', () => {
    spyOn(console, 'error');
    mockDataDashboardService.getCategories.and.returnValue(
      throwError(() => new Error('Test error')),
    );

    component.ngOnInit();
    expect((component as any).isLoading()).toBe(false);
    expect(console.error).toHaveBeenCalledWith('Failed to load admin data', jasmine.any(Error));
  });

  it('should set active tab', () => {
    (component as any).activeTab.set('dashboards');
    expect((component as any).activeTab()).toBe('dashboards');
  });

  it('should refresh data on loadData call', () => {
    mockDataDashboardService.getCategories.and.returnValue(
      of([
        { id: 1, name: 'Test', createdUtc: 0, createdBy: '', modifiedUtc: 0, modifiedBy: '' },
      ] as CategoryViewModel[]),
    );
    mockDataDashboardService.getMetrics.and.returnValue(of<MetricViewModel[]>([]));
    mockDataDashboardService.getValueTypes.and.returnValue(of<ValueTypeViewModel[]>([]));
    mockDataDashboardService.getUnitOfMeasures.and.returnValue(of<UnitOfMeasureViewModel[]>([]));
    mockDataDashboardService.getDataPoints.and.returnValue(of([] as any));
    mockDataDashboardService.getDashboards.and.returnValue(of([] as any));
    mockDataDashboardService.getChartTypes.and.returnValue(of([] as any));

    (component as any).loadData();
    expect((component as any).categories()).toEqual([
      { id: 1, name: 'Test', createdUtc: 0, createdBy: '', modifiedUtc: 0, modifiedBy: '' },
    ]);
  });
});
