import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  CardTypeViewModel,
  DataPointViewModel,
  MetricViewModel,
  SectionViewModel,
} from '../../../dataDashboards/viewmodels';
import { CardFormComponent } from './card-form';

describe('CardFormComponent', () => {
  let component: CardFormComponent;
  let fixture: ComponentFixture<CardFormComponent>;
  type CardFormTestAccess = CardFormComponent & {
    cardForm: {
      controls: {
        cardTypeId: { patchValue: (value: number) => void };
        metricId: { patchValue: (value: number) => void };
        roundEnabled: { patchValue: (value: boolean) => void; value: boolean };
        roundMode: { patchValue: (value: string) => void; value: string };
        roundDecimalPlaces: { patchValue: (value: string) => void; value: string };
        prefix: { patchValue: (value: string) => void };
        suffix: { patchValue: (value: string) => void };
      };
    };
    selectedStartDate: { (): string; set: (value: string) => void };
    selectedEndDate: { (): string; set: (value: string) => void };
    previewDataPoints: () => DataPointViewModel[];
    testValueControl: { patchValue: (value: string) => void };
    testRenderedValue: () => string | null;
  };

  const metricCardType: CardTypeViewModel = {
    id: 1,
    code: 'metric',
    name: 'Metric',
    description: null,
    isMetric: true,
    createdUtc: 0,
    createdBy: 'user',
    modifiedUtc: 0,
    modifiedBy: 'user',
  };

  const metrics: MetricViewModel[] = [
    {
      id: 10,
      categoryId: 1,
      name: 'Scope 1',
      dataType: 'Numeric',
      unitOfMeasureId: 1,
      createdUtc: 0,
      createdBy: 'user',
      modifiedUtc: 0,
      modifiedBy: 'user',
    },
  ];

  const sections: SectionViewModel[] = [];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CardFormComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(CardFormComponent);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('isOpen', true);
    fixture.componentRef.setInput('cardTypes', [metricCardType]);
    fixture.componentRef.setInput('metrics', metrics);
    fixture.componentRef.setInput('sections', sections);
    fixture.componentRef.setInput('dataPoints', [] as DataPointViewModel[]);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should default preview date range to the last year window', () => {
    const testAccess = component as CardFormTestAccess;
    const now = new Date();
    const expectedStart = new Date(now.getFullYear(), now.getMonth() - 12, 1);
    const expectedEnd = new Date(now.getFullYear(), now.getMonth() + 1, 0);

    expect(testAccess.selectedStartDate()).toBe(formatDateToISO(expectedStart));
    expect(testAccess.selectedEndDate()).toBe(formatDateToISO(expectedEnd));
  });

  it('should filter preview data points by selected metric and date range', () => {
    const testAccess = component as CardFormTestAccess;
    const dataPoints: DataPointViewModel[] = [
      {
        id: 1,
        metricId: 10,
        valueTypeId: 1,
        numericValue: 100,
        textValue: null,
        entryDateUtc: Date.parse('2025-06-01T12:00:00.000Z'),
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 2,
        metricId: 10,
        valueTypeId: 1,
        numericValue: 200,
        textValue: null,
        entryDateUtc: Date.parse('2024-05-01T12:00:00.000Z'),
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
      {
        id: 3,
        metricId: 11,
        valueTypeId: 1,
        numericValue: 300,
        textValue: null,
        entryDateUtc: Date.parse('2025-06-01T12:00:00.000Z'),
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];

    fixture.componentRef.setInput('dataPoints', dataPoints);
    testAccess.cardForm.controls.metricId.patchValue(10);
    testAccess.selectedStartDate.set('2025-01-01');
    testAccess.selectedEndDate.set('2025-12-31');
    fixture.detectChanges();

    const previewData = testAccess.previewDataPoints();
    expect(previewData).toHaveLength(1);
    expect(previewData[0].id).toBe(1);
  });

  it('should return no preview data when selected metric has no entries in the range', () => {
    const testAccess = component as CardFormTestAccess;
    const dataPoints: DataPointViewModel[] = [
      {
        id: 1,
        metricId: 10,
        valueTypeId: 1,
        numericValue: 100,
        textValue: null,
        entryDateUtc: Date.parse('2025-06-01T12:00:00.000Z'),
        createdUtc: 0,
        createdBy: 'user',
        modifiedUtc: 0,
        modifiedBy: 'user',
      },
    ];

    fixture.componentRef.setInput('dataPoints', dataPoints);
    testAccess.cardForm.controls.metricId.patchValue(10);
    testAccess.selectedStartDate.set('2026-01-01');
    testAccess.selectedEndDate.set('2026-12-31');
    fixture.detectChanges();

    const previewData = testAccess.previewDataPoints();
    expect(previewData).toEqual([]);
  });

  it('should compute test output using rounding settings', () => {
    const testAccess = component as CardFormTestAccess;

    testAccess.cardForm.controls.prefix.patchValue('$');
    testAccess.cardForm.controls.suffix.patchValue(' kWh');
    testAccess.cardForm.controls.roundEnabled.patchValue(true);
    testAccess.cardForm.controls.roundMode.patchValue('awayFromZero');
    testAccess.cardForm.controls.roundDecimalPlaces.patchValue('2');
    testAccess.testValueControl.patchValue('12.346');
    fixture.detectChanges();

    expect(testAccess.testRenderedValue()).toBe('$12.35 kWh');
  });

  it('should load rounding settings when editing a card', () => {
    fixture.componentRef.setInput('isEditing', true);
    fixture.componentRef.setInput('card', {
      id: 1,
      dashboardId: 1,
      cardTypeId: metricCardType.id,
      metricId: 10,
      sectionId: null,
      title: 'Rounded Card',
      description: null,
      displayOrder: 0,
      isActive: true,
      showBorder: true,
      showAggregationStrategy: true,
      prefix: '$',
      suffix: ' kWh',
      columnSpan: 1,
      columnOffset: 0,
      content: null,
      metricTextSize: 'text-4xl',
      metricTextColor: 'text-base-content',
      metricContentJustify: 'text-center',
      contentVerticalAlign: 'vertical-center',
      roundEnabled: true,
      roundMode: 'awayFromZero',
      roundDecimalPlaces: 3,
      createdUtc: 0,
      createdBy: 'user',
      modifiedUtc: 0,
      modifiedBy: 'user',
    });
    fixture.detectChanges();

    const testAccess = component as CardFormTestAccess;

    expect(testAccess.cardForm.controls.roundEnabled.value).toBe(true);
    expect(testAccess.cardForm.controls.roundMode.value).toBe('awayFromZero');
    expect(testAccess.cardForm.controls.roundDecimalPlaces.value).toBe('3');
  });

  it('should cap loaded rounding decimal places to the supported maximum', () => {
    fixture.componentRef.setInput('isEditing', true);
    fixture.componentRef.setInput('card', {
      id: 1,
      dashboardId: 1,
      cardTypeId: metricCardType.id,
      metricId: 10,
      sectionId: null,
      title: 'Rounded Card',
      description: null,
      displayOrder: 0,
      isActive: true,
      showBorder: true,
      showAggregationStrategy: true,
      prefix: '$',
      suffix: ' kWh',
      columnSpan: 1,
      columnOffset: 0,
      content: null,
      metricTextSize: 'text-4xl',
      metricTextColor: 'text-base-content',
      metricContentJustify: 'text-center',
      contentVerticalAlign: 'vertical-center',
      roundEnabled: true,
      roundMode: 'awayFromZero',
      roundDecimalPlaces: 101,
      createdUtc: 0,
      createdBy: 'user',
      modifiedUtc: 0,
      modifiedBy: 'user',
    });
    fixture.detectChanges();

    const testAccess = component as CardFormTestAccess;

    expect(testAccess.cardForm.controls.roundDecimalPlaces.value).toBe('100');
  });

  it('should emit rounding settings on save', () => {
    const saveSpy = vi.fn();
    component.save.subscribe(saveSpy);

    const testAccess = component as CardFormTestAccess;
    testAccess.cardForm.controls.cardTypeId.patchValue(1);
    testAccess.cardForm.controls.metricId.patchValue(10);
    testAccess.cardForm.controls.roundEnabled.patchValue(true);
    testAccess.cardForm.controls.roundMode.patchValue('down');
    testAccess.cardForm.controls.roundDecimalPlaces.patchValue('1');

    component['onSubmit']();

    expect(saveSpy).toHaveBeenCalledWith(
      expect.objectContaining({
        roundEnabled: true,
        roundMode: 'down',
        roundDecimalPlaces: 1,
      }),
    );
  });

  it('should cap rounding decimal places on save', () => {
    const saveSpy = vi.fn();
    component.save.subscribe(saveSpy);

    const testAccess = component as CardFormTestAccess;
    testAccess.cardForm.controls.cardTypeId.patchValue(1);
    testAccess.cardForm.controls.metricId.patchValue(10);
    testAccess.cardForm.controls.roundEnabled.patchValue(true);
    testAccess.cardForm.controls.roundMode.patchValue('down');
    testAccess.cardForm.controls.roundDecimalPlaces.patchValue('101');

    component['onSubmit']();

    expect(saveSpy).toHaveBeenCalledWith(
      expect.objectContaining({
        roundEnabled: true,
        roundMode: 'down',
        roundDecimalPlaces: 100,
      }),
    );
  });
});

function formatDateToISO(date: Date): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}
