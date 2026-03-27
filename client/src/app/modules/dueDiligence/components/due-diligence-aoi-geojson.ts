import Feature from 'ol/Feature';
import GeoJSON from 'ol/format/GeoJSON';
import type Geometry from 'ol/geom/Geometry';

export const drawnAoiFileName = 'aoi.geojson';
export const drawnAoiMimeType = 'application/geo+json';

export type DrawnAoiGeoJson = {
  type: 'FeatureCollection';
  features: Record<string, unknown>[];
};

export function serializeAoiFeatureToGeoJson(
  feature: Feature<Geometry>,
  featureProjection = 'EPSG:3857',
): DrawnAoiGeoJson {
  const format = new GeoJSON();

  return {
    type: 'FeatureCollection',
    features: [
      format.writeFeatureObject(feature, {
        dataProjection: 'EPSG:4326',
        featureProjection,
      }) as Record<string, unknown>,
    ],
  };
}

export function serializeAoiFeatureToGeoJsonString(
  feature: Feature<Geometry>,
  featureProjection = 'EPSG:3857',
): string {
  return JSON.stringify(serializeAoiFeatureToGeoJson(feature, featureProjection), null, 2);
}

export function createDrawnAoiFile(
  feature: Feature<Geometry>,
  featureProjection = 'EPSG:3857',
): File {
  return new File(
    [serializeAoiFeatureToGeoJsonString(feature, featureProjection)],
    drawnAoiFileName,
    {
      type: drawnAoiMimeType,
    },
  );
}
