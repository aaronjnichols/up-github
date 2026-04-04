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
    const polygonStyleResult = polygonFeature?.getStyleFunction()?.(polygonFeature, 1);
    const lineStyleResult = lineFeature?.getStyleFunction()?.(lineFeature, 1);
    const polygonStyle = Array.isArray(polygonStyleResult)
      ? polygonStyleResult[0]
      : polygonStyleResult;
    const lineStyle = Array.isArray(lineStyleResult) ? lineStyleResult[0] : lineStyleResult;

    expect(polygonStyle?.getStroke()?.getColor()).toBe('#dc2626');
    expect(polygonStyle?.getStroke()?.getWidth()).toBe(3);
    expect(polygonStyle?.getFill()?.getColor()).toBe('rgba(220, 38, 38, 0)');
    expect(lineStyle?.getStroke()?.getColor()).toBe('#dc2626');
    expect(lineStyle?.getStroke()?.getWidth()).toBe(3);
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

  it('updates the live view scale label from the current map view', () => {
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
    expect(component['currentViewScaleLabel']()).toContain(`1" =`);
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
});
