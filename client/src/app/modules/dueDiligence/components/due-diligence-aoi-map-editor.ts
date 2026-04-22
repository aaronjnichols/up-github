import { CommonModule } from '@angular/common';
import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  OnDestroy,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import {
  createDrawnAoiFile,
  serializeAoiFeatureToGeoJsonString,
} from 'app/modules/dueDiligence/components/due-diligence-aoi-geojson';
import {
  DueDiligenceAoiSearchResult,
  DueDiligenceAoiSearchService,
} from 'app/modules/dueDiligence/services/due-diligence-aoi-search.service';
import {
  createDueDiligenceAoiValidationResultFromAreaSquareMeters,
  type DueDiligenceAoiValidationResult,
} from 'app/modules/dueDiligence/utils/due-diligence-aoi-validation';
import type { Extent } from 'ol/extent';
import { isEmpty } from 'ol/extent';
import Feature, { type FeatureLike } from 'ol/Feature';
import type Geometry from 'ol/geom/Geometry';
import MultiPolygon from 'ol/geom/MultiPolygon';
import Point from 'ol/geom/Point';
import Polygon from 'ol/geom/Polygon';
import Draw, { createBox } from 'ol/interaction/Draw';
import Modify from 'ol/interaction/Modify';
import Snap from 'ol/interaction/Snap';
import TileLayer from 'ol/layer/Tile';
import VectorLayer from 'ol/layer/Vector';
import Map from 'ol/Map';
import { fromLonLat, getPointResolution } from 'ol/proj';
import RenderFeature, { toGeometry } from 'ol/render/Feature';
import OSM from 'ol/source/OSM';
import VectorSource from 'ol/source/Vector';
import XYZ from 'ol/source/XYZ';
import { getArea as getGeodesicArea } from 'ol/sphere';
import Fill from 'ol/style/Fill';
import Stroke from 'ol/style/Stroke';
import Style from 'ol/style/Style';
import Text from 'ol/style/Text';
import View from 'ol/View';
import {
  catchError,
  debounceTime,
  distinctUntilChanged,
  finalize,
  map,
  of,
  startWith,
  switchMap,
  tap,
} from 'rxjs';

type DueDiligenceBasemap = 'hybrid' | 'roads' | 'satellite';

@Component({
  selector: 'app-due-diligence-aoi-map-editor',
  imports: [CommonModule, Icon, InputText, ReactiveFormsModule],
  template: `
    <div class="flex flex-col gap-4">
      <div class="relative">
        <app-input-text
          label="Find Location"
          placeholder="Search a street address"
          autocomplete="street-address"
          [formControl]="searchControl" />

        @if (showSearchPanel()) {
          <div
            class="absolute z-20 mt-1 w-full overflow-hidden rounded-box border border-base-300 bg-base-100 shadow-xl">
            @if (isSearching()) {
              <div class="px-4 py-3 text-sm opacity-70">Searching...</div>
            } @else if (searchResults().length) {
              @for (result of searchResults(); track result.label) {
                <button
                  type="button"
                  class="flex w-full items-start gap-3 px-4 py-3 text-left transition hover:bg-base-200"
                  (click)="selectSearchResult(result)">
                  <app-icon iconCode="location_on" class="mt-0.5 text-error" />
                  <span class="text-sm">{{ result.label }}</span>
                </button>
              }
            } @else {
              <div class="px-4 py-3 text-sm opacity-70">No matches found.</div>
            }
          </div>
        }
      </div>

      <div class="flex flex-wrap items-center justify-between gap-3">
        <div class="text-xs font-medium tracking-wide text-base-content/60 uppercase">Basemap</div>

        <div class="inline-flex rounded-box bg-base-200 p-1">
          @for (basemapOption of basemapOptions; track basemapOption.value) {
            <button
              type="button"
              class="flex items-center gap-2 rounded-box px-3 py-2 text-sm transition"
              [class.bg-base-100]="selectedBasemap() === basemapOption.value"
              [class.shadow-sm]="selectedBasemap() === basemapOption.value"
              [class.text-primary]="selectedBasemap() === basemapOption.value"
              (click)="setBasemap(basemapOption.value)">
              <app-icon [iconCode]="basemapOption.iconCode" class="text-base" />
              <span>{{ basemapOption.label }}</span>
            </button>
          }
        </div>
      </div>

      <div class="relative">
        <div
          #mapHost
          class="h-[420px] w-full overflow-hidden rounded-box border border-base-300 bg-base-200"></div>

        <div class="pointer-events-none absolute inset-x-3 bottom-3 z-10 flex justify-end">
          <div
            class="pointer-events-auto w-full max-w-[12rem] min-w-[11.75rem] rounded-box border border-base-300/80 bg-base-100/92 px-3 py-2 shadow-lg backdrop-blur">
            <div class="min-w-0">
              <div
                class="text-[11px] font-semibold tracking-[0.18em] text-base-content/55 uppercase">
                View Scale
              </div>
              <div class="mt-1 text-[10px] whitespace-nowrap opacity-65">Edit to zoom map.</div>
            </div>
            <div
              class="mt-2 grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-2 whitespace-nowrap">
              <div
                class="flex shrink-0 items-center gap-1 text-sm font-medium text-base-content/70">
                <span>1"</span>
                <span>=</span>
              </div>
              <input
                type="text"
                inputmode="numeric"
                class="input-bordered input input-sm w-full min-w-0 text-right tabular-nums"
                [value]="viewScaleInput()"
                placeholder="Scale"
                (input)="onViewScaleInput($event)"
                (blur)="commitViewScale()"
                (keydown.enter)="commitViewScale()" />
              <span class="shrink-0 text-sm font-medium text-base-content/70">'</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceAoiMapEditor implements AfterViewInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  private readonly aoiSearchService = inject(DueDiligenceAoiSearchService);

  /** Imported AOI features rendered as a read-only preview layer. */
  readonly importedFeatures = input<Feature<Geometry>[]>([]);

  /** Emitted when the current AOI is saved as a GeoJSON file. */
  readonly aoiSaved = output<File>();

  /** Emitted when the drawn AOI becomes dirty or clean. */
  readonly dirtyChanged = output<boolean>();

  /** Emitted when the editor gains or loses a drawn feature. */
  readonly featureChanged = output<boolean>();

  /** Emitted when the current drawn AOI validation changes. */
  readonly validationChanged = output<DueDiligenceAoiValidationResult | null>();

  protected readonly mapHost = viewChild<ElementRef<HTMLDivElement>>('mapHost');
  protected readonly searchControl = new FormControl('', { nonNullable: true });
  protected readonly hasFeature = signal(false);
  protected readonly searchText = signal('');
  protected readonly isSearching = signal(false);
  protected readonly isDirty = signal(false);
  protected readonly currentFeatureValidation = signal<DueDiligenceAoiValidationResult | null>(
    null,
  );
  protected readonly viewScaleInput = signal('');
  protected readonly selectedBasemap = signal<DueDiligenceBasemap>('roads');
  protected readonly searchResults = signal<DueDiligenceAoiSearchResult[]>([]);
  protected readonly currentViewScale = signal<number | null>(null);
  protected readonly showSearchPanel = computed(
    () =>
      this.isSearching() || this.searchResults().length > 0 || this.searchText().trim().length >= 3,
  );
  protected readonly basemapOptions = [
    {
      iconCode: 'map',
      label: 'Roads',
      value: 'roads',
    },
    {
      iconCode: 'satellite_alt',
      label: 'Satellite',
      value: 'satellite',
    },
    {
      iconCode: 'layers',
      label: 'Hybrid',
      value: 'hybrid',
    },
  ] as const;

  private readonly defaultCenter: [number, number] = [-98.5795, 39.8283];
  private readonly defaultZoom = 4;
  private readonly targetZoom = 16;
  private readonly defaultDpi = 25.4 / 0.28;
  private readonly inchesPerMeter = 1000 / 25.4;
  private readonly squareMetersPerAcre = 4046.8564224;
  private readonly aoiOutlineStyle = new Style({
    fill: new Fill({
      color: 'rgba(220, 38, 38, 0)',
    }),
    stroke: new Stroke({
      color: '#dc2626',
      width: 3,
    }),
  });
  private readonly roadsLayer = new TileLayer({
    source: new OSM(),
    visible: true,
  });
  private readonly satelliteLayer = new TileLayer({
    source: new XYZ({
      attributions: 'Tiles © Esri',
      crossOrigin: 'anonymous',
      url: 'https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}',
    }),
    visible: false,
  });
  private readonly hybridLabelsLayer = new TileLayer({
    source: new XYZ({
      attributions: 'Labels © Esri',
      crossOrigin: 'anonymous',
      url: 'https://services.arcgisonline.com/ArcGIS/rest/services/Reference/World_Boundaries_and_Places/MapServer/tile/{z}/{y}/{x}',
    }),
    visible: false,
  });
  private readonly drawSource = new VectorSource();
  private readonly drawLayer = new VectorLayer({
    source: this.drawSource,
    style: (feature) => this.getAoiFeatureStyles(feature),
  });
  private readonly previewSource = new VectorSource();
  private readonly previewLayer = new VectorLayer({
    source: this.previewSource,
    style: (feature) => this.getAoiFeatureStyles(feature),
  });
  private readonly modifyInteraction = new Modify({
    source: this.drawSource,
  });
  private readonly snapInteraction = new Snap({
    source: this.drawSource,
  });
  private drawInteraction: Draw | null = null;
  private map: Map | null = null;
  private savedGeoJson = '';

  constructor() {
    this.searchControl.valueChanges
      .pipe(
        startWith(this.searchControl.getRawValue()),
        map((query) => query.trim()),
        tap((query) => this.searchText.set(query)),
        debounceTime(300),
        distinctUntilChanged(),
        switchMap((query) => {
          if (query.length < 3) {
            this.isSearching.set(false);
            return of<DueDiligenceAoiSearchResult[]>([]);
          }

          this.isSearching.set(true);

          return this.aoiSearchService.search(query).pipe(
            catchError(() => of<DueDiligenceAoiSearchResult[]>([])),
            finalize(() => this.isSearching.set(false)),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((results) => this.searchResults.set(results));

    effect(() => {
      this.syncImportedFeatures(this.importedFeatures());
    });

    this.syncBasemapVisibility(this.selectedBasemap());
  }

  ngAfterViewInit(): void {
    const mapHost = this.mapHost();

    if (!mapHost) {
      return;
    }

    this.map = new Map({
      target: mapHost.nativeElement,
      layers: [
        this.roadsLayer,
        this.satelliteLayer,
        this.hybridLabelsLayer,
        this.previewLayer,
        this.drawLayer,
      ],
      view: new View({
        center: fromLonLat(this.defaultCenter),
        zoom: this.defaultZoom,
      }),
      controls: [],
    });

    this.map.addInteraction(this.modifyInteraction);
    this.map.addInteraction(this.snapInteraction);

    this.modifyInteraction.on('modifyend', () => this.syncEditorState());
    this.drawSource.on('addfeature', () => this.syncEditorState());
    this.drawSource.on('removefeature', () => this.syncEditorState());
    this.map.getView().on('change:resolution', () => this.updateCurrentViewScale());
    this.map.on('moveend', () => this.updateCurrentViewScale());

    this.syncImportedFeatures(this.importedFeatures());
    this.updateCurrentViewScale();
    requestAnimationFrame(() => this.map?.updateSize());
  }

  ngOnDestroy(): void {
    this.setDrawInteraction(null);
    this.map?.setTarget(undefined);
    this.map = null;
  }

  startPolygonDrawing(): void {
    this.startDrawing(
      new Draw({
        source: this.drawSource,
        style: (feature) => this.getAoiFeatureStyles(feature),
        type: 'Polygon',
      }),
    );
  }

  startRectangleDrawing(): void {
    this.startDrawing(
      new Draw({
        source: this.drawSource,
        type: 'Circle',
        geometryFunction: createBox(),
        style: (feature) => this.getAoiFeatureStyles(feature),
      }),
    );
  }

  saveAoi(): void {
    const feature = this.getCurrentFeature();

    if (!feature || this.currentFeatureValidation()?.exceedsLimit) {
      return;
    }

    this.savedGeoJson = serializeAoiFeatureToGeoJsonString(feature);
    this.setDirty(false);
    this.aoiSaved.emit(createDrawnAoiFile(feature));
  }

  clearAoi(): void {
    this.savedGeoJson = '';
    this.setDrawInteraction(null);
    this.drawSource.clear();
    this.setHasFeature(false);
    this.setDirty(false);
    this.setCurrentFeatureValidation(null);
  }

  reset(): void {
    this.searchControl.setValue('');
    this.searchText.set('');
    this.searchResults.set([]);
    this.isSearching.set(false);
    this.previewSource.clear();
    this.clearAoi();

    if (!this.map) {
      return;
    }

    this.map.getView().setCenter(fromLonLat(this.defaultCenter));
    this.map.getView().setZoom(this.defaultZoom);
    this.updateCurrentViewScale();
  }

  protected setBasemap(basemap: DueDiligenceBasemap): void {
    this.selectedBasemap.set(basemap);
    this.syncBasemapVisibility(basemap);
  }

  protected selectSearchResult(result: DueDiligenceAoiSearchResult): void {
    if (this.map) {
      this.map.getView().animate({
        center: fromLonLat([result.longitude, result.latitude]),
        zoom: this.targetZoom,
        duration: 250,
      });
    }

    this.searchControl.setValue(result.label, { emitEvent: false });
    this.searchText.set('');
    this.searchResults.set([]);
    this.isSearching.set(false);
  }

  protected onViewScaleInput(event: Event): void {
    this.viewScaleInput.set((event.target as HTMLInputElement).value);
  }

  protected commitViewScale(): void {
    const currentViewScale = this.currentViewScale();
    const requestedFeetPerInch = this.normalizeViewScale(this.viewScaleInput());

    if (requestedFeetPerInch === null) {
      this.viewScaleInput.set(this.formatViewScaleInput(currentViewScale));
      return;
    }

    this.applyRequestedViewScale(requestedFeetPerInch);
  }

  private startDrawing(drawInteraction: Draw): void {
    if (!this.map) {
      return;
    }

    if (this.hasFeature() || this.savedGeoJson) {
      this.setDirty(true);
    }

    this.drawSource.clear();
    this.setHasFeature(false);
    this.setDrawInteraction(drawInteraction);

    drawInteraction.on('drawend', () => {
      this.setDrawInteraction(null);
      this.syncEditorState();
    });
  }

  private setDrawInteraction(drawInteraction: Draw | null): void {
    if (this.map && this.drawInteraction) {
      this.map.removeInteraction(this.drawInteraction);
    }

    this.drawInteraction = drawInteraction;

    if (this.map && this.drawInteraction) {
      this.map.addInteraction(this.drawInteraction);
    }
  }

  private getCurrentFeature(): Feature<Geometry> | null {
    const [feature] = this.drawSource.getFeatures();
    return feature ?? null;
  }

  private syncImportedFeatures(features: Feature<Geometry>[]): void {
    this.previewSource.clear();

    if (!features.length) {
      return;
    }

    this.previewSource.addFeatures(
      features.map((feature) => {
        const previewFeature = feature.clone();
        return previewFeature;
      }),
    );
    this.fitToAoi(this.previewSource.getExtent());
  }

  private getAoiFeatureStyles(feature: FeatureLike): Style[] {
    const featureGeometry = feature.getGeometry();
    const geometry =
      featureGeometry instanceof RenderFeature ? toGeometry(featureGeometry) : featureGeometry;

    if (!geometry) {
      return [];
    }

    if (!this.isPolygonGeometry(geometry)) {
      return [this.aoiOutlineStyle];
    }

    const areaLabel = this.formatAreaLabel(this.getGeometryAreaSquareMeters(geometry));
    const labelPoint = this.getPolygonLabelPoint(geometry);

    if (!labelPoint) {
      return [this.aoiOutlineStyle];
    }

    return [this.aoiOutlineStyle, this.createAreaLabelStyle(areaLabel, labelPoint)];
  }

  private fitToAoi(extent: Extent | null): void {
    if (!this.map || !extent || isEmpty(extent)) {
      return;
    }

    this.map.getView().fit(extent, {
      padding: [24, 24, 24, 24],
      duration: 250,
      maxZoom: this.targetZoom,
    });
  }

  private syncBasemapVisibility(basemap: DueDiligenceBasemap): void {
    this.roadsLayer.setVisible(basemap === 'roads');
    this.satelliteLayer.setVisible(basemap === 'satellite' || basemap === 'hybrid');
    this.hybridLabelsLayer.setVisible(basemap === 'hybrid');
  }

  private createAreaLabelStyle(label: string, point: Point): Style {
    return new Style({
      geometry: point,
      text: new Text({
        text: label,
        font: '14px Arial',
        fill: new Fill({
          color: '#000000',
        }),
        stroke: new Stroke({
          color: '#ffffff',
          width: 4,
        }),
      }),
    });
  }

  private getGeometryAreaSquareMeters(geometry: Polygon | MultiPolygon): number {
    return getGeodesicArea(geometry, {
      projection: 'EPSG:3857',
    });
  }

  private getPolygonLabelPoint(geometry: Polygon | MultiPolygon): Point | null {
    if (geometry instanceof Polygon) {
      return geometry.getInteriorPoint();
    }

    const polygons = geometry.getPolygons();

    if (!polygons.length) {
      return null;
    }

    const largestPolygon = polygons.reduce((currentLargestPolygon, currentPolygon) =>
      this.getGeometryAreaSquareMeters(currentPolygon) >
      this.getGeometryAreaSquareMeters(currentLargestPolygon)
        ? currentPolygon
        : currentLargestPolygon,
    );

    return largestPolygon.getInteriorPoint();
  }

  private isPolygonGeometry(geometry: Geometry): geometry is Polygon | MultiPolygon {
    return geometry instanceof Polygon || geometry instanceof MultiPolygon;
  }

  private updateCurrentViewScale(): void {
    const view = this.map?.getView();
    const center = view?.getCenter();
    const resolution = view?.getResolution();
    const projection = view?.getProjection();

    if (!center || !resolution || !projection) {
      this.currentViewScale.set(null);
      return;
    }

    const pointResolution = getPointResolution(projection, resolution, center, 'm');

    if (!Number.isFinite(pointResolution) || pointResolution <= 0) {
      this.currentViewScale.set(null);
      return;
    }

    const currentViewScale = (pointResolution * this.inchesPerMeter * this.defaultDpi) / 12;
    this.currentViewScale.set(currentViewScale);
    this.viewScaleInput.set(this.formatViewScaleInput(currentViewScale));
  }

  private syncEditorState(): void {
    const feature = this.getCurrentFeature();
    const hasFeature = feature !== null;

    this.setHasFeature(hasFeature);
    this.setCurrentFeatureValidation(feature ? this.getFeatureValidation(feature) : null);

    if (!feature) {
      this.setDirty(this.savedGeoJson !== '');
      return;
    }

    const currentGeoJson = serializeAoiFeatureToGeoJsonString(feature);
    const isDirty = !this.savedGeoJson || currentGeoJson !== this.savedGeoJson;
    this.setDirty(isDirty);
  }

  private setDirty(isDirty: boolean): void {
    if (this.isDirty() === isDirty) {
      return;
    }

    this.isDirty.set(isDirty);
    this.dirtyChanged.emit(isDirty);
  }

  private setHasFeature(hasFeature: boolean): void {
    if (this.hasFeature() === hasFeature) {
      return;
    }

    this.hasFeature.set(hasFeature);
    this.featureChanged.emit(hasFeature);
  }

  private setCurrentFeatureValidation(validation: DueDiligenceAoiValidationResult | null): void {
    const currentValidation = this.currentFeatureValidation();

    if (
      currentValidation?.acres === validation?.acres &&
      currentValidation?.exceedsLimit === validation?.exceedsLimit &&
      currentValidation?.message === validation?.message
    ) {
      return;
    }

    this.currentFeatureValidation.set(validation);
    this.validationChanged.emit(validation);
  }

  private applyRequestedViewScale(requestedFeetPerInch: number): void {
    if (!Number.isFinite(requestedFeetPerInch) || requestedFeetPerInch <= 0 || !this.map) {
      return;
    }

    const view = this.map.getView();
    const center = view.getCenter();
    const resolution = view.getResolution();
    const projection = view.getProjection();

    if (!center || !resolution || !projection) {
      return;
    }

    const pointResolution = getPointResolution(projection, resolution, center, 'm');
    const pointResolutionFactor = pointResolution / resolution;
    const targetPointResolution =
      (requestedFeetPerInch * 12) / (this.inchesPerMeter * this.defaultDpi);
    const targetResolution = targetPointResolution / pointResolutionFactor;

    if (!Number.isFinite(targetResolution) || targetResolution <= 0) {
      return;
    }

    view.setResolution(targetResolution);
  }

  private formatAreaLabel(areaSquareMeters: number) {
    return `${(areaSquareMeters / this.squareMetersPerAcre).toFixed(2)} ac`;
  }

  private getFeatureValidation(feature: Feature<Geometry>): DueDiligenceAoiValidationResult | null {
    const geometry = feature.getGeometry();

    if (!geometry || !this.isPolygonGeometry(geometry)) {
      return null;
    }

    return createDueDiligenceAoiValidationResultFromAreaSquareMeters(
      this.getGeometryAreaSquareMeters(geometry),
    );
  }

  private formatViewScaleInput(feetPerInch: number | null) {
    if (feetPerInch === null) {
      return '';
    }

    return Math.max(1, Math.round(feetPerInch)).toLocaleString('en-US');
  }

  private normalizeViewScale(value: string) {
    const trimmedValue = value.trim();
    const normalizedValue =
      /^\d+$/.test(trimmedValue)
        ? trimmedValue
        : /^\d{1,3}(?:[,. '\u00a0\u202f]\d{3})+$/.test(trimmedValue)
          ? trimmedValue.replaceAll(/[,. '\u00a0\u202f]/g, '')
          : '';
    const parsed = Number.parseInt(normalizedValue, 10);
    return Number.isFinite(parsed) && parsed > 0 ? parsed : null;
  }
}
