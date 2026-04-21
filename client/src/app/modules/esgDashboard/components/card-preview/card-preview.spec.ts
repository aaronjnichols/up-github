import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DataPointViewModel } from '../../../dataDashboards/viewmodels';
import { CardPreviewComponent } from './card-preview';

describe('CardPreviewComponent', () => {
  let component: CardPreviewComponent;
  let fixture: ComponentFixture<CardPreviewComponent>;

  const createDataPoint = (
    metricId: number,
    value: number,
    entryDateUtc: number,
  ): DataPointViewModel => ({
    id: 1,
    metricId,
    valueTypeId: 1,
    numericValue: value,
    textValue: null,
    entryDateUtc,
    createdUtc: Date.now(),
    createdBy: 'test',
    modifiedUtc: Date.now(),
    modifiedBy: 'test',
  });
  const createTextDataPoint = (
    metricId: number,
    value: string,
    entryDateUtc: number,
  ): DataPointViewModel => ({
    id: 1,
    metricId,
    valueTypeId: 1,
    numericValue: null,
    textValue: value,
    entryDateUtc,
    createdUtc: Date.now(),
    createdBy: 'test',
    modifiedUtc: Date.now(),
    modifiedBy: 'test',
  });

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CardPreviewComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(CardPreviewComponent);
    component = fixture.componentInstance;

    fixture.componentRef.setInput('dataPoints', []);

    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should calculate average aggregation correctly', () => {
    const now = Date.now();
    const dataPoints = [
      createDataPoint(1, 10, now),
      createDataPoint(1, 20, now),
      createDataPoint(1, 30, now),
    ];

    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.componentRef.setInput('aggregationStrategy', 'average');
    fixture.detectChanges();

    expect(component['value']()).toBe(20);
    expect(component['formattedValue']()).toBe('20');
  });

  it('should apply round up formatting to metric values', () => {
    const now = Date.now();
    const dataPoints = [createDataPoint(1, 10.111, now), createDataPoint(1, 10.112, now)];

    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.componentRef.setInput('aggregationStrategy', 'average');
    fixture.componentRef.setInput('roundEnabled', true);
    fixture.componentRef.setInput('roundMode', 'up');
    fixture.componentRef.setInput('roundDecimalPlaces', 2);
    fixture.detectChanges();

    expect(component['value']()).toBe(10.1115);
    expect(component['formattedValue']()).toBe('10.12');
  });

  it('should apply round down formatting to metric values', () => {
    const now = Date.now();
    const dataPoints = [createDataPoint(1, 10.119, now)];

    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.componentRef.setInput('roundEnabled', true);
    fixture.componentRef.setInput('roundMode', 'down');
    fixture.componentRef.setInput('roundDecimalPlaces', 2);
    fixture.detectChanges();

    expect(component['formattedValue']()).toBe('10.11');
  });

  it('should apply away from zero formatting to metric values', () => {
    const now = Date.now();
    const dataPoints = [createDataPoint(1, 10.125, now)];

    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.componentRef.setInput('roundEnabled', true);
    fixture.componentRef.setInput('roundMode', 'awayFromZero');
    fixture.componentRef.setInput('roundDecimalPlaces', 2);
    fixture.detectChanges();

    expect(component['formattedValue']()).toBe('10.13');
  });

  it('should calculate sum aggregation correctly', () => {
    const now = Date.now();
    const dataPoints = [createDataPoint(1, 10, now), createDataPoint(1, 20, now)];

    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.componentRef.setInput('aggregationStrategy', 'sum');
    fixture.detectChanges();

    expect(component['value']()).toBe(30);
  });

  it('should return null (showing "—") when there are no data points', () => {
    fixture.componentRef.setInput('dataPoints', []);
    fixture.detectChanges();

    expect(component['value']()).toBeNull();
    expect(component['formattedValue']()).toBe('—');
  });

  it('should filter out null numeric values during aggregation', () => {
    const now = Date.now();
    const dataPoints = [
      createDataPoint(1, 10, now),
      { ...createDataPoint(1, 0, now), numericValue: null },
      createDataPoint(1, 20, now),
    ];

    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.componentRef.setInput('aggregationStrategy', 'average');
    fixture.detectChanges();

    expect(component['value']()).toBe(15);
  });

  it('should display latest text value for text metric datapoints', () => {
    const now = Date.now();
    const dataPoints = [
      createTextDataPoint(1, 'Old Value', now - 1000),
      createTextDataPoint(1, 'This is a test!', now),
    ];

    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.componentRef.setInput('aggregationStrategy', 'average');
    fixture.detectChanges();

    expect(component['textMetricValue']()).toBe('This is a test!');
    expect(component['textMetricContent']()?.content?.[0]?.content?.[0]?.text).toBe(
      'This is a test!',
    );
  });

  it('should display first text value when aggregation strategy is first', () => {
    const now = Date.now();
    const dataPoints = [
      createTextDataPoint(1, 'First Value', now - 1000),
      createTextDataPoint(1, 'Second Value', now),
    ];

    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.componentRef.setInput('aggregationStrategy', 'first');
    fixture.detectChanges();

    expect(component['textMetricValue']()).toBe('First Value');
    expect(component['textMetricContent']()?.content?.[0]?.content?.[0]?.text).toBe('First Value');
  });

  it('should emit download event when download button is clicked', () => {
    fixture.componentRef.setInput('showDownload', true);
    fixture.detectChanges();

    const downloadSpy = vi.fn();
    component.download.subscribe(downloadSpy);

    const button = fixture.nativeElement.querySelector('app-button');
    expect(button).toBeTruthy();
    button.click();

    expect(downloadSpy).toHaveBeenCalled();
  });

  it('should not show download button when showDownload is false', () => {
    fixture.componentRef.setInput('showDownload', false);
    fixture.detectChanges();

    const button = fixture.nativeElement.querySelector('app-button');
    expect(button).toBeFalsy();
  });

  it('should center metric layout when alignment is centered', () => {
    fixture.componentRef.setInput('metricContentJustify', 'text-center');
    fixture.detectChanges();

    expect(component['metricContentJustifyClass']()).toContain('items-center');
    expect(component['metricContentJustifyClass']()).toContain('text-center');
  });

  it('should use content text alignment when metric alignment is not provided', () => {
    fixture.componentRef.setInput('metricContentJustify', null);
    fixture.componentRef.setInput(
      'content',
      JSON.stringify({
        type: 'doc',
        content: [{ type: 'paragraph', attrs: { textAlign: 'center' }, content: [] }],
      }),
    );
    fixture.detectChanges();

    expect(component['metricContentJustifyClass']()).toContain('items-center');
    expect(component['metricContentJustifyClass']()).toContain('text-center');
  });

  it('should align text card content to top', () => {
    fixture.componentRef.setInput('isMetric', false);
    fixture.componentRef.setInput('contentVerticalAlign', 'vertical-top');
    fixture.detectChanges();

    expect(component['contentContainerClass']()).toContain('justify-start');
  });

  it('should align text card content to bottom', () => {
    fixture.componentRef.setInput('isMetric', false);
    fixture.componentRef.setInput('contentVerticalAlign', 'vertical-bottom');
    fixture.detectChanges();

    expect(component['contentContainerClass']()).toContain('justify-end');
  });

  it('should apply valueClass to text metric editor', () => {
    const dataPoints = [createTextDataPoint(1, 'Styled Text', Date.now())];
    fixture.componentRef.setInput('dataPoints', dataPoints);
    fixture.componentRef.setInput('metricTextSize', 'text-6xl');
    fixture.componentRef.setInput('metricTextColor', 'text-primary');
    fixture.detectChanges();

    const editor = fixture.nativeElement.querySelector('app-rich-text-editor');
    expect(editor).toBeTruthy();
    expect(editor.className).toContain('text-6xl');
    expect(editor.className).toContain('text-primary');
    expect(editor.className).toContain('font-bold');
  });
});
