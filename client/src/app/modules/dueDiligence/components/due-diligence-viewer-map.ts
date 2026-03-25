import { HttpClient } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  inject,
  input,
  output,
  untracked,
  viewChild,
} from '@angular/core';
import { DueDiligenceBasemapSwitcher } from 'app/modules/dueDiligence/components/due-diligence-basemap-switcher';
import {
  dueDiligenceBasemaps,
  dueDiligenceRendererFieldByLayerId,
  resolveDueDiligenceApiUrl,
} from 'app/modules/dueDiligence/utils/due-diligence-utils';
import { DueDiligenceAoiPreviewResponse } from 'app/modules/dueDiligence/viewmodels/due-diligence-aoi-preview';
import {
  DueDiligenceMapLayerViewModel,
  DueDiligenceMapStyleViewModel,
} from 'app/modules/dueDiligence/viewmodels/due-diligence-viewer';
import type * as Leaflet from 'leaflet';
import { firstValueFrom } from 'rxjs';

type DueDiligenceLeafletLayer = Leaflet.GeoJSON & {
  dueDiligenceId?: string;
  dueDiligenceKey?: string;
};

@Component({
  selector: 'app-due-diligence-viewer-map',
  imports: [DueDiligenceBasemapSwitcher],
  template: `
    <div
      class="relative h-full min-h-[36rem] overflow-hidden rounded-[1.75rem] border border-base-300 bg-base-100 shadow-xl">
      <div class="pointer-events-none absolute inset-x-0 top-0 z-[500] flex justify-end p-4">
        <div class="pointer-events-auto">
          <app-due-diligence-basemap-switcher
            [activeBasemapId]="activeBasemap()"
            [basemaps]="basemaps"
            (basemapSelected)="basemapChanged.emit($event)" />
        </div>
      </div>

      <div #mapHost class="h-full w-full"></div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DueDiligenceViewerMap {
  private readonly http = inject(HttpClient);

  readonly activeBasemap = input.required<string>();
  readonly fallbackPreview = input<DueDiligenceAoiPreviewResponse | null>(null);
  readonly layers = input.required<DueDiligenceMapLayerViewModel[]>();
  readonly requestKey = input.required<number>();
  readonly visibleLayerIds = input.required<Set<string>>();

  readonly basemapChanged = output<string>();

  protected readonly mapHost = viewChild.required<ElementRef<HTMLDivElement>>('mapHost');
  protected readonly basemaps = dueDiligenceBasemaps;

  private hasAppliedInitialBounds = false;
  private lastRequestKey: number | null = null;
  private layerSyncVersion = 0;
  private leaflet: typeof Leaflet | null = null;
  private basemapLayers: Leaflet.TileLayer[] = [];
  private fallbackPreviewLayer: Leaflet.GeoJSON | null = null;
  private loadedLayers = new Map<string, DueDiligenceLeafletLayer>();
  private loadingLayers = new Map<string, Promise<DueDiligenceLeafletLayer | null>>();
  private layerPaneNames = new Map<string, string>();
  private map: Leaflet.Map | null = null;
  private registeredPatternIds = new Set<string>();

  constructor() {
    effect(() => {
      const basemapId = this.activeBasemap();
      untracked(() => this.syncBasemap(basemapId));
    });

    effect(() => {
      const requestKey = this.requestKey();
      untracked(() => this.resetForRequest(requestKey));
    });

    effect(() => {
      this.layers();
      this.visibleLayerIds();
      untracked(() => void this.syncLayers());
    });

    effect(() => {
      this.fallbackPreview();
      this.layers();
      untracked(() => this.syncFallbackPreview());
    });
  }

  async ngAfterViewInit() {
    const leaflet = await import('leaflet');

    this.leaflet = leaflet;
    this.map = leaflet.map(this.mapHost().nativeElement, {
      attributionControl: false,
      zoomControl: false,
    });

    leaflet.control.zoom({ position: 'bottomright' }).addTo(this.map);

    this.syncBasemap(this.activeBasemap());
    this.resetForRequest(this.requestKey());
    await this.syncLayers();
    this.syncFallbackPreview();

    if (!this.hasAppliedInitialBounds) {
      this.map.setView([33.4484, -112.074], 11);
    }
  }

  ngOnDestroy() {
    this.map?.remove();
  }

  private async syncLayers() {
    if (!this.leaflet || !this.map) {
      return;
    }

    const version = ++this.layerSyncVersion;
    const orderedLayers = [...this.layers()].sort((left, right) => left.zIndex - right.zIndex);
    const activeKeys = new Set(orderedLayers.map((layer) => this.makeLayerKey(layer)));
    this.pruneInactiveLayers(activeKeys);

    const results = await Promise.allSettled(
      orderedLayers.map(async (layer) => ({
        key: this.makeLayerKey(layer),
        layer,
        geoJsonLayer: await this.ensureLayer(layer),
      })),
    );

    if (version !== this.layerSyncVersion || !this.map) {
      return;
    }

    const resolvedLayers = results.flatMap((result) =>
      result.status === 'fulfilled' && result.value.geoJsonLayer
        ? [result.value]
        : [],
    );
    const visibleLayerIds = this.visibleLayerIds();

    for (const { layer, geoJsonLayer } of resolvedLayers) {
      if (!geoJsonLayer) {
        continue;
      }

      if (visibleLayerIds.has(layer.id)) {
        if (!this.map.hasLayer(geoJsonLayer)) {
          geoJsonLayer.addTo(this.map);
        }
      } else if (this.map.hasLayer(geoJsonLayer)) {
        this.map.removeLayer(geoJsonLayer);
      }
    }

    if (!this.hasAppliedInitialBounds) {
      const visibleLayers = resolvedLayers
        .filter(({ layer }) => visibleLayerIds.has(layer.id))
        .flatMap(({ geoJsonLayer }) => (geoJsonLayer ? [geoJsonLayer] : []));

      if (visibleLayers.length) {
        const bounds = this.leaflet.featureGroup(visibleLayers).getBounds();
        if (bounds.isValid()) {
          this.map.fitBounds(bounds, { padding: [36, 36] });
          this.hasAppliedInitialBounds = true;
          return;
        }
      }

      if (!this.fallbackPreview()) {
        this.map.setView([33.4484, -112.074], 11);
      }
    }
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

  private syncFallbackPreview() {
    if (!this.leaflet || !this.map) {
      return;
    }

    this.fallbackPreviewLayer?.remove();
    this.fallbackPreviewLayer = null;

    if (
      !this.fallbackPreview() ||
      this.layers().some((layer) => layer.id === 'aoi' || layer.group === 'AOI')
    ) {
      return;
    }

    const pane = this.ensurePane('fallback-preview', 1100);
    this.fallbackPreviewLayer = this.leaflet.geoJSON(this.fallbackPreview()!.geometry as never, {
      pane,
      style: {
        color: '#ae132a',
        dashArray: '8 6',
        fillColor: '#1c2b39',
        fillOpacity: 0.14,
        opacity: 1,
        weight: 3,
      },
    });

    this.fallbackPreviewLayer.addTo(this.map);

    if (!this.hasAppliedInitialBounds) {
      const { north, east, south, west } = this.fallbackPreview()!.bounds;
      this.map.fitBounds(
        [
          [south, west],
          [north, east],
        ],
        { padding: [36, 36] },
      );
      this.hasAppliedInitialBounds = true;
    }
  }

  private resetForRequest(requestKey: number) {
    if (!this.map || this.lastRequestKey === requestKey) {
      return;
    }

    this.lastRequestKey = requestKey;
    this.layerSyncVersion += 1;
    this.hasAppliedInitialBounds = false;
    this.fallbackPreviewLayer?.remove();
    this.fallbackPreviewLayer = null;

    for (const layer of this.loadedLayers.values()) {
      layer.remove();
    }

    this.loadedLayers.clear();
    this.loadingLayers.clear();
    this.layerPaneNames.clear();
    this.registeredPatternIds.clear();
  }

  private pruneInactiveLayers(activeKeys: Set<string>) {
    if (!this.map) {
      return;
    }

    for (const [key, layer] of this.loadedLayers.entries()) {
      if (activeKeys.has(key)) {
        continue;
      }

      if (this.map.hasLayer(layer)) {
        this.map.removeLayer(layer);
      }

      this.loadedLayers.delete(key);
      this.layerPaneNames.delete(key);
    }
  }

  private ensureLayer(model: DueDiligenceMapLayerViewModel) {
    const key = this.makeLayerKey(model);
    const existingLayer = this.loadedLayers.get(key);
    if (existingLayer) {
      return Promise.resolve(existingLayer);
    }

    const existingLoader = this.loadingLayers.get(key);
    if (existingLoader) {
      return existingLoader;
    }

    const loader = this.loadLayer(key, model).catch(() => null).finally(() => {
      this.loadingLayers.delete(key);
    });
    this.loadingLayers.set(key, loader);
    return loader;
  }

  private async loadLayer(key: string, model: DueDiligenceMapLayerViewModel) {
    const pane = this.ensurePane(key, model.zIndex);
    const data = await firstValueFrom(
      this.http.get<object>(resolveDueDiligenceApiUrl(model.sourceUrl), {
        withCredentials: true,
      }),
    );

    const geoJsonLayer = this.leaflet!.geoJSON(data as never, {
      pane,
      onEachFeature: (feature, layer) => {
        const style = this.resolveFeatureStyle(
          model,
          feature.properties as Record<string, unknown>,
        );
        layer.on('add', () => this.applyPatternToLayer(layer, style));
      },
      pointToLayer: (feature, latlng) => {
        const style = this.resolveFeatureStyle(
          model,
          feature.properties as Record<string, unknown>,
        );

        return this.leaflet!.circleMarker(latlng, {
          color: style.strokeColor ?? '#1c2b39',
          fillColor: style.fillColor ?? style.strokeColor ?? '#ae132a',
          fillOpacity: style.fillOpacity ?? 0.45,
          pane,
          radius: style.pointRadius ?? 6,
          weight: style.strokeWidth ?? 2,
        });
      },
      style: (feature) => {
        const style = this.resolveFeatureStyle(
          model,
          feature?.properties as Record<string, unknown>,
        );

        return {
          color: style.strokeColor ?? '#1c2b39',
          dashArray: this.toDashArray(style.lineDashPattern),
          fillColor: style.fillColor ?? style.strokeColor ?? '#6e80a9',
          fillOpacity: style.patternName ? style.fillOpacity ?? 0.14 : style.fillOpacity ?? 0.18,
          opacity: 1,
          weight: style.strokeWidth ?? 2,
        };
      },
    }) as DueDiligenceLeafletLayer;

    geoJsonLayer.dueDiligenceId = model.id;
    geoJsonLayer.dueDiligenceKey = key;
    this.loadedLayers.set(key, geoJsonLayer);
    return geoJsonLayer;
  }

  private resolveFeatureStyle(
    model: DueDiligenceMapLayerViewModel,
    properties: Record<string, unknown> | undefined,
  ) {
    const renderer = model.renderer;

    if (renderer?.type?.toLowerCase() === 'categories') {
      const valueField = renderer.valueField || dueDiligenceRendererFieldByLayerId[model.id];
      const featureValue = valueField ? properties?.[valueField] : undefined;
      const matchingCategory = renderer.categories.find(
        (category) =>
          `${category.value ?? ''}`.toLowerCase() === `${featureValue ?? ''}`.toLowerCase(),
      );

      if (matchingCategory) {
        return matchingCategory.style;
      }
    }

    return renderer?.style ?? model.legendItems[0]?.style ?? this.defaultStyle(model.geometryType);
  }

  private defaultStyle(geometryType: string): DueDiligenceMapStyleViewModel {
    const normalizedGeometryType = geometryType.toLowerCase();

    if (normalizedGeometryType.includes('line')) {
      return {
        strokeColor: '#1c2b39',
        strokeWidth: 2,
        fillOpacity: 0,
      };
    }

    if (normalizedGeometryType.includes('point')) {
      return {
        strokeColor: '#1c2b39',
        fillColor: '#ae132a',
        fillOpacity: 0.45,
        pointRadius: 6,
        strokeWidth: 2,
      };
    }

    return {
      strokeColor: '#1c2b39',
      fillColor: '#6e80a9',
      fillOpacity: 0.18,
      strokeWidth: 2,
    };
  }

  private ensurePane(key: string, zIndex: number) {
    const existingPaneName = this.layerPaneNames.get(key);
    if (existingPaneName) {
      return existingPaneName;
    }

    const paneName = `due-diligence-${key.replace(/[^a-z0-9]+/gi, '-').toLowerCase()}`;
    const pane = this.map!.getPane(paneName) ?? this.map!.createPane(paneName);
    pane.style.zIndex = `${400 + zIndex}`;
    this.layerPaneNames.set(key, paneName);
    return paneName;
  }

  private applyPatternToLayer(layer: Leaflet.Layer, style: DueDiligenceMapStyleViewModel) {
    if (!style.patternName) {
      return;
    }

    const pathLayer = layer as Leaflet.Path & { getElement?: () => SVGElement | null };
    const element = pathLayer.getElement?.();
    if (!element) {
      return;
    }

    const patternId = this.ensurePatternDefinition(style);
    if (!patternId) {
      return;
    }

    element.setAttribute('fill', `url(#${patternId})`);
    element.setAttribute('fill-opacity', `${style.fillOpacity ?? 0.14}`);
  }

  private ensurePatternDefinition(style: DueDiligenceMapStyleViewModel) {
    const svgRoot = this.map?.getPanes().overlayPane.querySelector('svg');
    if (!svgRoot) {
      return null;
    }

    const patternId = this.buildPatternId(style);
    if (this.registeredPatternIds.has(patternId)) {
      return patternId;
    }

    const defs =
      svgRoot.querySelector('defs') ??
      svgRoot.insertBefore(document.createElementNS('http://www.w3.org/2000/svg', 'defs'), svgRoot.firstChild);
    const pattern = document.createElementNS('http://www.w3.org/2000/svg', 'pattern');
    pattern.setAttribute('id', patternId);
    pattern.setAttribute('patternUnits', 'userSpaceOnUse');
    pattern.setAttribute('width', '8');
    pattern.setAttribute('height', '8');
    pattern.setAttribute('patternTransform', 'rotate(45)');

    const background = document.createElementNS('http://www.w3.org/2000/svg', 'rect');
    background.setAttribute('width', '8');
    background.setAttribute('height', '8');
    background.setAttribute('fill', style.fillColor ?? 'transparent');
    background.setAttribute('fill-opacity', `${Math.min(style.fillOpacity ?? 0.12, 0.18)}`);
    pattern.appendChild(background);

    const primaryLine = document.createElementNS('http://www.w3.org/2000/svg', 'line');
    primaryLine.setAttribute('x1', '0');
    primaryLine.setAttribute('y1', '0');
    primaryLine.setAttribute('x2', '0');
    primaryLine.setAttribute('y2', '8');
    primaryLine.setAttribute('stroke', style.strokeColor ?? style.fillColor ?? '#ae132a');
    primaryLine.setAttribute('stroke-width', `${Math.max(style.strokeWidth ?? 1, 1)}`);
    pattern.appendChild(primaryLine);

    if ((style.patternName ?? '').toLowerCase().includes('cross')) {
      const secondaryLine = document.createElementNS('http://www.w3.org/2000/svg', 'line');
      secondaryLine.setAttribute('x1', '4');
      secondaryLine.setAttribute('y1', '0');
      secondaryLine.setAttribute('x2', '4');
      secondaryLine.setAttribute('y2', '8');
      secondaryLine.setAttribute('stroke', style.strokeColor ?? style.fillColor ?? '#ae132a');
      secondaryLine.setAttribute('stroke-width', `${Math.max(style.strokeWidth ?? 1, 1)}`);
      pattern.appendChild(secondaryLine);
    }

    defs.appendChild(pattern);
    this.registeredPatternIds.add(patternId);
    return patternId;
  }

  private buildPatternId(style: DueDiligenceMapStyleViewModel) {
    return [
      'dd-pattern',
      style.patternName ?? 'diagonal',
      style.strokeColor ?? 'stroke',
      style.fillColor ?? 'fill',
      `${style.strokeWidth ?? 1}`,
    ]
      .join('-')
      .replace(/[^a-z0-9]+/gi, '-')
      .toLowerCase();
  }

  private makeLayerKey(model: DueDiligenceMapLayerViewModel) {
    return `${model.id}|${model.sourceUrl}`;
  }

  private toDashArray(lineDashPattern?: string) {
    if (!lineDashPattern) {
      return undefined;
    }

    return lineDashPattern.replace(/,/g, ' ');
  }
}
