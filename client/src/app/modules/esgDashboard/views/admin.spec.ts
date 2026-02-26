import type { MockedObject } from 'vitest';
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
  let mockCurrentUserService: Partial<MockedObject<CurrentUserService>>;
  let mockDataDashboardService: Partial<MockedObject<DataDashboardService>>;

  beforeEach(async () => {
    mockCurrentUserService = {
      getUser: vi.fn().mockReturnValue(of({ name: 'Test User', claims: ['ESGDASHBOARD_ADMIN'] })),
    } as Partial<MockedObject<CurrentUserService>>;
    mockDataDashboardService = {
      getCategories: vi.fn(),
      getMetrics: vi.fn(),
      getValueTypes: vi.fn(),
      getUnitOfMeasures: vi.fn(),
      getDataPoints: vi.fn(),
      getDashboards: vi.fn(),
      getChartTypes: vi.fn(),
    } as Partial<MockedObject<DataDashboardService>>;

    await TestBed.configureTestingModule({
      imports: [EsgDashboardAdminView],
      providers: [
        { provide: CurrentUserService, useValue: mockCurrentUserService },
        { provide: DataDashboardService, useValue: mockDataDashboardService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EsgDashboardAdminView);
    component = fixture.componentInstance;

    mockDataDashboardService.getCategories!.mockReturnValue(of([]));
    mockDataDashboardService.getMetrics!.mockReturnValue(of([]));
    mockDataDashboardService.getValueTypes!.mockReturnValue(of([]));
    mockDataDashboardService.getUnitOfMeasures!.mockReturnValue(of([]));
    mockDataDashboardService.getDataPoints!.mockReturnValue(of([]));
    mockDataDashboardService.getDashboards!.mockReturnValue(of([]));
    mockDataDashboardService.getChartTypes!.mockReturnValue(of([]));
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
    mockCurrentUserService.getUser!.mockReturnValue(of({ id: 'test', name: 'Test', claims: [] }));
    component.ngOnInit();
    expect((component as any).isAdmin()).toBe(false);
    expect(mockDataDashboardService.getCategories).not.toHaveBeenCalled();
  });

  it('should load data successfully', () => {
    mockDataDashboardService.getCategories!.mockReturnValue(of<CategoryViewModel[]>([]));
    mockDataDashboardService.getMetrics!.mockReturnValue(of<MetricViewModel[]>([]));
    mockDataDashboardService.getValueTypes!.mockReturnValue(of<ValueTypeViewModel[]>([]));
    mockDataDashboardService.getUnitOfMeasures!.mockReturnValue(of<UnitOfMeasureViewModel[]>([]));
    mockDataDashboardService.getDataPoints!.mockReturnValue(of<DataPointViewModel[]>([]));
    mockDataDashboardService.getDashboards!.mockReturnValue(of<DashboardViewModel[]>([]));
    mockDataDashboardService.getChartTypes!.mockReturnValue(of<ChartTypeViewModel[]>([]));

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

  it('should handle load data error', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    mockDataDashboardService.getCategories!.mockReturnValue(
      throwError(() => new Error('Test error')),
    );

    component.ngOnInit();
    await vi.waitFor(() => {
      expect((component as any).isLoading()).toBe(false);
      expect(console.error).toHaveBeenCalledWith('Failed to load admin data', expect.any(Error));
    });
  });

  it('should set active tab', () => {
    (component as any).activeTab.set('dashboards');
    expect((component as any).activeTab()).toBe('dashboards');
  });

  it('should refresh data on loadData call', () => {
    mockDataDashboardService.getCategories!.mockReturnValue(
      of([
        { id: 1, name: 'Test', createdUtc: 0, createdBy: '', modifiedUtc: 0, modifiedBy: '' },
      ] as CategoryViewModel[]),
    );
    mockDataDashboardService.getMetrics!.mockReturnValue(of<MetricViewModel[]>([]));
    mockDataDashboardService.getValueTypes!.mockReturnValue(of<ValueTypeViewModel[]>([]));
    mockDataDashboardService.getUnitOfMeasures!.mockReturnValue(of<UnitOfMeasureViewModel[]>([]));
    mockDataDashboardService.getDataPoints!.mockReturnValue(of([] as any));
    mockDataDashboardService.getDashboards!.mockReturnValue(of([] as any));
    mockDataDashboardService.getChartTypes!.mockReturnValue(of([] as any));

    (component as any).loadData();
    expect((component as any).categories()).toEqual([
      { id: 1, name: 'Test', createdUtc: 0, createdBy: '', modifiedUtc: 0, modifiedBy: '' },
    ]);
  });
});
