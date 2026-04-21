import { provideZonelessChangeDetection, ɵSIGNAL as SIGNAL } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { DataDashboardService } from 'app/modules/dataDashboards/services/data-dashboard.service';
import { of } from 'rxjs';
import {
  CardViewModel,
  ChartMetricViewModel,
  ChartViewModel,
  DataPointViewModel,
  DateOptionViewModel,
  SectionViewModel,
  TableViewModel,
} from '../../../dataDashboards/viewmodels';
import { ResolvedDateRange } from '../../utils/date-option-resolver';
import { DateOptionDropdownComponent } from '../date-option-dropdown/date-option-dropdown';
import { SectionPreviewComponent } from './section-preview';

describe('SectionPreviewComponent', () => {
  let fixture: ComponentFixture<SectionPreviewComponent>;
  let component: SectionPreviewComponent;
  let dataDashboardService: {
    getDateOptionsBySection: ReturnType<typeof vi.fn>;
    getDataPoints: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    dataDashboardService = {
      getDateOptionsBySection: vi.fn().mockReturnValue(of([])),
      getDataPoints: vi.fn().mockReturnValue(of([])),
    };

    await TestBed.configureTestingModule({
      imports: [SectionPreviewComponent],
      providers: [
        provideZonelessChangeDetection(),
        {
          provide: DataDashboardService,
          useValue: dataDashboardService,
        },
      ],
    }).compileComponents();
  });

  it('should return all chart metrics in display order', () => {
    const metrics = [
      {
        id: 1,
        chartId: 7,
        metricId: 1,
        displayOrder: 2,
        isVisibleByDefault: true,
        color: null,
        chartType: null,
        yAxisId: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 2,
        chartId: 7,
        metricId: 2,
        displayOrder: 0,
        isVisibleByDefault: false,
        color: null,
        chartType: null,
        yAxisId: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
      {
        id: 3,
        chartId: 7,
        metricId: 3,
        displayOrder: 1,
        isVisibleByDefault: true,
        color: null,
        chartType: null,
        yAxisId: null,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as ChartMetricViewModel[];

    createFixture({ chartMetrics: metrics });

    expect(component['getChartMetrics'](7)).toEqual([metrics[1], metrics[2], metrics[0]]);
  });

  it('should clamp item spans to the section column count', () => {
    createFixture({ section: createSection({ columnCount: 3 }) });

    const classes = component['getColumnClasses']({
      id: 1,
      dashboardId: 1,
      cardTypeId: 1,
      metricId: 1,
      sectionId: 10,
      title: 'Wide card',
      description: null,
      displayOrder: 0,
      isActive: true,
      prefix: null,
      suffix: null,
      columnSpan: 4,
      columnOffset: 0,
      createdUtc: 0,
      createdBy: '',
      modifiedUtc: 0,
      modifiedBy: '',
    } as CardViewModel);

    expect(classes).toContain('lg:col-span-3');
    expect(classes).toContain('md:col-span-2');
    expect(classes).not.toContain('lg:col-span-4');
  });

  it('should use a centered header layout when section date options are present', () => {
    dataDashboardService.getDateOptionsBySection.mockReturnValue(of([createQuarterOption()]));

    createFixture({ section: createSection({ content: 'ERG Membership' }) });

    const header = fixture.debugElement.query(
      By.css('.grid.min-h-8.grid-cols-\\[minmax\\(0\\,1fr\\)_auto_minmax\\(0\\,1fr\\)\\]'),
    );

    expect(header).not.toBeNull();
  });

  it('should add right padding to the date picker area when the section is collapsible', () => {
    dataDashboardService.getDateOptionsBySection.mockReturnValue(of([createQuarterOption()]));

    createFixture({
      section: createSection({ content: 'ERG Membership', isCollapsible: true }),
    });

    const actions = fixture.debugElement.query(By.css('.justify-self-end'));

    expect(actions.nativeElement.className).toContain('pr-12');
  });

  it('should top-align the section date picker area within the header row', () => {
    dataDashboardService.getDateOptionsBySection.mockReturnValue(of([createQuarterOption()]));

    createFixture({ section: createSection({ content: 'ERG Membership' }) });

    const actions = fixture.debugElement.query(By.css('.justify-self-end'));

    expect(actions.nativeElement.className).toContain('self-start');
  });

  it('should render section date dropdowns with the compact control height', () => {
    dataDashboardService.getDateOptionsBySection.mockReturnValue(of([createQuarterOption()]));

    createFixture({ section: createSection({ content: 'ERG Membership' }) });
    const dateOptionDropdown = fixture.debugElement.query(By.directive(DateOptionDropdownComponent))
      ?.componentInstance as DateOptionDropdownComponent | undefined;

    expect(fixture.nativeElement.innerHTML).toContain('app-date-option-dropdown');
    expect(dateOptionDropdown?.controlSize()).toBe(40);
  });

  it('should keep all section date options when dashboard constraint is disabled', () => {
    dataDashboardService.getDateOptionsBySection.mockReturnValue(
      of([createAnnualOption(), createQuarterOption()]),
    );

    createFixture({
      section: createSection({ constrainDateOptionsToDashboardRange: false }),
      dashboardRange: {
        startDate: new Date(2026, 0, 1),
        endDate: new Date(2026, 11, 31),
      },
    });

    expect(component['availableSectionDateOptions']().map((option) => option.id)).toEqual([2, 1]);
    expect(component['isSectionDatePickerDisabled']()).toBe(false);
  });

  it('should filter section date options to the active dashboard range when constrained', () => {
    dataDashboardService.getDateOptionsBySection.mockReturnValue(
      of([createAnnualOption(), createQuarterOption()]),
    );

    createFixture({
      section: createSection({ constrainDateOptionsToDashboardRange: true }),
      dashboardRange: {
        startDate: new Date(2026, 0, 1),
        endDate: new Date(2026, 2, 31),
      },
    });

    expect(component['availableSectionDateOptions']().map((option) => option.id)).toEqual([1]);
  });

  it('should select the first valid constrained option when the current selection becomes invalid', () => {
    dataDashboardService.getDateOptionsBySection.mockReturnValue(
      of([
        createQuarterOption({ isDefault: false }),
        createAnnualOption({ displayOrder: 0, isDefault: true }),
      ]),
    );

    createFixture({
      section: createSection({
        constrainDateOptionsToDashboardRange: true,
        content: 'ERG Membership',
      }),
      dashboardRange: {
        startDate: new Date(2026, 0, 1),
        endDate: new Date(2026, 11, 31),
      },
    });

    expect(dataDashboardService.getDataPoints).toHaveBeenCalledWith(
      'ESG',
      new Date(2026, 0, 1),
      new Date(2026, 11, 31),
    );

    dataDashboardService.getDataPoints.mockClear();
    setInputSignal(component.dashboardRange, {
      startDate: new Date(2026, 0, 1),
      endDate: new Date(2026, 2, 31),
    });
    fixture.detectChanges();

    expect(component['availableSectionDateOptions']().map((option) => option.id)).toEqual([1]);
    expect(dataDashboardService.getDataPoints).toHaveBeenCalledWith(
      'ESG',
      new Date(2026, 0, 1),
      new Date(2026, 2, 31),
    );
  });

  it('should disable the constrained section picker and fall back to dashboard data when no options match', () => {
    dataDashboardService.getDateOptionsBySection.mockReturnValue(of([createAnnualOption()]));

    const dashboardDataPoints = [
      {
        id: 91,
        metricId: 5,
        valueTypeId: 1,
        numericValue: 7,
        textValue: null,
        entryDateUtc: 0,
        createdUtc: 0,
        createdBy: '',
        modifiedUtc: 0,
        modifiedBy: '',
      },
    ] as DataPointViewModel[];

    createFixture({
      section: createSection({
        constrainDateOptionsToDashboardRange: true,
        content: 'ERG Membership',
      }),
      dataPoints: dashboardDataPoints,
      dashboardRange: {
        startDate: new Date(2026, 0, 1),
        endDate: new Date(2026, 2, 31),
      },
    });

    expect(component['availableSectionDateOptions']()).toEqual([]);
    expect(component['isSectionDatePickerDisabled']()).toBe(true);
    expect(component['sectionDatePickerPlaceholder']()).toBe('No options in dashboard range');
    expect(component['effectiveDataPoints']()).toEqual(dashboardDataPoints);
  });

  function createFixture(
    overrides: {
      section?: SectionViewModel;
      cards?: CardViewModel[];
      charts?: ChartViewModel[];
      tables?: TableViewModel[];
      chartTypes?: unknown[];
      cardTypes?: { id: number; isMetric: boolean }[];
      chartMetrics?: ChartMetricViewModel[];
      cardAggregations?: Map<number, string>;
      dataPoints?: DataPointViewModel[];
      metricNamesMap?: Map<number, string>;
      unitOfMeasuresMap?: Map<number, string>;
      dashboardRange?: ResolvedDateRange | null;
    } = {},
  ): void {
    fixture = TestBed.createComponent(SectionPreviewComponent);
    component = fixture.componentInstance;
    setInputSignal(component.section, overrides.section ?? createSection());
    setInputSignal(component.cards, overrides.cards ?? []);
    setInputSignal(component.charts, overrides.charts ?? []);
    setInputSignal(component.tables, overrides.tables ?? []);
    setInputSignal(component.chartTypes, overrides.chartTypes ?? []);
    setInputSignal(component.cardTypes, overrides.cardTypes ?? []);
    setInputSignal(component.chartMetrics, overrides.chartMetrics ?? []);
    setInputSignal(component.cardAggregations, overrides.cardAggregations ?? new Map());
    setInputSignal(component.dataPoints, overrides.dataPoints ?? []);
    setInputSignal(component.metricNamesMap, overrides.metricNamesMap ?? new Map());
    setInputSignal(component.unitOfMeasuresMap, overrides.unitOfMeasuresMap ?? new Map());
    setInputSignal(component.dashboardRange, overrides.dashboardRange ?? null);
    fixture.detectChanges();
  }

  function setInputSignal<T>(inputSignal: () => T, value: T): void {
    const node = (
      inputSignal as unknown as {
        [SIGNAL]: { applyValueToInputSignal: (node: unknown, value: T) => void };
      }
    )[SIGNAL];
    node.applyValueToInputSignal(node, value);
  }
});

function createSection(overrides: Partial<SectionViewModel> = {}): SectionViewModel {
  return {
    id: 10,
    dashboardId: 1,
    title: 'Scope 3',
    description: null,
    content: null,
    displayOrder: 0,
    columnCount: 2,
    columnSpan: 1,
    columnOffset: 0,
    isCollapsible: false,
    isCollapsedByDefault: false,
    constrainDateOptionsToDashboardRange: false,
    isActive: true,
    createdUtc: 0,
    createdBy: '',
    modifiedUtc: 0,
    modifiedBy: '',
    ...overrides,
  };
}

function createQuarterOption(overrides: Partial<DateOptionViewModel> = {}): DateOptionViewModel {
  return {
    id: 1,
    dashboardId: 1,
    sectionId: 10,
    label: '2026 - Q1',
    dateRangeType: 'Quarterly',
    relativeCode: null,
    year: 2026,
    month: null,
    quarter: 1,
    customStartDate: '2026-01-01',
    customEndDate: '2026-03-31',
    displayOrder: 0,
    isDefault: true,
    createdUtc: 0,
    createdBy: '',
    modifiedUtc: 0,
    modifiedBy: '',
    ...overrides,
  };
}

function createAnnualOption(overrides: Partial<DateOptionViewModel> = {}): DateOptionViewModel {
  return {
    id: 2,
    dashboardId: 1,
    sectionId: 10,
    label: '2026',
    dateRangeType: 'Annual',
    relativeCode: null,
    year: 2026,
    month: null,
    quarter: null,
    customStartDate: null,
    customEndDate: null,
    displayOrder: 1,
    isDefault: false,
    createdUtc: 0,
    createdBy: '',
    modifiedUtc: 0,
    modifiedBy: '',
    ...overrides,
  };
}
