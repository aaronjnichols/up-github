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
    cardForm: { controls: { metricId: { patchValue: (value: number) => void } } };
    selectedStartDate: { (): string; set: (value: string) => void };
    selectedEndDate: { (): string; set: (value: string) => void };
    previewDataPoints: () => DataPointViewModel[];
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
});

function formatDateToISO(date: Date): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}
