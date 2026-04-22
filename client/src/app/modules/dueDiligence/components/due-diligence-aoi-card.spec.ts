import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { FileInput } from 'app/components/file-input/file-input';
import { DueDiligenceAoiCard } from 'app/modules/dueDiligence/components/due-diligence-aoi-card';
import {
  DueDiligenceAoiImportResult,
  DueDiligenceAoiImportService,
} from 'app/modules/dueDiligence/services/due-diligence-aoi-import.service';
import { DueDiligenceAoiSearchService } from 'app/modules/dueDiligence/services/due-diligence-aoi-search.service';
import Feature from 'ol/Feature';
import Polygon from 'ol/geom/Polygon';
import { of } from 'rxjs';
import type { MockedObject } from 'vitest';

describe('DueDiligenceAoiCard', () => {
  let component: DueDiligenceAoiCard;
  let fixture: ComponentFixture<DueDiligenceAoiCard>;
  let aoiImportService: MockedObject<DueDiligenceAoiImportService>;

  beforeEach(async () => {
    const aoiImportServiceSpy = {
      importFile: vi.fn(),
    };
    const aoiSearchServiceSpy = {
      search: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [DueDiligenceAoiCard],
      providers: [
        { provide: DueDiligenceAoiImportService, useValue: aoiImportServiceSpy },
        { provide: DueDiligenceAoiSearchService, useValue: aoiSearchServiceSpy },
      ],
    }).compileComponents();

    aoiImportService = TestBed.inject(
      DueDiligenceAoiImportService,
    ) as MockedObject<DueDiligenceAoiImportService>;
    TestBed.inject(DueDiligenceAoiSearchService).search = vi.fn().mockReturnValue(of([]));

    fixture = TestBed.createComponent(DueDiligenceAoiCard);
    component = fixture.componentInstance;
  });

  it('shows the map editor and upload input together', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('app-due-diligence-aoi-map-editor')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('app-file-input')).not.toBeNull();
  });

  it('emits a drawn geojson file when the AOI is saved', () => {
    const emittedFiles: File[][] = [];
    const aoiFile = new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' });

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));

    component['onDrawnFeatureChanged'](true);
    component['onDrawnAoiSaved'](aoiFile);

    expect(component['drawnFile']()).toBe(aoiFile);
    expect(component['isDrawnAoiDirty']()).toBe(false);
    expect(component['statusText']()).toBe('Saved AOI');
    expect(emittedFiles).toEqual([[aoiFile]]);
  });

  it('clears the emitted file list when a saved AOI becomes dirty', () => {
    const emittedFiles: File[][] = [];
    const aoiFile = new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' });

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));

    component['onDrawnAoiSaved'](aoiFile);
    component['onDrawnAoiDirtyChanged'](true);

    expect(component['isDrawnAoiDirty']()).toBe(true);
    expect(emittedFiles.at(-1)).toEqual([]);
  });

  it('imports a zipped shapefile preview and replaces an existing drawn AOI', async () => {
    const emittedFiles: File[][] = [];
    const uploadFile = new File(['zip'], 'site.zip', { type: 'application/zip' });
    const importedAoi = createImportedAoi(uploadFile);

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));
    component['drawnFile'].set(new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' }));
    component['hasDrawnFeature'].set(true);
    component['isDrawnAoiDirty'].set(true);
    aoiImportService.importFile.mockResolvedValue(importedAoi);

    await component['onUploadFilesSelected']([uploadFile]);

    expect(component['uploadedAoi']()).toEqual(importedAoi);
    expect(component['drawnFile']()).toBeNull();
    expect(component['hasDrawnFeature']()).toBe(false);
    expect(component['isDrawnAoiDirty']()).toBe(false);
    expect(emittedFiles.at(-1)).toEqual([uploadFile]);
  });

  it('emits a normalized geojson file when a kml AOI is imported', async () => {
    const emittedFiles: File[][] = [];
    const uploadFile = new File(['<kml></kml>'], 'site.kml', {
      type: 'application/vnd.google-earth.kml+xml',
    });
    const submissionFile = new File(['{}'], 'site.geojson', { type: 'application/geo+json' });

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));
    aoiImportService.importFile.mockResolvedValue(createImportedAoi(uploadFile, submissionFile));

    await component['onUploadFilesSelected']([uploadFile]);

    expect(emittedFiles.at(-1)).toEqual([submissionFile]);
  });

  it('emits a normalized geojson file when a kmz AOI is imported', async () => {
    const emittedFiles: File[][] = [];
    const uploadFile = new File(['kmz'], 'site.kmz', {
      type: 'application/vnd.google-earth.kmz',
    });
    const submissionFile = new File(['{}'], 'site.geojson', { type: 'application/geo+json' });

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));
    aoiImportService.importFile.mockResolvedValue(createImportedAoi(uploadFile, submissionFile));

    await component['onUploadFilesSelected']([uploadFile]);

    expect(emittedFiles.at(-1)).toEqual([submissionFile]);
  });

  it('clears the imported preview when drawing a new AOI', () => {
    const emittedFiles: File[][] = [];
    const uploadFile = new File(['zip'], 'site.zip', { type: 'application/zip' });

    fixture.detectChanges();
    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));
    component['uploadedAoi'].set(createImportedAoi(uploadFile));
    getFileInput().reset();
    getFileInput()['selectedFiles'].set([uploadFile]);
    fixture.detectChanges();

    component['startPolygonDrawing']();
    fixture.detectChanges();

    expect(component['uploadedAoi']()).toBeNull();
    expect(emittedFiles.at(-1)).toEqual([]);
    expect(getFileInputText()).toContain('No files chosen');
  });

  it('clears uploaded and drawn AOIs with the shared clear action and resets the file input label', () => {
    const emittedFiles: File[][] = [];
    const uploadFile = new File(['zip'], 'site.zip', { type: 'application/zip' });

    fixture.detectChanges();
    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));
    component['uploadedAoi'].set(createImportedAoi(uploadFile));
    component['drawnFile'].set(new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' }));
    component['hasDrawnFeature'].set(true);
    component['isDrawnAoiDirty'].set(true);
    getFileInput()['selectedFiles'].set([uploadFile]);
    fixture.detectChanges();

    component['clearActiveAoi']();
    fixture.detectChanges();

    expect(component['uploadedAoi']()).toBeNull();
    expect(component['drawnFile']()).toBeNull();
    expect(component['hasDrawnFeature']()).toBe(false);
    expect(component['isDrawnAoiDirty']()).toBe(false);
    expect(emittedFiles.at(-1)).toEqual([]);
    expect(getFileInputText()).toContain('No files chosen');
  });

  it('shows a validation message when an unsupported upload is selected', async () => {
    aoiImportService.importFile.mockRejectedValue(
      new Error('Only ZIP shapefile bundles, KML files, and KMZ files are supported.'),
    );

    await component['onUploadFilesSelected']([
      new File(['{}'], 'site.geojson', { type: 'application/geo+json' }),
    ]);

    expect(component['uploadErrorMessage']()).toBe(
      'Only ZIP shapefile bundles, KML files, and KMZ files are supported.',
    );
    expect(component['uploadedAoi']()).toBeNull();
  });

  it('shows the AOI size limit message when an uploaded AOI is too large', async () => {
    const emittedFiles: File[][] = [];

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));
    aoiImportService.importFile.mockRejectedValue(
      new Error('AOI is 12,345.67 acres. The Due Diligence tool supports AOIs up to 10,000 acres.'),
    );

    await component['onUploadFilesSelected']([
      new File(['zip'], 'site.zip', { type: 'application/zip' }),
    ]);

    expect(component['uploadErrorMessage']()).toBe(
      'AOI is 12,345.67 acres. The Due Diligence tool supports AOIs up to 10,000 acres.',
    );
    expect(component['uploadedAoi']()).toBeNull();
    expect(emittedFiles.at(-1)).toEqual([]);
  });

  it('disables saving and shows an error when the drawn AOI exceeds the size limit', () => {
    fixture.detectChanges();
    component['onDrawnFeatureChanged'](true);
    component['onDrawnValidationChanged']({
      acres: 12_345.67,
      exceedsLimit: true,
      message: 'AOI is 12,345.67 acres. The Due Diligence tool supports AOIs up to 10,000 acres.',
    });
    fixture.detectChanges();

    expect(component['isDrawnAoiTooLarge']()).toBe(true);
    expect(getButtonByText('Save AOI').disabled).toBe(true);
    expect(fixture.nativeElement.textContent).toContain(
      'AOI is 12,345.67 acres. The Due Diligence tool supports AOIs up to 10,000 acres.',
    );
  });

  it('clears the drawn AOI size validation when the drawn state is reset', () => {
    fixture.detectChanges();
    component['drawnAoiValidation'].set({
      acres: 12_345.67,
      exceedsLimit: true,
      message: 'AOI is 12,345.67 acres. The Due Diligence tool supports AOIs up to 10,000 acres.',
    });

    component['clearActiveAoi']();

    expect(component['drawnAoiValidation']()).toBeNull();
    expect(component['isDrawnAoiTooLarge']()).toBe(false);
  });

  it('clears a saved drawn AOI when a replacement upload fails', async () => {
    const emittedFiles: File[][] = [];
    const drawnFile = new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' });

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));
    component['drawnFile'].set(drawnFile);
    component['hasDrawnFeature'].set(true);
    aoiImportService.importFile.mockRejectedValue(new Error('Unable to preview the uploaded AOI.'));

    await component['onUploadFilesSelected']([
      new File(['bad'], 'site.zip', { type: 'application/zip' }),
    ]);

    expect(component['drawnFile']()).toBeNull();
    expect(component['hasDrawnFeature']()).toBe(false);
    expect(component['uploadErrorMessage']()).toBe('Unable to preview the uploaded AOI.');
    expect(emittedFiles.at(-1)).toEqual([]);
  });

  it('clears an imported AOI when a replacement upload fails', async () => {
    const emittedFiles: File[][] = [];
    const uploadFile = new File(['zip'], 'site.zip', { type: 'application/zip' });

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));
    component['uploadedAoi'].set(createImportedAoi(uploadFile));
    aoiImportService.importFile.mockRejectedValue(new Error('Unable to preview the uploaded AOI.'));

    await component['onUploadFilesSelected']([
      new File(['bad'], 'replacement.zip', { type: 'application/zip' }),
    ]);

    expect(component['uploadedAoi']()).toBeNull();
    expect(component['uploadErrorMessage']()).toBe('Unable to preview the uploaded AOI.');
    expect(emittedFiles.at(-1)).toEqual([]);
  });

  it('resets draw and upload state and emits an empty file list', () => {
    const emittedFiles: File[][] = [];
    const uploadFile = new File(['zip'], 'site.zip', { type: 'application/zip' });

    fixture.detectChanges();
    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));
    component['uploadedAoi'].set(createImportedAoi(uploadFile));
    component['drawnFile'].set(new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' }));
    component['hasDrawnFeature'].set(true);
    component['isDrawnAoiDirty'].set(true);
    getFileInput()['selectedFiles'].set([uploadFile]);
    fixture.detectChanges();

    component.reset();
    fixture.detectChanges();

    expect(component['uploadedAoi']()).toBeNull();
    expect(component['drawnFile']()).toBeNull();
    expect(component['hasDrawnFeature']()).toBe(false);
    expect(component['isDrawnAoiDirty']()).toBe(false);
    expect(emittedFiles.at(-1)).toEqual([]);
    expect(getFileInputText()).toContain('No files chosen');
  });

  function getFileInput(): FileInput {
    return fixture.debugElement.query(By.directive(FileInput)).componentInstance as FileInput;
  }

  function getFileInputText(): string {
    return fixture.nativeElement.querySelector('app-file-input')?.textContent ?? '';
  }

  function getButtonByText(text: string): HTMLButtonElement {
    const buttons = Array.from(
      fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>,
    );
    return buttons.find((button) => button.textContent?.includes(text)) as HTMLButtonElement;
  }
});

function createImportedAoi(
  sourceFile: File,
  submissionFile = sourceFile,
): DueDiligenceAoiImportResult {
  return {
    sourceFile,
    submissionFile,
    displayLabel: 'site',
    statusMessage: 'Preview ready for site.',
    features: [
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
    ],
    extent: [-1, -1, 1, 1],
  };
}
