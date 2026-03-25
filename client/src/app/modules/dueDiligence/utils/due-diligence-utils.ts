import { environment } from 'environments/environment';

export type DueDiligenceBasemap = {
  id: string;
  name: string;
  accentClass: string;
  tileUrl: string;
  attribution: string;
  overlayTileUrl?: string;
  overlayAttribution?: string;
};

export type DueDiligenceAnalysisSection = {
  id: string;
  title: string;
  value: unknown;
  preview: string;
};

export const dueDiligenceBasemaps: DueDiligenceBasemap[] = [
  {
    id: 'satellite',
    name: 'Satellite',
    accentClass: 'from-atwell-blue/20 to-atwell-yellow/20',
    tileUrl:
      'https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}',
    attribution: 'Tiles © Esri',
  },
  {
    id: 'roads',
    name: 'Roads',
    accentClass: 'from-base-100 to-secondary/20',
    tileUrl:
      'https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}',
    attribution: 'Tiles © Esri',
  },
  {
    id: 'hybrid',
    name: 'Hybrid',
    accentClass: 'from-atwell-yellow/15 to-primary/20',
    tileUrl:
      'https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}',
    attribution: 'Tiles © Esri',
    overlayTileUrl:
      'https://services.arcgisonline.com/ArcGIS/rest/services/Reference/World_Boundaries_and_Places/MapServer/tile/{z}/{y}/{x}',
    overlayAttribution: 'Labels © Esri',
  },
];

export const dueDiligenceRendererFieldByLayerId: Record<string, string> = {
  contours: 'contour_type',
  endangered_species: 'LISTING_ST',
  fema_flood_zones: 'viewer_zone_key',
  roads: 'road_class',
  soils: 'hsg',
  wetlands: 'WET_TYPE',
};

export function resolveDueDiligenceApiUrl(url: string) {
  if (!url) {
    return url;
  }

  if (/^https?:\/\//i.test(url)) {
    return url;
  }

  return `${environment.apiUrl}${url.startsWith('/') ? url : `/${url}`}`;
}

export function formatDueDiligenceDate(value?: number | null) {
  if (!value) {
    return 'Pending';
  }

  return new Date(value).toLocaleString();
}

export function formatDueDiligenceBytes(bytes?: number | null) {
  if (!bytes) {
    return '0 B';
  }

  if (bytes < 1024) {
    return `${bytes} B`;
  }

  const kilobytes = bytes / 1024;
  if (kilobytes < 1024) {
    return `${kilobytes.toFixed(1)} KB`;
  }

  const megabytes = kilobytes / 1024;
  if (megabytes < 1024) {
    return `${megabytes.toFixed(1)} MB`;
  }

  return `${(megabytes / 1024).toFixed(1)} GB`;
}

export function formatDueDiligenceArea(areaSquareMeters?: number) {
  if (!areaSquareMeters) {
    return 'N/A';
  }

  const acres = areaSquareMeters / 4046.8564224;
  if (acres >= 0.1) {
    return `${acres.toFixed(2)} acres`;
  }

  return `${areaSquareMeters.toFixed(0)} m²`;
}

export function getDueDiligenceStatusTone(status: string) {
  switch (status.toUpperCase()) {
    case 'COMPLETED':
      return 'badge-success';
    case 'FAILED':
      return 'badge-error';
    case 'PROCESSING':
    case 'IN_PROGRESS':
      return 'badge-info';
    default:
      return 'badge-warning';
  }
}

export function deriveDueDiligenceAnalysisSections(
  analysisResults: unknown,
): DueDiligenceAnalysisSection[] {
  if (!analysisResults || typeof analysisResults !== 'object') {
    return [];
  }

  if (Array.isArray(analysisResults)) {
    return analysisResults.map((value, index) => ({
      id: `section-${index + 1}`,
      title: `Section ${index + 1}`,
      value,
      preview: summarizeDueDiligenceValue(value),
    }));
  }

  return Object.entries(analysisResults).map(([key, value]) => ({
    id: key,
    title: key.replace(/[_-]/g, ' ').replace(/\b\w/g, (match) => match.toUpperCase()),
    value,
    preview: summarizeDueDiligenceValue(value),
  }));
}

export function summarizeDueDiligenceValue(value: unknown): string {
  if (value === null || value === undefined) {
    return 'No data available';
  }

  if (typeof value === 'string') {
    return value;
  }

  if (typeof value === 'number' || typeof value === 'boolean') {
    return `${value}`;
  }

  if (Array.isArray(value)) {
    return value
      .slice(0, 3)
      .map((item) => summarizeDueDiligenceValue(item))
      .join(' • ');
  }

  if (typeof value === 'object') {
    return Object.entries(value)
      .slice(0, 3)
      .map(([key, nestedValue]) => `${key}: ${summarizeDueDiligenceValue(nestedValue)}`)
      .join(' • ');
  }

  return 'No data available';
}
