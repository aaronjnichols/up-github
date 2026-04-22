import { TestBed } from '@angular/core/testing';
import { DueDiligenceAoiImportService } from 'app/modules/dueDiligence/services/due-diligence-aoi-import.service';
import { strFromU8, unzipSync } from 'fflate';
import Feature from 'ol/Feature';
import GeometryCollection from 'ol/geom/GeometryCollection';
import LineString from 'ol/geom/LineString';
import Polygon from 'ol/geom/Polygon';
import shp from 'shpjs';

vi.mock('shpjs', () => ({
  default: vi.fn(),
}));
vi.mock('fflate', () => ({
  strFromU8: vi.fn(),
  unzipSync: vi.fn(),
}));

describe('DueDiligenceAoiImportService', () => {
  let service: DueDiligenceAoiImportService;
  const shpMock = vi.mocked(shp);
  const unzipSyncMock = vi.mocked(unzipSync);
  const strFromU8Mock = vi.mocked(strFromU8);

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [DueDiligenceAoiImportService],
    });

    service = TestBed.inject(DueDiligenceAoiImportService);
    shpMock.mockReset();
    unzipSyncMock.mockReset();
    strFromU8Mock.mockReset();
  });

  it('imports a zipped shapefile and returns preview features', async () => {
    const zipFile = new File(['zip'], 'site.zip', { type: 'application/zip' });

    shpMock.mockResolvedValue({
      type: 'FeatureCollection',
      fileName: 'site',
      features: [
        {
          type: 'Feature',
          properties: {},
          geometry: {
            type: 'Polygon',
            coordinates: [
              [
                [-112, 33],
                [-111.99, 33],
                [-111.99, 33.01],
                [-112, 33.01],
                [-112, 33],
              ],
            ],
          },
        },
      ],
    });

    const result = await service.importFile(zipFile);

    expect(result.displayLabel).toBe('site');
    expect(result.statusMessage).toBe('Preview ready for site.');
    expect(result.features).toHaveLength(1);
    expect(result.submissionFile).toBe(zipFile);
  });

  it('imports a kml file and normalizes the queued submission to geojson', async () => {
    vi.spyOn(service['kmlFormat'], 'readFeatures').mockReturnValue([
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

    const result = await service.importFile(
      new File(['<kml></kml>'], 'site.kml', {
        type: 'application/vnd.google-earth.kml+xml',
      }),
    );

    expect(result.displayLabel).toBe('site');
    expect(result.features).toHaveLength(1);
    expect(result.submissionFile.name).toBe('site.geojson');
    expect(result.submissionFile.type).toBe('application/geo+json');
    await expect(readBlobText(result.submissionFile)).resolves.toContain(
      '"type": "FeatureCollection"',
    );
  });

  it('imports a kmz file and normalizes the queued submission to geojson', async () => {
    vi.spyOn(service['kmlFormat'], 'readFeatures').mockReturnValue([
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
    unzipSyncMock.mockReturnValue({
      'doc.kml': new Uint8Array([1, 2, 3]),
    });
    strFromU8Mock.mockReturnValue('<kml></kml>');

    const result = await service.importFile(
      new File(['kmz'], 'site.kmz', {
        type: 'application/vnd.google-earth.kmz',
      }),
    );

    expect(result.displayLabel).toBe('site');
    expect(result.features).toHaveLength(1);
    expect(result.submissionFile.name).toBe('site.geojson');
    expect(result.submissionFile.type).toBe('application/geo+json');
    expect(strFromU8Mock).toHaveBeenCalledWith(new Uint8Array([1, 2, 3]));
    await expect(readBlobText(result.submissionFile)).resolves.toContain(
      '"type": "FeatureCollection"',
    );
  });

  it('flattens supported geometry collection children from imported kml features', async () => {
    vi.spyOn(service['kmlFormat'], 'readFeatures').mockReturnValue([
      new Feature({
        geometry: new GeometryCollection([
          new Polygon([
            [
              [-1, -1],
              [1, -1],
              [1, 1],
              [-1, 1],
              [-1, -1],
            ],
          ]),
          new LineString([
            [2, 2],
            [3, 2],
            [3, 3],
            [2, 3],
            [2, 2],
          ]),
        ]),
      }),
    ]);

    const result = await service.importFile(
      new File(['<kml></kml>'], 'site.kml', {
        type: 'application/vnd.google-earth.kml+xml',
      }),
    );

    const submissionText = await readBlobText(result.submissionFile);

    expect(result.features).toHaveLength(2);
    expect(result.features.map((feature) => feature.getGeometry()?.getType())).toEqual([
      'Polygon',
      'LineString',
    ]);
    expect(submissionText).not.toContain('"type":"GeometryCollection"');
    expect(submissionText).not.toContain('"type": "GeometryCollection"');
  });

  it('imports a line-based shapefile preview when the backend can normalize it', async () => {
    shpMock.mockResolvedValue({
      type: 'FeatureCollection',
      fileName: 'parcel-boundary',
      features: [
        {
          type: 'Feature',
          properties: {},
          geometry: {
            type: 'LineString',
            coordinates: [
              [-112, 33],
              [-111.99, 33],
              [-111.99, 33.01],
              [-112, 33.01],
              [-112, 33],
            ],
          },
        },
      ],
    });

    const result = await service.importFile(
      new File(['zip'], 'parcel-boundary.zip', { type: 'application/zip' }),
    );

    expect(result.displayLabel).toBe('parcel-boundary');
    expect(result.statusMessage).toBe('Preview ready for parcel-boundary.');
    expect(result.features).toHaveLength(1);
    expect(result.features[0].getGeometry()).toBeInstanceOf(LineString);
  });

  it('rejects an uploaded polygon AOI that exceeds the acreage limit', async () => {
    shpMock.mockResolvedValue({
      type: 'FeatureCollection',
      fileName: 'oversize-site',
      features: [
        {
          type: 'Feature',
          properties: {},
          geometry: {
            type: 'Polygon',
            coordinates: [
              [
                [-112.02, 33.42],
                [-111.93, 33.42],
                [-111.93, 33.51],
                [-112.02, 33.51],
                [-112.02, 33.42],
              ],
            ],
          },
        },
      ],
    });

    await expect(
      service.importFile(new File(['zip'], 'oversize-site.zip', { type: 'application/zip' })),
    ).rejects.toThrow('The Due Diligence tool supports AOIs up to 10,000 acres.');
  });

  it('rejects an uploaded closed polyline AOI that exceeds the acreage limit after polygonization', async () => {
    shpMock.mockResolvedValue({
      type: 'FeatureCollection',
      fileName: 'oversize-boundary',
      features: [
        {
          type: 'Feature',
          properties: {},
          geometry: {
            type: 'LineString',
            coordinates: [
              [-112.02, 33.42],
              [-111.93, 33.42],
              [-111.93, 33.51],
              [-112.02, 33.51],
              [-112.02, 33.42],
            ],
          },
        },
      ],
    });

    await expect(
      service.importFile(new File(['zip'], 'oversize-boundary.zip', { type: 'application/zip' })),
    ).rejects.toThrow('The Due Diligence tool supports AOIs up to 10,000 acres.');
  });

  it('fails cleanly for an empty zip shapefile result', async () => {
    shpMock.mockResolvedValue({
      type: 'FeatureCollection',
      fileName: 'site',
      features: [],
    });

    await expect(
      service.importFile(new File(['zip'], 'site.zip', { type: 'application/zip' })),
    ).rejects.toThrow('AOI preview requires polygon geometry or polyline boundaries.');
  });

  it('fails cleanly when a zip shapefile has unsupported geometry', async () => {
    shpMock.mockResolvedValue({
      type: 'FeatureCollection',
      fileName: 'site',
      features: [
        {
          type: 'Feature',
          properties: {},
          geometry: {
            type: 'Point',
            coordinates: [-112, 33],
          },
        },
      ],
    });

    await expect(
      service.importFile(new File(['zip'], 'site.zip', { type: 'application/zip' })),
    ).rejects.toThrow('AOI preview requires polygon geometry or polyline boundaries.');
  });

  it('fails cleanly for malformed kml', async () => {
    vi.spyOn(service['kmlFormat'], 'readFeatures').mockReturnValue([]);

    await expect(
      service.importFile(
        new File(['<kml><Placemark></kml>'], 'site.kml', {
          type: 'application/vnd.google-earth.kml+xml',
        }),
      ),
    ).rejects.toThrow('AOI preview requires polygon geometry or polyline boundaries.');
  });

  it('fails cleanly when a kmz file does not contain a kml document', async () => {
    unzipSyncMock.mockReturnValue({
      'images/icon.png': new Uint8Array([0]),
    });

    await expect(
      service.importFile(
        new File(['kmz'], 'site.kmz', {
          type: 'application/vnd.google-earth.kmz',
        }),
      ),
    ).rejects.toThrow('KMZ files must contain a KML document.');
  });

  it('rejects unsupported file types', async () => {
    await expect(
      service.importFile(new File(['{}'], 'site.geojson', { type: 'application/geo+json' })),
    ).rejects.toThrow('Only ZIP shapefile bundles, KML files, and KMZ files are supported.');
  });
});

function readBlobText(file: Blob): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onerror = () => reject(reader.error);
    reader.onload = () => resolve(typeof reader.result === 'string' ? reader.result : '');
    reader.readAsText(file);
  });
}
