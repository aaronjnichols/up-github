import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DueDiligenceAoiCard } from 'app/modules/dueDiligence/components/due-diligence-aoi-card';

describe('DueDiligenceAoiCard', () => {
  let component: DueDiligenceAoiCard;
  let fixture: ComponentFixture<DueDiligenceAoiCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DueDiligenceAoiCard],
    }).compileComponents();

    fixture = TestBed.createComponent(DueDiligenceAoiCard);
    component = fixture.componentInstance;
  });

  it('defaults to draw mode', () => {
    expect(component['sourceMode']()).toBe('draw');
  });

  it('emits a drawn geojson file when the AOI is saved', () => {
    const emittedFiles: File[][] = [];
    const aoiFile = new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' });

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));

    component['onDrawnFeatureChanged'](true);
    component['onDrawnAoiSaved'](aoiFile);

    expect(component['drawnFile']()).toBe(aoiFile);
    expect(component['isDrawnAoiDirty']()).toBe(false);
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

  it('emits uploaded files immediately in upload mode', () => {
    const emittedFiles: File[][] = [];
    const uploadFile = new File(['zip'], 'site.zip', { type: 'application/zip' });

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));

    component['requestSourceChange']('upload');
    component['onUploadFilesSelected']([uploadFile]);

    expect(component['sourceMode']()).toBe('upload');
    expect(component['uploadFiles']()).toEqual([uploadFile]);
    expect(emittedFiles.at(-1)).toEqual([uploadFile]);
  });

  it('opens the replacement modal when switching sources with an active AOI', () => {
    const uploadFile = new File(['zip'], 'site.zip', { type: 'application/zip' });

    component['requestSourceChange']('upload');
    component['onUploadFilesSelected']([uploadFile]);
    component['requestSourceChange']('draw');

    expect(component['showReplaceSourceModal']()).toBe(true);
    expect(component['pendingSourceMode']()).toBe('draw');
  });

  it('resets draw and upload state and emits an empty file list', () => {
    const emittedFiles: File[][] = [];
    const uploadFile = new File(['zip'], 'site.zip', { type: 'application/zip' });

    component.aoiFilesSelected.subscribe((files) => emittedFiles.push(files));

    component['requestSourceChange']('upload');
    component['onUploadFilesSelected']([uploadFile]);
    component['drawnFile'].set(new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' }));
    component['hasDrawnFeature'].set(true);
    component['isDrawnAoiDirty'].set(true);

    component.reset();

    expect(component['sourceMode']()).toBe('draw');
    expect(component['uploadFiles']()).toEqual([]);
    expect(component['drawnFile']()).toBeNull();
    expect(component['hasDrawnFeature']()).toBe(false);
    expect(component['isDrawnAoiDirty']()).toBe(false);
    expect(emittedFiles.at(-1)).toEqual([]);
  });
});
