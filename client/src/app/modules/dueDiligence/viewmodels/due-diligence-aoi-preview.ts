export type DueDiligenceGeoJson = {
  type: string;
  [key: string]: unknown;
};

export type DueDiligenceUploadedAoiDraft = {
  mode: 'upload';
  file: File | null;
  uploadedAttachmentId?: number;
  uploadedAttachmentUniqueId?: string;
  uploadedFileName?: string;
};

export type DueDiligenceDrawnAoiDraft = {
  mode: 'draw';
  drawnGeoJson: DueDiligenceGeoJson | null;
};

export type DueDiligenceAoiDraft = DueDiligenceUploadedAoiDraft | DueDiligenceDrawnAoiDraft;

export type DueDiligenceAoiPreviewRequest = {
  uploadedFileAttachmentId?: number;
  uploadedAttachmentUniqueId?: string;
  uploadedFileName?: string;
  drawnGeoJson?: DueDiligenceGeoJson;
};

export type DueDiligenceMapBoundsViewModel = {
  west: number;
  south: number;
  east: number;
  north: number;
};

export type DueDiligenceAoiPreviewMetadataViewModel = {
  sourceMode: string;
  sourceFileName?: string;
  geometryType: string;
  featureCount: number;
  wasPolygonized: boolean;
  areaSquareMeters?: number;
  centroidLongitude?: number;
  centroidLatitude?: number;
};

export type DueDiligenceAoiPreviewResponse = {
  geometry: DueDiligenceGeoJson;
  bounds: DueDiligenceMapBoundsViewModel;
  warnings: string[];
  metadata: DueDiligenceAoiPreviewMetadataViewModel;
};
