import { Injectable } from '@angular/core';
import { createAoiGeoJsonFile } from 'app/modules/dueDiligence/components/due-diligence-aoi-geojson';
import { getUploadedAoiValidationResult } from 'app/modules/dueDiligence/utils/due-diligence-aoi-validation';
import { strFromU8, unzipSync } from 'fflate';
import type { Extent } from 'ol/extent';
import { createEmpty, extend, isEmpty } from 'ol/extent';
import Feature from 'ol/Feature';
import GeoJSON from 'ol/format/GeoJSON';
import KML from 'ol/format/KML';
import type Geometry from 'ol/geom/Geometry';
import GeometryCollection from 'ol/geom/GeometryCollection';
import shp from 'shpjs';

type ShpJsGeoJson = {
  fileName?: string;
  features?: unknown[];
  type?: string;
};
type KmzArchiveEntries = Record<string, Uint8Array>;

export type DueDiligenceAoiImportResult = {
  sourceFile: File;
  submissionFile: File;
  features: Feature<Geometry>[];
  displayLabel: string;
  statusMessage: string;
  extent: Extent;
};

@Injectable({
  providedIn: 'root',
})
export class DueDiligenceAoiImportService {
  private readonly geoJsonFormat = new GeoJSON();
  private readonly kmlFormat = new KML();

  async importFile(file: File): Promise<DueDiligenceAoiImportResult> {
    const extension = this.getExtension(file.name);

    if (extension === '.zip') {
      return this.importZipFile(file);
    }

    if (extension === '.kmz') {
      return this.importKmzFile(file);
    }

    if (extension === '.kml') {
      return this.importKmlFile(file);
    }

    throw new Error('Only ZIP shapefile bundles, KML files, and KMZ files are supported.');
  }

  private async importZipFile(file: File): Promise<DueDiligenceAoiImportResult> {
    const parsed = (await shp(await this.readFileAsArrayBuffer(file))) as
      | ShpJsGeoJson
      | ShpJsGeoJson[];

    if (Array.isArray(parsed)) {
      if (parsed.length !== 1) {
        throw new Error('ZIP shapefile bundles must contain exactly one shapefile.');
      }

      return this.createImportResult(file, parsed[0], parsed[0]?.fileName);
    }

    return this.createImportResult(file, parsed, parsed?.fileName);
  }

  private async importKmlFile(file: File): Promise<DueDiligenceAoiImportResult> {
    return this.importKmlText(
      file,
      this.getDisplayLabel(file.name),
      await this.readFileAsText(file),
    );
  }

  private async importKmzFile(file: File): Promise<DueDiligenceAoiImportResult> {
    const archiveEntries = this.readKmzArchive(await this.readFileAsArrayBuffer(file));
    const kmlEntryPath = this.getKmzKmlEntryPath(archiveEntries);

    if (!kmlEntryPath) {
      throw new Error('KMZ files must contain a KML document.');
    }

    return this.importKmlText(
      file,
      this.getDisplayLabel(file.name),
      strFromU8(archiveEntries[kmlEntryPath]),
    );
  }

  private createImportResult(
    file: File,
    geoJson: ShpJsGeoJson | undefined,
    fileName?: string,
  ): DueDiligenceAoiImportResult {
    const features = this.geoJsonFormat.readFeatures(geoJson ?? {}, {
      dataProjection: 'EPSG:4326',
      featureProjection: 'EPSG:3857',
    });

    return this.buildImportResult(file, this.getDisplayLabel(fileName ?? file.name), features);
  }

  private buildImportResult(
    file: File,
    displayLabel: string,
    features: Feature<Geometry>[],
    normalizeSubmissionToGeoJson = false,
  ): DueDiligenceAoiImportResult {
    const previewFeatures = features.flatMap((feature) => this.getSupportedAoiFeatures(feature));

    if (!previewFeatures.length) {
      throw new Error('AOI preview requires polygon geometry or polyline boundaries.');
    }

    const validationResult = getUploadedAoiValidationResult(previewFeatures);

    if (validationResult?.exceedsLimit) {
      throw new Error(validationResult.message);
    }

    const extent = createEmpty();
    for (const feature of previewFeatures) {
      const geometry = feature.getGeometry();
      if (geometry) {
        extend(extent, geometry.getExtent());
      }
    }

    if (isEmpty(extent)) {
      throw new Error('Unable to calculate the AOI map extent.');
    }

    return {
      sourceFile: file,
      submissionFile: normalizeSubmissionToGeoJson
        ? createAoiGeoJsonFile(previewFeatures, `${displayLabel}.geojson`)
        : file,
      features: previewFeatures,
      displayLabel,
      statusMessage: `Preview ready for ${displayLabel}.`,
      extent,
    };
  }

  private importKmlText(
    file: File,
    displayLabel: string,
    kmlText: string,
  ): DueDiligenceAoiImportResult {
    const features = this.kmlFormat.readFeatures(kmlText, {
      dataProjection: 'EPSG:4326',
      featureProjection: 'EPSG:3857',
    });

    return this.buildImportResult(file, displayLabel, features, true);
  }

  private getSupportedAoiFeatures(feature: Feature<Geometry>): Feature<Geometry>[] {
    const geometry = feature.getGeometry();

    if (!geometry) {
      return [];
    }

    if (this.isSupportedAoiGeometryType(geometry.getType())) {
      return [feature.clone()];
    }

    if (!(geometry instanceof GeometryCollection)) {
      return [];
    }

    return geometry
      .getGeometriesArrayRecursive()
      .filter((childGeometry) => this.isSupportedAoiGeometryType(childGeometry.getType()))
      .map((childGeometry) => {
        const clonedFeature = feature.clone();
        clonedFeature.setGeometry(childGeometry.clone());
        return clonedFeature;
      });
  }

  private isSupportedAoiGeometryType(geometryType: string): boolean {
    return (
      geometryType === 'Polygon' ||
      geometryType === 'MultiPolygon' ||
      geometryType === 'LineString' ||
      geometryType === 'MultiLineString'
    );
  }

  private getExtension(fileName: string): string {
    const extensionIndex = fileName.lastIndexOf('.');
    return extensionIndex >= 0 ? fileName.slice(extensionIndex).toLowerCase() : '';
  }

  private getDisplayLabel(fileName: string): string {
    const extensionIndex = fileName.lastIndexOf('.');
    return extensionIndex >= 0 ? fileName.slice(0, extensionIndex) : fileName;
  }

  private readKmzArchive(fileBuffer: ArrayBuffer): KmzArchiveEntries {
    try {
      return unzipSync(new Uint8Array(fileBuffer)) as KmzArchiveEntries;
    } catch {
      throw new Error('The uploaded KMZ file is not a valid ZIP archive.');
    }
  }

  private getKmzKmlEntryPath(archiveEntries: KmzArchiveEntries): string | null {
    const kmlEntryPaths = Object.keys(archiveEntries).filter((entryPath) =>
      entryPath.toLowerCase().endsWith('.kml'),
    );

    if (!kmlEntryPaths.length) {
      return null;
    }

    return (
      kmlEntryPaths.find((entryPath) => {
        const normalizedPath = entryPath.replaceAll('\\', '/').toLowerCase();
        return normalizedPath === 'doc.kml' || normalizedPath.endsWith('/doc.kml');
      }) ?? kmlEntryPaths[0]
    );
  }

  private async readFileAsArrayBuffer(file: File): Promise<ArrayBuffer> {
    if (typeof file.arrayBuffer === 'function') {
      return file.arrayBuffer();
    }

    return new Response(file).arrayBuffer();
  }

  private async readFileAsText(file: File): Promise<string> {
    if (typeof file.text === 'function') {
      return file.text();
    }

    return new Response(file).text();
  }
}
