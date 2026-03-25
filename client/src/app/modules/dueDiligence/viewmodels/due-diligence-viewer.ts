import { DueDiligenceReportRequestViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-report-request';

export type DueDiligenceViewerResponse = {
  request: DueDiligenceReportRequestViewModel;
  requestStatus: string;
  analysisResults: unknown | null;
  layerCatalog: DueDiligenceMapLayerViewModel[];
  artifactDownloads: DueDiligenceViewerArtifactDownloadViewModel[];
  chatEnabled: boolean;
  warnings: string[];
};

export type DueDiligenceMapLayerViewModel = {
  id: string;
  name: string;
  group: string;
  geometryType: string;
  sourceUrl: string;
  visibleByDefault: boolean;
  zIndex: number;
  legendItems: DueDiligenceMapLegendItemViewModel[];
  renderer?: DueDiligenceMapRendererViewModel;
};

export type DueDiligenceMapLegendItemViewModel = {
  label: string;
  value?: string;
  style: DueDiligenceMapStyleViewModel;
};

export type DueDiligenceMapRendererViewModel = {
  type: string;
  valueField?: string;
  style?: DueDiligenceMapStyleViewModel;
  categories: DueDiligenceMapRendererCategoryViewModel[];
};

export type DueDiligenceMapRendererCategoryViewModel = {
  value?: string;
  label: string;
  style: DueDiligenceMapStyleViewModel;
};

export type DueDiligenceMapStyleViewModel = {
  strokeColor?: string;
  fillColor?: string;
  strokeWidth: number;
  fillOpacity: number;
  lineDashPattern?: string;
  patternName?: string;
  pointRadius?: number;
};

export type DueDiligenceViewerArtifactDownloadViewModel = {
  id: string;
  name: string;
  kind: string;
  contentType: string;
  downloadUrl: string;
};
