import {
  createDrawnAoiFile,
  drawnAoiFileName,
  drawnAoiMimeType,
  serializeAoiFeatureToGeoJson,
} from 'app/modules/dueDiligence/components/due-diligence-aoi-geojson';
import Feature from 'ol/Feature';
import Polygon from 'ol/geom/Polygon';
import { fromLonLat } from 'ol/proj';

describe('due diligence AOI GeoJSON helpers', () => {
  it('serializes a polygon as a FeatureCollection in WGS84', () => {
    const polygonFeature = new Feature(
      new Polygon([
        [
          fromLonLat([-112.1, 33.4]),
          fromLonLat([-112.1, 33.5]),
          fromLonLat([-112.0, 33.5]),
          fromLonLat([-112.0, 33.4]),
          fromLonLat([-112.1, 33.4]),
        ],
      ]),
    );

    const geoJson = serializeAoiFeatureToGeoJson(polygonFeature);
    const coordinates = (
      geoJson.features[0]['geometry'] as {
        coordinates: number[][][];
      }
    ).coordinates[0];

    expect(geoJson.type).toBe('FeatureCollection');
    expect(geoJson.features).toHaveLength(1);
    expect(coordinates[0][0]).toBeCloseTo(-112.1, 6);
    expect(coordinates[0][1]).toBeCloseTo(33.4, 6);
    expect(coordinates[2][0]).toBeCloseTo(-112.0, 6);
    expect(coordinates[2][1]).toBeCloseTo(33.5, 6);
  });

  it('creates aoi.geojson with the expected MIME type', async () => {
    const polygonFeature = new Feature(
      new Polygon([
        [
          fromLonLat([-111.9, 33.3]),
          fromLonLat([-111.9, 33.6]),
          fromLonLat([-111.6, 33.6]),
          fromLonLat([-111.6, 33.3]),
          fromLonLat([-111.9, 33.3]),
        ],
      ]),
    );

    const file = createDrawnAoiFile(polygonFeature);

    expect(file.name).toBe(drawnAoiFileName);
    expect(drawnAoiMimeType).toBe('application/geo+json');
    expect(file.type).toBe('application/geo+json');
    expect(file.size).toBeGreaterThan(0);
  });

  it('keeps rectangle AOIs as polygon geometry', () => {
    const rectangleFeature = new Feature(
      new Polygon([
        [
          fromLonLat([-111.9, 33.3]),
          fromLonLat([-111.9, 33.6]),
          fromLonLat([-111.6, 33.6]),
          fromLonLat([-111.6, 33.3]),
          fromLonLat([-111.9, 33.3]),
        ],
      ]),
    );

    const geoJson = serializeAoiFeatureToGeoJson(rectangleFeature);
    const geometry = geoJson.features[0]['geometry'] as {
      type: string;
      coordinates: number[][][];
    };

    expect(geometry.type).toBe('Polygon');
    expect(geometry.coordinates[0]).toHaveLength(5);
  });
});
