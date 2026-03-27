import { CommonModule } from '@angular/common';
import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  OnDestroy,
  computed,
  inject,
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
import Feature from 'ol/Feature';
import type Geometry from 'ol/geom/Geometry';
import Draw, { createBox } from 'ol/interaction/Draw';
import Modify from 'ol/interaction/Modify';
import Snap from 'ol/interaction/Snap';
import TileLayer from 'ol/layer/Tile';
import VectorLayer from 'ol/layer/Vector';
import Map from 'ol/Map';
import { fromLonLat } from 'ol/proj';
import OSM from 'ol/source/OSM';
import VectorSource from 'ol/source/Vector';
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

      <div
        #mapHost
        class="h-[420px] w-full overflow-hidden rounded-box border border-base-300 bg-base-200"></div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceAoiMapEditor implements AfterViewInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  private readonly aoiSearchService = inject(DueDiligenceAoiSearchService);

  /** Emitted when the current AOI is saved as a GeoJSON file. */
  readonly aoiSaved = output<File>();

  /** Emitted when the drawn AOI becomes dirty or clean. */
  readonly dirtyChanged = output<boolean>();

  /** Emitted when the editor gains or loses a drawn feature. */
  readonly featureChanged = output<boolean>();

  protected readonly mapHost = viewChild.required<ElementRef<HTMLDivElement>>('mapHost');
  protected readonly searchControl = new FormControl('', { nonNullable: true });
  protected readonly hasFeature = signal(false);
  protected readonly searchText = signal('');
  protected readonly isSearching = signal(false);
  protected readonly isDirty = signal(false);
  protected readonly searchResults = signal<DueDiligenceAoiSearchResult[]>([]);
  protected readonly showSearchPanel = computed(
    () =>
      this.isSearching() || this.searchResults().length > 0 || this.searchText().trim().length >= 3,
  );

  private readonly defaultCenter: [number, number] = [-98.5795, 39.8283];
  private readonly defaultZoom = 4;
  private readonly targetZoom = 16;
  private readonly vectorSource = new VectorSource();
  private readonly vectorLayer = new VectorLayer({
    source: this.vectorSource,
  });
  private readonly modifyInteraction = new Modify({
    source: this.vectorSource,
  });
  private readonly snapInteraction = new Snap({
    source: this.vectorSource,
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
  }

  ngAfterViewInit(): void {
    this.map = new Map({
      target: this.mapHost().nativeElement,
      layers: [
        new TileLayer({
          source: new OSM(),
        }),
        this.vectorLayer,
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
    this.vectorSource.on('addfeature', () => this.syncEditorState());
    this.vectorSource.on('removefeature', () => this.syncEditorState());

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
        source: this.vectorSource,
        type: 'Polygon',
      }),
    );
  }

  startRectangleDrawing(): void {
    this.startDrawing(
      new Draw({
        source: this.vectorSource,
        type: 'Circle',
        geometryFunction: createBox(),
      }),
    );
  }

  saveAoi(): void {
    const feature = this.getCurrentFeature();

    if (!feature) {
      return;
    }

    this.savedGeoJson = serializeAoiFeatureToGeoJsonString(feature);
    this.setDirty(false);
    this.aoiSaved.emit(createDrawnAoiFile(feature));
  }

  clearAoi(): void {
    this.savedGeoJson = '';
    this.setDrawInteraction(null);
    this.vectorSource.clear();
    this.setHasFeature(false);
    this.setDirty(false);
  }

  reset(): void {
    this.searchControl.setValue('');
    this.searchText.set('');
    this.searchResults.set([]);
    this.isSearching.set(false);
    this.clearAoi();

    if (!this.map) {
      return;
    }

    this.map.getView().setCenter(fromLonLat(this.defaultCenter));
    this.map.getView().setZoom(this.defaultZoom);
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

  private startDrawing(drawInteraction: Draw): void {
    if (!this.map) {
      return;
    }

    if (this.hasFeature() || this.savedGeoJson) {
      this.setDirty(true);
    }

    this.vectorSource.clear();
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
    const [feature] = this.vectorSource.getFeatures();
    return feature ?? null;
  }

  private syncEditorState(): void {
    const feature = this.getCurrentFeature();
    const hasFeature = feature !== null;

    this.setHasFeature(hasFeature);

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
}
