import type {
  FeatureCollection as GeoJsonFeatureCollection,
  Geometry as GeoJsonGeometry,
  GeoJsonProperties,
} from 'geojson';
import Feature from 'ol/Feature';
import GeoJSON from 'ol/format/GeoJSON';
import type Geometry from 'ol/geom/Geometry';

export const drawnAoiFileName = 'aoi.geojson';
export const drawnAoiMimeType = 'application/geo+json';

export type DrawnAoiGeoJson = GeoJsonFeatureCollection<GeoJsonGeometry, GeoJsonProperties>;

export function serializeAoiFeatureToGeoJson(
  feature: Feature<Geometry>,
  featureProjection = 'EPSG:3857',
): DrawnAoiGeoJson {
  return serializeAoiFeaturesToGeoJson([feature], featureProjection);
}

export function serializeAoiFeaturesToGeoJson(
  features: Feature<Geometry>[],
  featureProjection = 'EPSG:3857',
): DrawnAoiGeoJson {
  const format = new GeoJSON();

  return format.writeFeaturesObject(features, {
    dataProjection: 'EPSG:4326',
    featureProjection,
  });
}

export function serializeAoiFeatureToGeoJsonString(
  feature: Feature<Geometry>,
  featureProjection = 'EPSG:3857',
): string {
  return JSON.stringify(serializeAoiFeatureToGeoJson(feature, featureProjection), null, 2);
}

export function serializeAoiFeaturesToGeoJsonString(
  features: Feature<Geometry>[],
  featureProjection = 'EPSG:3857',
): string {
  return JSON.stringify(serializeAoiFeaturesToGeoJson(features, featureProjection), null, 2);
}

export function createDrawnAoiFile(
  feature: Feature<Geometry>,
  featureProjection = 'EPSG:3857',
): File {
  return createAoiGeoJsonFile([feature], drawnAoiFileName, featureProjection);
}

export function createAoiGeoJsonFile(
  features: Feature<Geometry>[],
  fileName = drawnAoiFileName,
  featureProjection = 'EPSG:3857',
): File {
  return new File([serializeAoiFeaturesToGeoJsonString(features, featureProjection)], fileName, {
    type: drawnAoiMimeType,
  });
}
