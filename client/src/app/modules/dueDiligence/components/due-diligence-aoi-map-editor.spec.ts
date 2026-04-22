import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DueDiligenceAoiMapEditor } from 'app/modules/dueDiligence/components/due-diligence-aoi-map-editor';
import { DueDiligenceAoiSearchService } from 'app/modules/dueDiligence/services/due-diligence-aoi-search.service';
import Feature from 'ol/Feature';
import LineString from 'ol/geom/LineString';
import Polygon from 'ol/geom/Polygon';
import type Map from 'ol/Map';
import { fromLonLat } from 'ol/proj';
import View from 'ol/View';
import { of } from 'rxjs';
import type { MockedObject } from 'vitest';

describe('DueDiligenceAoiMapEditor', () => {
  let component: DueDiligenceAoiMapEditor;
  let fixture: ComponentFixture<DueDiligenceAoiMapEditor>;
  let aoiSearchService: MockedObject<DueDiligenceAoiSearchService>;

  beforeEach(async () => {
    const aoiSearchServiceSpy = {
      search: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [DueDiligenceAoiMapEditor],
      providers: [{ provide: DueDiligenceAoiSearchService, useValue: aoiSearchServiceSpy }],
    }).compileComponents();

    aoiSearchService = TestBed.inject(
      DueDiligenceAoiSearchService,
    ) as MockedObject<DueDiligenceAoiSearchService>;
    aoiSearchService.search.mockReturnValue(of([]));

    fixture = TestBed.createComponent(DueDiligenceAoiMapEditor);
    component = fixture.componentInstance;
  });

  it('renders imported preview features into the preview source', async () => {
    fixture.detectChanges();

    component['syncImportedFeatures']([
      new Feature({
        geometry: new Polygon([
          [
            [-1, -1],
            [1, -1],
            [1, 1],
            [-1, 1],
            [-1, -1],
          ],
        ]),
      }),
    ]);

    expect(component['previewSource'].getFeatures()).toHaveLength(1);
  });

  it('fits the map view when imported preview features are applied', async () => {
    fixture.detectChanges();
    const fitSpy = vi.fn();
    component['map'] = {
      getView: () => ({
        fit: fitSpy,
      }),
      setTarget: vi.fn(),
    } as unknown as Map;

    component['syncImportedFeatures']([
      new Feature({
        geometry: new Polygon([
          [
            [-1, -1],
            [1, -1],
            [1, 1],
            [-1, 1],
            [-1, -1],
          ],
        ]),
      }),
    ]);

    expect(fitSpy).toHaveBeenCalled();
  });

  it('clears imported preview features when reset to an empty list', async () => {
    fixture.detectChanges();

    component['syncImportedFeatures']([
      new Feature({
        geometry: new Polygon([
          [
            [-1, -1],
            [1, -1],
            [1, 1],
            [-1, 1],
            [-1, -1],
          ],
        ]),
      }),
    ]);

    component['syncImportedFeatures']([]);

    expect(component['previewSource'].getFeatures()).toHaveLength(0);
  });

  it('styles imported polygon and line previews with a red outline and no fill', async () => {
    fixture.detectChanges();

    component['syncImportedFeatures']([
      new Feature({
        geometry: new Polygon([
          [
            [-1, -1],
            [1, -1],
            [1, 1],
            [-1, 1],
            [-1, -1],
          ],
        ]),
      }),
      new Feature({
        geometry: new LineString([
          [-2, -2],
          [2, 2],
        ]),
      }),
    ]);

    const [polygonFeature, lineFeature] = component['previewSource'].getFeatures();
    const polygonStyleResult = component['previewLayer'].getStyleFunction()?.(polygonFeature, 1);
    const lineStyleResult = component['previewLayer'].getStyleFunction()?.(lineFeature, 1);
    const polygonStyles = Array.isArray(polygonStyleResult)
      ? polygonStyleResult
      : [polygonStyleResult];
    const lineStyles = Array.isArray(lineStyleResult) ? lineStyleResult : [lineStyleResult];
    const polygonStyle = polygonStyles.find((style) => style?.getStroke());
    const lineStyle = lineStyles.find((style) => style?.getStroke());

    expect(polygonStyle?.getStroke()?.getColor()).toBe('#dc2626');
    expect(polygonStyle?.getStroke()?.getWidth()).toBe(3);
    expect(polygonStyle?.getFill()?.getColor()).toBe('rgba(220, 38, 38, 0)');
    expect(lineStyle?.getStroke()?.getColor()).toBe('#dc2626');
    expect(lineStyle?.getStroke()?.getWidth()).toBe(3);
  });

  it('adds an acreage label to imported polygon previews', async () => {
    fixture.detectChanges();

    component['syncImportedFeatures']([
      new Feature({
        geometry: new Polygon([
          [
            [-1, -1],
            [1, -1],
            [1, 1],
            [-1, 1],
            [-1, -1],
          ],
        ]),
      }),
    ]);

    const [polygonFeature] = component['previewSource'].getFeatures();
    const styleResult = component['previewLayer'].getStyleFunction()?.(polygonFeature, 1);
    const styles = Array.isArray(styleResult) ? styleResult : [styleResult];
    const labelStyle = styles.find((style) => style?.getText());

    expect(labelStyle?.getText()?.getText()).toMatch(/^\d+\.\d{2} ac$/);
    expect(labelStyle?.getText()?.getFont()).toBe('14px Arial');
    expect(labelStyle?.getText()?.getFill()?.getColor()).toBe('#000000');
    expect(labelStyle?.getText()?.getStroke()?.getColor()).toBe('#ffffff');
  });

  it('does not add an acreage label to imported line previews', async () => {
    fixture.detectChanges();

    component['syncImportedFeatures']([
      new Feature({
        geometry: new LineString([
          [-2, -2],
          [2, 2],
        ]),
      }),
    ]);

    const [lineFeature] = component['previewSource'].getFeatures();
    const styleResult = component['previewLayer'].getStyleFunction()?.(lineFeature, 1);
    const styles = Array.isArray(styleResult) ? styleResult : [styleResult];

    expect(styles.some((style) => style?.getText())).toBe(false);
  });

  it('styles drawn AOIs with the same red outline and no fill', async () => {
    fixture.detectChanges();

    component['drawSource'].addFeature(
      new Feature({
        geometry: new Polygon([
          [
            [-1, -1],
            [1, -1],
            [1, 1],
            [-1, 1],
            [-1, -1],
          ],
        ]),
      }),
    );

    const [drawnFeature] = component['drawSource'].getFeatures();
    const drawnStyleResult = component['drawLayer'].getStyleFunction()?.(drawnFeature, 1);
    const drawnStyle = Array.isArray(drawnStyleResult) ? drawnStyleResult[0] : drawnStyleResult;

    expect(drawnStyle?.getStroke()?.getColor()).toBe('#dc2626');
    expect(drawnStyle?.getStroke()?.getWidth()).toBe(3);
    expect(drawnStyle?.getFill()?.getColor()).toBe('rgba(220, 38, 38, 0)');
  });

  it('adds an acreage label to drawn polygon AOIs', async () => {
    fixture.detectChanges();

    component['drawSource'].addFeature(
      new Feature({
        geometry: new Polygon([
          [
            [-1, -1],
            [1, -1],
            [1, 1],
            [-1, 1],
            [-1, -1],
          ],
        ]),
      }),
    );

    const [drawnFeature] = component['drawSource'].getFeatures();
    const styleResult = component['drawLayer'].getStyleFunction()?.(drawnFeature, 1);
    const styles = Array.isArray(styleResult) ? styleResult : [styleResult];
    const labelStyle = styles.find((style) => style?.getText());

    expect(labelStyle?.getText()?.getText()).toMatch(/^\d+\.\d{2} ac$/);
  });

  it('emits a saved geojson file for a valid drawn AOI', () => {
    const emittedFiles: File[] = [];

    fixture.detectChanges();
    component.aoiSaved.subscribe((file) => emittedFiles.push(file));
    component['drawSource'].addFeature(createSmallPolygonFeature());

    component.saveAoi();

    expect(component['currentFeatureValidation']()?.exceedsLimit).toBe(false);
    expect(emittedFiles).toHaveLength(1);
    expect(emittedFiles[0].name).toBe('aoi.geojson');
  });

  it('does not save an oversize drawn AOI', () => {
    const emittedFiles: File[] = [];

    fixture.detectChanges();
    component.aoiSaved.subscribe((file) => emittedFiles.push(file));
    component['drawSource'].addFeature(createOversizePolygonFeature());

    component.saveAoi();

    expect(component['currentFeatureValidation']()?.exceedsLimit).toBe(true);
    expect(component['currentFeatureValidation']()?.message).toContain(
      'The Due Diligence tool supports AOIs up to 10,000 acres.',
    );
    expect(emittedFiles).toHaveLength(0);
  });

  it('allows a drawn AOI at exactly 10,000 acres to be saved', () => {
    const emittedFiles: File[] = [];

    fixture.detectChanges();
    component.aoiSaved.subscribe((file) => emittedFiles.push(file));
    component['drawSource'].addFeature(createSmallPolygonFeature());
    component['currentFeatureValidation'].set({
      acres: 10_000,
      exceedsLimit: false,
      message: '',
    });

    component.saveAoi();

    expect(emittedFiles).toHaveLength(1);
  });

  it('clears an oversize validation once the drawn AOI is reduced below the limit', () => {
    const emittedValidations: ({ exceedsLimit: boolean } | null)[] = [];

    fixture.detectChanges();
    component.validationChanged.subscribe((validation) =>
      emittedValidations.push(validation ? { exceedsLimit: validation.exceedsLimit } : null),
    );
    component['drawSource'].addFeature(createOversizePolygonFeature());

    expect(component['currentFeatureValidation']()?.exceedsLimit).toBe(true);

    component['drawSource'].clear();
    component['drawSource'].addFeature(createSmallPolygonFeature());

    expect(component['currentFeatureValidation']()?.exceedsLimit).toBe(false);
    expect(emittedValidations.at(-1)).toEqual({ exceedsLimit: false });
  });

  it('shows the roads basemap by default', async () => {
    fixture.detectChanges();

    expect(component['selectedBasemap']()).toBe('roads');
    expect(component['roadsLayer'].getVisible()).toBe(true);
    expect(component['satelliteLayer'].getVisible()).toBe(false);
    expect(component['hybridLabelsLayer'].getVisible()).toBe(false);
  });

  it('switches between roads, satellite, and hybrid basemaps', async () => {
    fixture.detectChanges();

    component['setBasemap']('satellite');

    expect(component['roadsLayer'].getVisible()).toBe(false);
    expect(component['satelliteLayer'].getVisible()).toBe(true);
    expect(component['hybridLabelsLayer'].getVisible()).toBe(false);

    component['setBasemap']('hybrid');

    expect(component['roadsLayer'].getVisible()).toBe(false);
    expect(component['satelliteLayer'].getVisible()).toBe(true);
    expect(component['hybridLabelsLayer'].getVisible()).toBe(true);

    component['setBasemap']('roads');

    expect(component['roadsLayer'].getVisible()).toBe(true);
    expect(component['satelliteLayer'].getVisible()).toBe(false);
    expect(component['hybridLabelsLayer'].getVisible()).toBe(false);
  });

  it('formats the live view scale input with thousands separators from the current map view', () => {
    fixture.detectChanges();
    const view = new View({
      center: fromLonLat([-83.0458, 42.3314]),
      zoom: 15,
    });

    component['map'] = {
      getView: () => view,
      setTarget: vi.fn(),
    } as unknown as Map;

    component['updateCurrentViewScale']();

    expect(component['currentViewScale']()).toBeGreaterThan(0);
    expect(component['viewScaleInput']()).toMatch(/^\d{1,3}(,\d{3})*$/);
  });

  it('formats committed view scales with en-US grouping separators', () => {
    expect(component['formatViewScaleInput'](1200)).toBe('1,200');
  });

  it('applies a requested exhibit scale by updating the map resolution', () => {
    fixture.detectChanges();
    const view = new View({
      center: fromLonLat([-83.0458, 42.3314]),
      zoom: 15,
    });
    const setResolutionSpy = vi.spyOn(view, 'setResolution');

    component['map'] = {
      getView: () => view,
      setTarget: vi.fn(),
    } as unknown as Map;

    component['applyRequestedViewScale'](400);

    expect(setResolutionSpy).toHaveBeenCalled();
  });

  it('restores the current view scale when an invalid value is committed', () => {
    const view = new View({
      center: fromLonLat([-83.0458, 42.3314]),
      zoom: 15,
    });

    component['map'] = {
      getView: () => view,
      setTarget: vi.fn(),
    } as unknown as Map;
    component['updateCurrentViewScale']();
    component['viewScaleInput'].set('-25');
    component['commitViewScale']();

    expect(component['viewScaleInput']()).toBe(
      component['formatViewScaleInput'](component['currentViewScale']()),
    );
  });

  it('accepts a scale value that includes thousands separators', () => {
    expect(component['normalizeViewScale']('1,200')).toBe(1200);
    expect(component['normalizeViewScale']('1.200')).toBe(1200);
    expect(component['normalizeViewScale']('1 200')).toBe(1200);
    expect(component['normalizeViewScale']('1\u202f200')).toBe(1200);
  });

  it('rejects scale values that do not use valid integer grouping', () => {
    expect(component['normalizeViewScale']('1.2')).toBeNull();
  });

  it('formats acreage labels to exactly two decimal places with the ac suffix', () => {
    expect(component['formatAreaLabel'](4046.8564224)).toBe('1.00 ac');
  });

  it('clears preview and drawn features when the editor is cleared and reset', () => {
    fixture.detectChanges();

    component['syncImportedFeatures']([
      new Feature({
        geometry: new Polygon([
          [
            [-1, -1],
            [1, -1],
            [1, 1],
            [-1, 1],
            [-1, -1],
          ],
        ]),
      }),
    ]);
    component['drawSource'].addFeature(
      new Feature({
        geometry: new Polygon([
          [
            [-1, -1],
            [1, -1],
            [1, 1],
            [-1, 1],
            [-1, -1],
          ],
        ]),
      }),
    );

    component.clearAoi();
    expect(component['drawSource'].getFeatures()).toHaveLength(0);

    component.reset();
    expect(component['previewSource'].getFeatures()).toHaveLength(0);
    expect(component['drawSource'].getFeatures()).toHaveLength(0);
  });
});

function createSmallPolygonFeature() {
  return new Feature({
    geometry: new Polygon([
      [
        [-1, -1],
        [1, -1],
        [1, 1],
        [-1, 1],
        [-1, -1],
      ],
    ]),
  });
}

function createOversizePolygonFeature() {
  const lowerLeft = fromLonLat([-112.02, 33.42]);
  const lowerRight = fromLonLat([-111.93, 33.42]);
  const upperRight = fromLonLat([-111.93, 33.51]);
  const upperLeft = fromLonLat([-112.02, 33.51]);

  return new Feature({
    geometry: new Polygon([[lowerLeft, lowerRight, upperRight, upperLeft, lowerLeft]]),
  });
}
