import { area as getGeoJsonArea } from '@turf/area';
import { polygonize } from '@turf/polygonize';
import { union } from '@turf/union';
import {
  serializeAoiFeaturesToGeoJson,
  type DrawnAoiGeoJson,
} from 'app/modules/dueDiligence/components/due-diligence-aoi-geojson';
import type {
  Feature as GeoJsonFeature,
  GeoJsonProperties,
  LineString,
  MultiLineString,
  MultiPolygon,
  Polygon,
} from 'geojson';
import Feature from 'ol/Feature';
import type Geometry from 'ol/geom/Geometry';
import OlPolygon from 'ol/geom/Polygon';

const squareMetersPerAcre = 4046.8564224;

export const dueDiligenceAoiMaxAcres = 10_000;

export type DueDiligenceAoiValidationResult = {
  acres: number;
  exceedsLimit: boolean;
  message: string;
};

type GeoJsonLineFeature = GeoJsonFeature<LineString | MultiLineString, GeoJsonProperties>;
type GeoJsonPolygonFeature = GeoJsonFeature<Polygon | MultiPolygon, GeoJsonProperties>;
type GeoJsonSimplePolygonFeature = GeoJsonFeature<Polygon, GeoJsonProperties>;
type PolygonizedFaceRecord = {
  areaSquareMeters: number;
  feature: GeoJsonSimplePolygonFeature;
  geometry: OlPolygon;
  parentIndex: number | null;
};

export function createDueDiligenceAoiValidationResultFromAreaSquareMeters(
  areaSquareMeters: number,
) {
  return createDueDiligenceAoiValidationResult(areaSquareMeters / squareMetersPerAcre);
}

export function createDueDiligenceAoiValidationResult(
  acres: number,
): DueDiligenceAoiValidationResult {
  const exceedsLimit = acres > dueDiligenceAoiMaxAcres;

  return {
    acres,
    exceedsLimit,
    message: exceedsLimit ? formatDueDiligenceAoiLimitMessage(acres) : '',
  };
}

export function getUploadedAoiValidationResult(
  features: Feature<Geometry>[],
): DueDiligenceAoiValidationResult | null {
  const polygonFeatures = getPolygonFeaturesForValidation(features);

  if (!polygonFeatures.length) {
    return null;
  }

  const mergedPolygonFeature = mergePolygonFeatures(polygonFeatures);

  if (!mergedPolygonFeature) {
    return null;
  }

  return createDueDiligenceAoiValidationResultFromAreaSquareMeters(
    getGeoJsonArea(mergedPolygonFeature),
  );
}

export function formatDueDiligenceAoiLimitMessage(acres: number) {
  return `AOI is ${formatDueDiligenceAoiAcres(acres)} acres. The Due Diligence tool supports AOIs up to ${dueDiligenceAoiMaxAcres.toLocaleString()} acres.`;
}

function getPolygonFeaturesForValidation(features: Feature<Geometry>[]) {
  const geoJson = serializeAoiFeaturesToGeoJson(features);
  const polygonFeatures = geoJson.features.filter(isGeoJsonPolygonFeature);
  const lineFeatures = geoJson.features.filter(isGeoJsonLineFeature);

  if (!lineFeatures.length) {
    return polygonFeatures;
  }

  return [...polygonFeatures, ...polygonizeLineFeatures(lineFeatures)];
}

function polygonizeLineFeatures(lineFeatures: GeoJsonLineFeature[]): GeoJsonPolygonFeature[] {
  const polygonizedFeatures = polygonize({
    type: 'FeatureCollection',
    features: lineFeatures,
  }).features;

  return createPolygonFeaturesFromPolygonizedFaces(
    polygonizedFeatures.filter(isGeoJsonPolygonFeature),
  );
}

function mergePolygonFeatures(polygonFeatures: GeoJsonPolygonFeature[]) {
  if (!polygonFeatures.length) {
    return null;
  }

  if (polygonFeatures.length === 1) {
    return polygonFeatures[0];
  }

  return union({
    type: 'FeatureCollection',
    features: polygonFeatures,
  });
}

function createPolygonFeaturesFromPolygonizedFaces(
  polygonizedFeatures: GeoJsonPolygonFeature[],
): GeoJsonSimplePolygonFeature[] {
  const polygonRecords = dedupePolygonFeatures(
    polygonizedFeatures.flatMap(toSimplePolygonFeatures),
  ).map((feature): PolygonizedFaceRecord => ({
    areaSquareMeters: getGeoJsonArea(feature),
    feature,
    geometry: new OlPolygon(feature.geometry.coordinates as unknown as number[][][]),
    parentIndex: null,
  }));
  const polygonDepths = polygonRecords.map((_, polygonIndex) => {
    polygonRecords[polygonIndex].parentIndex = getParentPolygonIndex(polygonRecords, polygonIndex);
    return getPolygonDepth(polygonRecords, polygonIndex);
  });

  return polygonRecords.flatMap((polygonRecord, polygonIndex) => {
    if (polygonDepths[polygonIndex] % 2 === 1) {
      return [];
    }

    const holeCoordinates = polygonRecords.flatMap((candidateRecord, candidateIndex) =>
      candidateRecord.parentIndex === polygonIndex && polygonDepths[candidateIndex] % 2 === 1
        ? [candidateRecord.feature.geometry.coordinates[0]]
        : [],
    );

    return [
      {
        type: 'Feature',
        properties: polygonRecord.feature.properties,
        geometry: {
          type: 'Polygon',
          coordinates: [polygonRecord.feature.geometry.coordinates[0], ...holeCoordinates],
        },
      },
    ];
  });
}

function dedupePolygonFeatures(
  polygonFeatures: GeoJsonSimplePolygonFeature[],
): GeoJsonSimplePolygonFeature[] {
  const seenPolygonKeys = new Set<string>();

  return polygonFeatures.filter((feature) => {
    const polygonKey = getPolygonFeatureKey(feature);

    if (seenPolygonKeys.has(polygonKey)) {
      return false;
    }

    seenPolygonKeys.add(polygonKey);
    return true;
  });
}

function getPolygonFeatureKey(feature: GeoJsonSimplePolygonFeature): string {
  return getRingKey(feature.geometry.coordinates[0]);
}

function getRingKey(ring: Polygon['coordinates'][number]): string {
  const openRing = ring.slice(0, -1);

  if (!openRing.length) {
    return '';
  }

  const ringDirections = [openRing, [...openRing].reverse()];

  return ringDirections
    .map((candidateRing) => {
      let canonicalRingKey = '';

      for (let ringIndex = 0; ringIndex < candidateRing.length; ringIndex++) {
        const rotatedRing = [
          ...candidateRing.slice(ringIndex),
          ...candidateRing.slice(0, ringIndex),
          candidateRing[ringIndex],
        ];
        const rotatedRingKey = rotatedRing.map((position) => position.join(',')).join(';');

        if (canonicalRingKey === '' || rotatedRingKey < canonicalRingKey) {
          canonicalRingKey = rotatedRingKey;
        }
      }

      return canonicalRingKey;
    })
    .sort()[0];
}

function toSimplePolygonFeatures(feature: GeoJsonPolygonFeature): GeoJsonSimplePolygonFeature[] {
  if (feature.geometry.type === 'Polygon') {
    return [
      {
        type: 'Feature',
        properties: feature.properties,
        geometry: feature.geometry,
      },
    ];
  }

  return feature.geometry.coordinates.map((coordinates) => ({
    type: 'Feature',
    properties: feature.properties,
    geometry: {
      type: 'Polygon',
      coordinates,
    },
  }));
}

function getParentPolygonIndex(
  polygonRecords: PolygonizedFaceRecord[],
  polygonIndex: number,
): number | null {
  const polygonRecord = polygonRecords[polygonIndex];
  const interiorPoint = polygonRecord.geometry.getInteriorPoint().getCoordinates();
  let parentPolygonIndex: number | null = null;
  let parentAreaSquareMeters = Number.POSITIVE_INFINITY;

  for (let candidateIndex = 0; candidateIndex < polygonRecords.length; candidateIndex++) {
    if (candidateIndex === polygonIndex) {
      continue;
    }

    const candidateRecord = polygonRecords[candidateIndex];

    if (
      candidateRecord.areaSquareMeters <= polygonRecord.areaSquareMeters ||
      !candidateRecord.geometry.intersectsCoordinate(interiorPoint) ||
      candidateRecord.areaSquareMeters >= parentAreaSquareMeters
    ) {
      continue;
    }

    parentPolygonIndex = candidateIndex;
    parentAreaSquareMeters = candidateRecord.areaSquareMeters;
  }

  return parentPolygonIndex;
}

function getPolygonDepth(
  polygonRecords: PolygonizedFaceRecord[],
  polygonIndex: number,
): number {
  let polygonDepth = 0;
  let currentParentIndex = polygonRecords[polygonIndex].parentIndex;

  while (currentParentIndex !== null) {
    polygonDepth += 1;
    currentParentIndex = polygonRecords[currentParentIndex].parentIndex;
  }

  return polygonDepth;
}

function isGeoJsonLineFeature(
  feature: DrawnAoiGeoJson['features'][number],
): feature is GeoJsonLineFeature {
  return feature.geometry.type === 'LineString' || feature.geometry.type === 'MultiLineString';
}

function isGeoJsonPolygonFeature(
  feature: DrawnAoiGeoJson['features'][number],
): feature is GeoJsonPolygonFeature {
  return feature.geometry.type === 'Polygon' || feature.geometry.type === 'MultiPolygon';
}

function formatDueDiligenceAoiAcres(acres: number) {
  return acres.toLocaleString(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}
