import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ChartMetricViewModel, DataPointViewModel } from '../../../dataDashboards/viewmodels';
import { ChartPreviewComponent } from './chart-preview';

describe('ChartPreviewComponent', () => {
  let component: ChartPreviewComponent;
  let fixture: ComponentFixture<ChartPreviewComponent>;

  const createMetric = (metricId: number, chartType?: string | null): ChartMetricViewModel => ({
    id: 1,
    chartId: 1,
    metricId,
    displayOrder: 1,
    isVisibleByDefault: true,
    color: null,
    chartType,
    yAxisId: undefined,
    createdUtc: Date.now(),
    createdBy: 'test',
    modifiedUtc: Date.now(),
    modifiedBy: 'test',
  });

  const createDataPoint = (metricId: number, entryDateUtc: number): DataPointViewModel => ({
    id: 1,
    metricId,
    valueTypeId: 1,
    numericValue: 100,
    textValue: null,
    entryDateUtc,
    createdUtc: Date.now(),
    createdBy: 'test',
    modifiedUtc: Date.now(),
    modifiedBy: 'test',
  });

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ChartPreviewComponent],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(ChartPreviewComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('chart type rendering', () => {
    it('should render bar chart with itemStyle emphasis', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'bar');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: {
          type: string;
          smooth?: boolean;
          emphasis?: { itemStyle?: { color: string } };
        }[];
      };
      expect(option.series).toBeDefined();
      expect(option.series.length).toBeGreaterThan(0);
      expect(option.series[0].type).toBe('bar');
      expect(option.series[0].smooth).toBeUndefined();
      expect(option.series[0].emphasis?.itemStyle?.color).toBeDefined();
    });

    it('should render line chart with smooth property and lineStyle emphasis', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'line');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: {
          type: string;
          smooth?: boolean;
          connectNulls?: boolean;
          emphasis?: { lineStyle?: { width: number } };
        }[];
      };
      expect(option.series).toBeDefined();
      expect(option.series.length).toBeGreaterThan(0);
      expect(option.series[0].type).toBe('line');
      expect(option.series[0].smooth).toBe(true);
      expect(option.series[0].connectNulls).toBe(true);
      expect(option.series[0].emphasis?.lineStyle?.width).toBe(3);
    });

    it('should ignore metric chartType override for non-mixed charts', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1, 'line')];
      const metricNames = new Map([[1, 'Test Metric']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'bar');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { type: string; smooth?: boolean }[];
      };
      expect(option.series).toBeDefined();
      expect(option.series.length).toBeGreaterThan(0);
      expect(option.series[0].type).toBe('bar');
      expect(option.series[0].smooth).toBeUndefined();
    });

    it('should ignore metric chartType override for line chart', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1, 'bar')];
      const metricNames = new Map([[1, 'Test Metric']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'line');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { type: string; smooth?: boolean }[];
      };
      expect(option.series).toBeDefined();
      expect(option.series.length).toBeGreaterThan(0);
      expect(option.series[0].type).toBe('line');
      expect(option.series[0].smooth).toBe(true);
    });

    it('should handle mixed chart type with different metric types', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1, 'bar'), createMetric(2, 'line')];
      const metricNames = new Map([
        [1, 'Metric 1'],
        [2, 'Metric 2'],
      ]);
      const dataPoints: DataPointViewModel[] = [
        createDataPoint(1, Date.now()),
        createDataPoint(2, Date.now()),
      ];

      fixture.componentRef.setInput('chartType', 'mixed');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: {
          type: string;
          smooth?: boolean;
          emphasis?: { lineStyle?: { width: number }; itemStyle?: { color: string } };
        }[];
      };
      expect(option.series).toBeDefined();
      expect(option.series.length).toBe(2);
      expect(option.series[0].type).toBe('bar');
      expect(option.series[0].smooth).toBeUndefined();
      expect(option.series[0].emphasis?.itemStyle?.color).toBeDefined();
      expect(option.series[1].type).toBe('line');
      expect(option.series[1].smooth).toBe(true);
      expect(option.series[1].emphasis?.lineStyle?.width).toBe(3);
    });

    it('should handle missing data points as null instead of 0', () => {
      const now = 1700000000000; // Fixed timestamp for consistency
      const metric1 = createMetric(1);
      const metric2 = createMetric(2);
      const metricNames = new Map([
        [1, 'Metric 1'],
        [2, 'Metric 2'],
      ]);

      const dataPoints: DataPointViewModel[] = [
        { ...createDataPoint(1, now), numericValue: 10 },
        { ...createDataPoint(2, now + 86400000), numericValue: 20 },
      ];

      fixture.componentRef.setInput('chartType', 'line');
      fixture.componentRef.setInput('metrics', [metric1, metric2]);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { data: (number | null)[] }[];
      };

      expect(option.series[0].data).toEqual([10, null]);
      expect(option.series[1].data).toEqual([null, 20]);
    });

    it('should keep hidden-by-default metrics available while hiding them initially in the legend', () => {
      const metrics: ChartMetricViewModel[] = [
        createMetric(1),
        { ...createMetric(2), isVisibleByDefault: false },
      ];
      const metricNames = new Map([
        [1, 'Visible Metric'],
        [2, 'Hidden Metric'],
      ]);
      const dataPoints: DataPointViewModel[] = [
        createDataPoint(1, Date.now()),
        createDataPoint(2, Date.now()),
      ];

      fixture.componentRef.setInput('chartType', 'line');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        legend: { selected?: Record<string, boolean> };
        series: { name: string }[];
      };

      expect(option.series.map((series) => series.name)).toEqual([
        'Visible Metric',
        'Hidden Metric',
      ]);
      expect(option.legend.selected).toEqual({
        'Visible Metric': true,
        'Hidden Metric': false,
      });
    });
  });

  describe('scatter chart', () => {
    it('should render scatter chart without smooth property', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'scatter');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { type: string; smooth?: boolean }[];
      };
      expect(option.series).toBeDefined();
      expect(option.series.length).toBeGreaterThan(0);
      expect(option.series[0].type).toBe('scatter');
      expect(option.series[0].smooth).toBeUndefined();
    });
  });

  describe('pie chart', () => {
    it('should render pie chart', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'pie');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as { series: { type: string }[] };
      expect(option.series).toBeDefined();
      expect(option.series.length).toBeGreaterThan(0);
      expect(option.series[0].type).toBe('pie');
    });

    it('should hide legend for pie charts', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'pie');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        legend: { show: boolean };
      };
      expect(option.legend?.show).toBe(false);
    });

    it('should use average aggregation by default for pie charts', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Men']]);
      const now = Date.now();
      const dataPoints: DataPointViewModel[] = [
        { ...createDataPoint(1, now - 86400000), numericValue: 100 },
        { ...createDataPoint(1, now - 172800000), numericValue: 200 },
      ];

      fixture.componentRef.setInput('chartType', 'pie');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { data: { value: number }[] }[];
      };
      expect(option.series[0].data[0].value).toBe(150);
    });

    it('should aggregate pie data with sum strategy', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Men']]);
      const now = Date.now();
      const dataPoints: DataPointViewModel[] = [
        { ...createDataPoint(1, now - 86400000), numericValue: 100 },
        { ...createDataPoint(1, now - 172800000), numericValue: 200 },
      ];

      fixture.componentRef.setInput('chartType', 'pie');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);
      fixture.componentRef.setInput('pieAggregationStrategy', 'sum');

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { data: { value: number }[] }[];
      };
      expect(option.series[0].data[0].value).toBe(300);
    });

    it('should aggregate pie data with latest strategy', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Men']]);
      const now = Date.now();
      const dataPoints: DataPointViewModel[] = [
        { ...createDataPoint(1, now - 86400000), numericValue: 100 },
        { ...createDataPoint(1, now - 172800000), numericValue: 200 },
      ];

      fixture.componentRef.setInput('chartType', 'pie');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);
      fixture.componentRef.setInput('pieAggregationStrategy', 'latest');

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { data: { value: number }[] }[];
      };
      expect(option.series[0].data[0].value).toBe(100);
    });

    it('should aggregate pie data with first strategy', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Men']]);
      const now = Date.now();
      const dataPoints: DataPointViewModel[] = [
        { ...createDataPoint(1, now - 86400000), numericValue: 100 },
        { ...createDataPoint(1, now - 172800000), numericValue: 200 },
      ];

      fixture.componentRef.setInput('chartType', 'pie');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);
      fixture.componentRef.setInput('pieAggregationStrategy', 'first');

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { data: { value: number }[] }[];
      };
      expect(option.series[0].data[0].value).toBe(200);
    });

    it('should display aggregation label in pie chart subtitle', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'pie');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);
      fixture.componentRef.setInput('pieAggregationStrategy', 'average');

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        title: { text: string }[];
      };
      expect(option.title).toBeDefined();
      expect(option.title.length).toBe(1);
      expect(option.title[0].text).toBe('Average');
    });
  });

  describe('gauge chart', () => {
    it('should render gauge chart', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'gauge');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as { series: { type: string }[] };
      expect(option.series).toBeDefined();
      expect(option.series.length).toBeGreaterThan(0);
      expect(option.series[0].type).toBe('gauge');
    });

    it('should use latest aggregation by default for gauge', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const now = Date.now();
      const dataPoints: DataPointViewModel[] = [
        { ...createDataPoint(1, now - 86400000), numericValue: 50 },
        { ...createDataPoint(1, now), numericValue: 100 },
      ];

      fixture.componentRef.setInput('chartType', 'gauge');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { data: { value: number }[] }[];
      };
      expect(option.series[0].data[0].value).toBe(100);
    });

    it('should use sum aggregation for gauge when specified', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const now = Date.now();
      const dataPoints: DataPointViewModel[] = [
        { ...createDataPoint(1, now - 86400000), numericValue: 50 },
        { ...createDataPoint(1, now), numericValue: 100 },
      ];

      fixture.componentRef.setInput('chartType', 'gauge');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);
      fixture.componentRef.setInput('gaugeAggregationStrategy', 'sum');

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { data: { value: number }[] }[];
      };
      expect(option.series[0].data[0].value).toBe(150);
    });

    it('should use average aggregation for gauge when specified', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const now = Date.now();
      const dataPoints: DataPointViewModel[] = [
        { ...createDataPoint(1, now - 86400000), numericValue: 50 },
        { ...createDataPoint(1, now), numericValue: 100 },
      ];

      fixture.componentRef.setInput('chartType', 'gauge');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);
      fixture.componentRef.setInput('gaugeAggregationStrategy', 'average');

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { data: { value: number }[] }[];
      };
      expect(option.series[0].data[0].value).toBe(75);
    });

    it('should use first aggregation for gauge when specified', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const now = Date.now();
      const dataPoints: DataPointViewModel[] = [
        { ...createDataPoint(1, now - 86400000), numericValue: 50 },
        { ...createDataPoint(1, now), numericValue: 100 },
      ];

      fixture.componentRef.setInput('chartType', 'gauge');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);
      fixture.componentRef.setInput('gaugeAggregationStrategy', 'first');

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { data: { value: number }[] }[];
      };
      expect(option.series[0].data[0].value).toBe(50);
    });

    it('should apply custom min and max values to gauge', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'gauge');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('dataPoints', dataPoints);
      fixture.componentRef.setInput('gaugeMin', 0);
      fixture.componentRef.setInput('gaugeMax', 200);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { min: number; max: number }[];
      };
      expect(option.series[0].min).toBe(0);
      expect(option.series[0].max).toBe(200);
    });

    it('should display unit of measure in gauge detail formatter', () => {
      const metrics: ChartMetricViewModel[] = [createMetric(1)];
      const metricNames = new Map([[1, 'Test Metric']]);
      const unitOfMeasures = new Map([[1, 'kg']]);
      const dataPoints: DataPointViewModel[] = [createDataPoint(1, Date.now())];

      fixture.componentRef.setInput('chartType', 'gauge');
      fixture.componentRef.setInput('metrics', metrics);
      fixture.componentRef.setInput('metricNames', metricNames);
      fixture.componentRef.setInput('unitOfMeasures', unitOfMeasures);
      fixture.componentRef.setInput('dataPoints', dataPoints);

      fixture.detectChanges();

      const option = component['getChartOption']() as {
        series: { detail: { formatter: (value: number) => string } }[];
      };
      const formatter = option.series[0].detail.formatter;
      expect(typeof formatter).toBe('function');
      expect(formatter(100)).toBe('{value|100}\n{unit|kg}');
    });
  });
});
