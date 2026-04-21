import { provideZonelessChangeDetection, ɵSIGNAL as SIGNAL } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { of } from 'rxjs';
import {
  CategoryViewModel,
  MetricViewModel,
  UnitOfMeasureViewModel,
} from '../../../dataDashboards/viewmodels';
import { EsgMetricManagementComponent } from './metric-management';

describe('EsgMetricManagementComponent', () => {
  let fixture: ComponentFixture<EsgMetricManagementComponent>;
  let component: EsgMetricManagementComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EsgMetricManagementComponent],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: DataDashboardService,
          useValue: {
            addMetric: vi.fn().mockReturnValue(of({})),
            addUnitOfMeasure: vi.fn().mockReturnValue(of({})),
            removeMetric: vi.fn().mockReturnValue(of(undefined)),
            updateMetric: vi.fn().mockReturnValue(of({})),
          },
        },
      ],
    })
      .overrideComponent(EsgMetricManagementComponent, {
        set: {
          template: '',
        },
      })
      .compileComponents();

    fixture = TestBed.createComponent(EsgMetricManagementComponent);
    component = fixture.componentInstance;
    setInputSignal(component.metrics, [createMetric()]);
    setInputSignal(component.categories, [createCategory()]);
    setInputSignal(component.unitOfMeasures, [createUnitOfMeasure()]);
    fixture.detectChanges();
  });

  it('should format category filter entries with the category label', () => {
    const categoryColumn = component['columnDefs']().find(
      (column) => column.headerName === 'Category',
    );
    const valueFormatter = categoryColumn?.filterParams?.valueFormatter as
      | ((params: { value: string }) => string)
      | undefined;

    const formattedValue = valueFormatter?.({ value: 'Social' });

    expect(formattedValue).toBe('Social');
  });

  it('should format unit of measure filter entries with the unit label', () => {
    const unitColumn = component['columnDefs']().find(
      (column) => column.headerName === 'Unit of Measure',
    );
    const valueFormatter = unitColumn?.filterParams?.valueFormatter as
      | ((params: { value: string }) => string)
      | undefined;

    const formattedValue = valueFormatter?.({ value: 'Count' });

    expect(formattedValue).toBe('Count');
  });

  it('should keep rendering row values from numeric ids', () => {
    const categoryColumn = component['columnDefs']().find(
      (column) => column.headerName === 'Category',
    );
    const unitColumn = component['columnDefs']().find(
      (column) => column.headerName === 'Unit of Measure',
    );
    const categoryValueFormatter = categoryColumn?.valueFormatter as
      | ((params: { value: number }) => string)
      | undefined;
    const unitValueFormatter = unitColumn?.valueFormatter as
      | ((params: { value: number }) => string)
      | undefined;

    const categoryValue = categoryValueFormatter?.({ value: 1 });
    const unitValue = unitValueFormatter?.({ value: 10 });

    expect(categoryValue).toBe('Social');
    expect(unitValue).toBe('Count');
  });

  function setInputSignal<T>(inputSignal: () => T, value: T): void {
    const node = (
      inputSignal as unknown as {
        [SIGNAL]: { applyValueToInputSignal: (node: unknown, value: T) => void };
      }
    )[SIGNAL];
    node.applyValueToInputSignal(node, value);
  }
});

function createCategory(overrides: Partial<CategoryViewModel> = {}): CategoryViewModel {
  return {
    id: 1,
    applicationCode: 'ESG',
    name: 'Social',
    createdUtc: 0,
    createdBy: '',
    modifiedUtc: 0,
    modifiedBy: '',
    ...overrides,
  };
}

function createMetric(overrides: Partial<MetricViewModel> = {}): MetricViewModel {
  return {
    id: 100,
    categoryId: 1,
    name: 'ERG Membership',
    dataType: 'Numeric',
    unitOfMeasureId: 10,
    createdUtc: 0,
    createdBy: '',
    modifiedUtc: 0,
    modifiedBy: '',
    ...overrides,
  };
}

function createUnitOfMeasure(
  overrides: Partial<UnitOfMeasureViewModel> = {},
): UnitOfMeasureViewModel {
  return {
    id: 10,
    name: 'Count',
    createdUtc: 0,
    createdBy: '',
    modifiedUtc: 0,
    modifiedBy: '',
    ...overrides,
  };
}
