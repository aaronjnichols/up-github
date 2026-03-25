import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ToastService } from 'app/components/toast/toast.service';
import { DueDiligenceAoiPreviewService } from 'app/modules/dueDiligence/services/due-diligence-aoi-preview.service';
import { DueDiligenceReportRequestsService } from 'app/modules/dueDiligence/services/due-diligence-report-requests.service';
import { DueDiligenceServicesService } from 'app/modules/dueDiligence/services/due-diligence-services.service';
import { FileService } from 'app/services/files/file-service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { DueDiligenceNewRequest } from './new-request';

describe('DueDiligenceNewRequest', () => {
  let fixture: ComponentFixture<DueDiligenceNewRequest>;
  let component: DueDiligenceNewRequest;
  let router: Router;
  let dueDiligenceAoiPreviewService: { preview: ReturnType<typeof vi.fn> };
  let dueDiligenceReportRequestsService: { create: ReturnType<typeof vi.fn> };
  let fileService: {
    getAttachment: ReturnType<typeof vi.fn>;
    uploadAttachment: ReturnType<typeof vi.fn>;
  };
  let toastService: {
    success: ReturnType<typeof vi.fn>;
    warning: ReturnType<typeof vi.fn>;
  };

  const services = [
    {
      id: 1,
      code: 'FEMA',
      name: 'Floodplain',
      description: 'Floodplain data',
      baseUrl: '',
      isActive: true,
      createdUtc: 0,
      createdBy: 'test',
      modifiedUtc: 0,
      modifiedBy: 'test',
      options: [
        {
          id: 10,
          serviceId: 1,
          typeCode: 'Boolean',
          code: 'INCLUDE_BUFFER',
          name: 'Include Buffer',
          defaultValue: 'false',
          isActive: true,
          createdUtc: 0,
          createdBy: 'test',
          modifiedUtc: 0,
          modifiedBy: 'test',
        },
      ],
      outputs: [
        {
          id: 20,
          serviceId: 1,
          code: 'FLOOD_EXHIBIT',
          name: 'Flood Exhibit',
          isActive: true,
          createdUtc: 0,
          createdBy: 'test',
          modifiedUtc: 0,
          modifiedBy: 'test',
          options: [
            {
              id: 30,
              serviceOutputId: 20,
              typeCode: 'Text',
              code: 'TITLE',
              name: 'Title',
              defaultValue: 'Flood Exhibit',
              isActive: true,
              createdUtc: 0,
              createdBy: 'test',
              modifiedUtc: 0,
              modifiedBy: 'test',
            },
          ],
        },
      ],
    },
  ];

  beforeEach(async () => {
    dueDiligenceReportRequestsService = {
      create: vi.fn().mockReturnValue(
        of({
          id: 55,
          files: [],
          projectName: 'Project',
          projectNumber: 'PN-1',
          companyName: 'Atwell',
          drawnBy: 'JD',
          logoUrl: '',
          mapScale: 24000,
          includeReport: true,
          createdUtc: 0,
          createdBy: 'test',
          modifiedUtc: 0,
          modifiedBy: 'test',
          status: 'PENDING',
          outputs: [],
        }),
      ),
    };
    fileService = {
      getAttachment: vi.fn().mockReturnValue(
        of({
          id: 9,
          uniqueId: 'file-9',
          fileName: 'uploaded-aoi.geojson',
          contentType: 'application/geo+json',
          azureUri: 'https://example.test/uploaded-aoi.geojson',
        }),
      ),
      uploadAttachment: vi.fn().mockReturnValue(
        of({
          id: 9,
          uniqueId: 'file-9',
          fileName: 'drawn-aoi.geojson',
          contentType: 'application/geo+json',
          azureUri: 'https://example.test/drawn-aoi.geojson',
        }),
      ),
    };
    toastService = {
      success: vi.fn(),
      warning: vi.fn(),
    };
    dueDiligenceAoiPreviewService = {
      preview: vi.fn().mockReturnValue(
        of({
          geometry: { type: 'FeatureCollection', features: [] },
          bounds: { west: 0, south: 0, east: 1, north: 1 },
          warnings: [],
          metadata: {
            sourceMode: 'upload',
            geometryType: 'Polygon',
            featureCount: 1,
            wasPolygonized: false,
          },
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [DueDiligenceNewRequest],
      providers: [
        provideRouter([]),
        provideZonelessChangeDetection(),
        {
          provide: DueDiligenceAoiPreviewService,
          useValue: dueDiligenceAoiPreviewService,
        },
        {
          provide: DueDiligenceReportRequestsService,
          useValue: dueDiligenceReportRequestsService,
        },
        {
          provide: DueDiligenceServicesService,
          useValue: {
            getAllServices: vi.fn().mockReturnValue(of(services)),
          },
        },
        {
          provide: FileService,
          useValue: fileService,
        },
        {
          provide: ToastService,
          useValue: toastService,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(DueDiligenceNewRequest);
    component = fixture.componentInstance;
    router = TestBed.inject(Router);
  });

  it('loads active services without preselecting datasets or exhibits', async () => {
    await component['loadServices']();

    expect(component['services']().length).toBe(1);
    expect(component['selectedServiceIds']().size).toBe(0);
    expect(component['selectedOutputIds']().size).toBe(0);
    expect(component['expandedServiceIds']().has(1)).toBe(true);
  });

  it('queues a drawn AOI request and uploads the drawn geometry before create', async () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const sessionStorageSpy = vi.spyOn(Storage.prototype, 'setItem');

    component['services'].set(services);
    component['selectedServiceIds'].set(new Set([1]));
    component['selectedOutputIds'].set(new Set([20]));
    component['serviceOptionValues'].set({ 10: 'true' });
    component['outputOptionValues'].set({ 30: 'Custom Title' });
    component['activeAoiMode'].set('draw');
    component['drawDraft'].set({
      mode: 'draw',
      drawnGeoJson: {
        type: 'FeatureCollection',
        features: [],
      },
    });
    component['drawPreview'].set({
      geometry: { type: 'FeatureCollection', features: [] },
      bounds: { west: 0, south: 0, east: 1, north: 1 },
      warnings: [],
      metadata: {
        sourceMode: 'draw',
        geometryType: 'Polygon',
        featureCount: 1,
        wasPolygonized: false,
      },
    });
    component['form'].patchValue({
      projectName: 'Project',
      projectNumber: 'PN-1',
      companyName: 'Atwell',
      drawnBy: 'JD',
      mapScale: 24000,
      includeReport: true,
    });

    await component['queueAnalysis']();

    expect(fileService.uploadAttachment).toHaveBeenCalledTimes(1);
    expect(dueDiligenceReportRequestsService.create).toHaveBeenCalledWith(
      expect.objectContaining({
        projectName: 'Project',
        services: [
          expect.objectContaining({
            serviceId: 1,
            options: { INCLUDE_BUFFER: true },
            selectedOutputs: [
              {
                code: 'FLOOD_EXHIBIT',
                options: { TITLE: 'Custom Title' },
              },
            ],
          }),
        ],
      }),
    );
    expect(toastService.success).toHaveBeenCalled();
    expect(sessionStorageSpy).toHaveBeenCalledWith(
      'due-diligence:processing-preview:55',
      expect.any(String),
    );
    expect(navigateSpy).toHaveBeenCalledWith(['/due-diligence/requests', 55], {
      state: {
        dueDiligenceAoiPreview: {
          requestId: 55,
          preview: expect.objectContaining({
            metadata: expect.objectContaining({
              sourceMode: 'draw',
            }),
          }),
        },
      },
    });
  });

  it('stops preview loading immediately when an uploaded AOI is cleared', async () => {
    component['isPreviewing'].set(true);

    await component['clearUploadDraft']();

    expect(component['isPreviewing']()).toBe(false);
    expect(component['uploadPreview']()).toBeNull();
  });

  it('renders the clearer empty-start guidance and queue blockers', async () => {
    component.ngOnInit();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Upload a boundary file');
    expect(fixture.nativeElement.textContent).toContain('What is still missing');
    expect(component['queueBlockingReasons']()).toContain('Choose at least one dataset');
  });

  it('blocks queueing when a selected dataset has no deliverables selected', async () => {
    component['services'].set(services);
    component['selectedServiceIds'].set(new Set([1]));
    component['selectedOutputIds'].set(new Set());
    component['activeAoiMode'].set('draw');
    component['drawDraft'].set({
      mode: 'draw',
      drawnGeoJson: {
        type: 'FeatureCollection',
        features: [],
      },
    });
    component['drawPreview'].set({
      geometry: { type: 'FeatureCollection', features: [] },
      bounds: { west: 0, south: 0, east: 1, north: 1 },
      warnings: [],
      metadata: {
        sourceMode: 'draw',
        geometryType: 'Polygon',
        featureCount: 1,
        wasPolygonized: false,
      },
    });
    component['form'].patchValue({
      projectName: 'Project',
      projectNumber: 'PN-1',
      companyName: 'Atwell',
      drawnBy: 'JD',
      mapScale: 24000,
      includeReport: true,
    });

    expect(component['queueBlockingReasons']()).toContain('Choose at least one deliverable');
    expect(component['canSubmit']()).toBe(false);
  });

  it('passes the uploaded attachment unique id to the preview endpoint', async () => {
    const file = new File(['{}'], 'site.geojson', { type: 'application/geo+json' });
    fileService.uploadAttachment.mockReturnValue(
      of({
        id: 9,
        uniqueId: 'preview-token',
        fileName: 'site.geojson',
        contentType: 'application/geo+json',
        azureUri: 'https://example.test/site.geojson',
      }),
    );

    await component['onUploadFilesSelected']([file]);

    expect(dueDiligenceAoiPreviewService.preview).toHaveBeenCalledWith({
      uploadedFileAttachmentId: 9,
      uploadedAttachmentUniqueId: 'preview-token',
      uploadedFileName: 'site.geojson',
    });
  });
});
