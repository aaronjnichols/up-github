import {
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  input,
  output,
  untracked,
  viewChild,
} from '@angular/core';
import { Icon } from 'app/components/icon/icon';
import { DueDiligenceBasemapSwitcher } from 'app/modules/dueDiligence/components/due-diligence-basemap-switcher';
import { dueDiligenceBasemaps } from 'app/modules/dueDiligence/utils/due-diligence-utils';
import {
  DueDiligenceAoiPreviewResponse,
  DueDiligenceGeoJson,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-aoi-preview';
import type * as Leaflet from 'leaflet';

@Component({
  selector: 'app-due-diligence-builder-map',
  imports: [DueDiligenceBasemapSwitcher, Icon],
  template: `
    <div
      class="relative h-full min-h-[32rem] overflow-hidden rounded-[1.75rem] border border-base-300 bg-base-100 shadow-xl">
      <div class="pointer-events-none absolute inset-x-0 top-0 z-[500] flex justify-between p-4">
        <div
          class="pointer-events-auto max-w-sm rounded-[1.5rem] border border-base-100/70 bg-base-100/85 px-4 py-3 shadow-lg backdrop-blur">
          <div class="text-xs font-semibold tracking-[0.25em] text-primary uppercase">
            Site Envelope
          </div>
          <div class="mt-1 text-lg font-semibold">
            @if (preview()?.metadata?.sourceFileName) {
              {{ preview()?.metadata?.sourceFileName }}
            } @else if (activeSource() === 'upload') {
              Upload a boundary file
            } @else {
              Sketch a boundary on the map
            }
          </div>
          <div class="mt-1 text-sm text-base-content/70">
            @if (activeSource() === 'upload') {
              Upload a shapefile, GeoJSON, or KML on the left and the map will zoom to the
              validated AOI.
            } @else {
              Use the polygon or rectangle tools on the map to sketch an AOI preview.
            }
          </div>
        </div>
        <div class="pointer-events-auto">
          <app-due-diligence-basemap-switcher
            [activeBasemapId]="activeBasemap()"
            [basemaps]="basemaps"
            (basemapSelected)="basemapChanged.emit($event)" />
        </div>
      </div>

      <div #mapHost class="h-full w-full"></div>

      @if (isBusy()) {
        <div
          class="absolute inset-0 z-[600] flex items-center justify-center bg-base-100/50 backdrop-blur-sm">
          <div
            class="rounded-[1.5rem] border border-base-100/80 bg-base-100/90 px-5 py-4 shadow-lg">
            <span class="loading loading-md loading-spinner"></span>
            <span class="ml-3 text-sm font-medium">Refreshing AOI preview…</span>
          </div>
        </div>
      }

      @if (!preview()) {
        <div class="pointer-events-none absolute inset-x-4 bottom-4 z-[500]">
          <div
            class="rounded-[1.5rem] border border-dashed border-base-100/80 bg-base-100/78 px-4 py-3 shadow-lg backdrop-blur">
            <div class="flex items-center gap-3 text-sm text-base-content/75">
              <app-icon iconCode="gesture" />
              <span>
                @if (activeSource() === 'upload') {
                  Upload a boundary file to preview the area of interest.
                } @else {
                  Sketch a polygon or rectangle to preview the area of interest.
                }
              </span>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceBuilderMap {
  readonly activeBasemap = input.required<string>();
  readonly activeSource = input<'upload' | 'draw' | null>(null);
  readonly isBusy = input(false);
  readonly preview = input<DueDiligenceAoiPreviewResponse | null>(null);

  readonly basemapChanged = output<string>();
  readonly drawnGeometryChanged = output<DueDiligenceGeoJson | null>();

  protected readonly mapHost = viewChild.required<ElementRef<HTMLDivElement>>('mapHost');
  protected readonly basemaps = dueDiligenceBasemaps;

  private leaflet: typeof Leaflet | null = null;
  private basemapLayers: Leaflet.TileLayer[] = [];
  private drawControl: unknown = null;
  private drawnItems: Leaflet.FeatureGroup | null = null;
  private map: Leaflet.Map | null = null;
  private previewLayer: Leaflet.GeoJSON | null = null;

  constructor() {
    effect(() => {
      const basemapId = this.activeBasemap();
      untracked(() => this.syncBasemap(basemapId));
    });

    effect(() => {
      const preview = this.preview();
      const activeSource = this.activeSource();
      untracked(() => this.syncPreview(preview, activeSource));
    });
  }

  async ngAfterViewInit() {
    const leaflet = await import('leaflet');
    await import('leaflet-draw');

    this.leaflet = leaflet;
    this.map = leaflet.map(this.mapHost().nativeElement, {
      attributionControl: false,
      zoomControl: false,
    });

    leaflet.control.zoom({ position: 'bottomright' }).addTo(this.map);

    this.drawnItems = new leaflet.FeatureGroup();
    this.drawnItems.addTo(this.map);

    const DrawControl = (leaflet.Control as unknown as { Draw: new (options: unknown) => unknown })
      .Draw;
    this.drawControl = new DrawControl({
      draw: {
        circle: false,
        circlemarker: false,
        marker: false,
        polyline: false,
      },
      edit: {
        featureGroup: this.drawnItems,
        remove: true,
      },
    });

    this.map.addControl(this.drawControl as never);
    this.map.on('draw:created', (event: unknown) => this.onDrawCreated(event));
    this.map.on('draw:edited', () => this.emitDrawnGeometry());
    this.map.on('draw:deleted', () => this.emitDrawnGeometry());

    this.syncBasemap(this.activeBasemap());
    this.syncPreview(this.preview(), this.activeSource());

    if (!this.preview()) {
      this.map.setView([33.4484, -112.074], 11);
    }
  }

  ngOnDestroy() {
    this.map?.remove();
  }

  private onDrawCreated(event: unknown) {
    const layer = (event as { layer: Leaflet.Layer }).layer;

    this.drawnItems?.clearLayers();
    this.drawnItems?.addLayer(layer);
    this.emitDrawnGeometry();
  }

  private emitDrawnGeometry() {
    const drawnGeoJson = (this.drawnItems?.toGeoJSON() as DueDiligenceGeoJson | undefined) ?? null;
    const features = (drawnGeoJson as { features?: unknown[] } | undefined)?.features;
    this.drawnGeometryChanged.emit(features?.length ? drawnGeoJson : null);
  }

  private syncBasemap(basemapId: string) {
    if (!this.leaflet || !this.map) {
      return;
    }

    const basemap =
      this.basemaps.find((candidate) => candidate.id === basemapId) ?? this.basemaps[0];

    for (const layer of this.basemapLayers) {
      layer.remove();
    }
    this.basemapLayers = [
      this.leaflet.tileLayer(basemap.tileUrl, {
        attribution: basemap.attribution,
        maxZoom: 20,
      }),
    ];

    if (basemap.overlayTileUrl) {
      this.basemapLayers.push(
        this.leaflet.tileLayer(basemap.overlayTileUrl, {
          attribution: basemap.overlayAttribution ?? basemap.attribution,
          maxZoom: 20,
        }),
      );
    }

    for (const layer of this.basemapLayers) {
      layer.addTo(this.map);
    }
  }

  private syncPreview(
    preview: DueDiligenceAoiPreviewResponse | null,
    activeSource: 'upload' | 'draw' | null,
  ) {
    if (!this.leaflet || !this.map) {
      return;
    }

    this.previewLayer?.remove();
    this.previewLayer = null;

    if (activeSource !== 'draw') {
      this.drawnItems?.clearLayers();
    }

    if (!preview?.geometry) {
      return;
    }

    this.previewLayer = this.leaflet.geoJSON(preview.geometry as never, {
      style: {
        color: '#ae132a',
        dashArray: activeSource === 'draw' ? '8 6' : undefined,
        fillColor: '#1c2b39',
        fillOpacity: 0.16,
        weight: 3,
      },
    });

    this.previewLayer.addTo(this.map);

    const { north, east, south, west } = preview.bounds;
    this.map.fitBounds(
      [
        [south, west],
        [north, east],
      ],
      { padding: [36, 36] },
    );
  }
}
