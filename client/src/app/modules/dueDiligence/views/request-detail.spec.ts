import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { DueDiligenceViewerService } from 'app/modules/dueDiligence/services/due-diligence-viewer.service';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { DueDiligenceRequestDetail } from './request-detail';

describe('DueDiligenceRequestDetail', () => {
  let fixture: ComponentFixture<DueDiligenceRequestDetail>;
  let component: DueDiligenceRequestDetail;
  let dueDiligenceViewerService: {
    chat: ReturnType<typeof vi.fn>;
    getViewer: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    window.sessionStorage.clear();
    dueDiligenceViewerService = {
      chat: vi.fn().mockReturnValue(
        of({
          latestUserMessage: 'What percent is floodplain?',
          recentConversation: [],
          answer: 'About 12% of the site is in the mapped floodplain.',
          usedSections: ['fema'],
        }),
      ),
      getViewer: vi.fn().mockReturnValue(
        of({
          request: {
            id: 42,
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
            status: 'PROCESSING',
            outputs: [],
          },
          requestStatus: 'PROCESSING',
          analysisResults: {
            fema: {
              percent_in_floodplain: 12,
            },
          },
          layerCatalog: [
            {
              id: 'aoi',
              name: 'Area of Interest',
              group: 'AOI',
              geometryType: 'Polygon',
              sourceUrl: '/viewer/aoi.geojson',
              visibleByDefault: true,
              zIndex: 1000,
              legendItems: [],
            },
            {
              id: 'fema_flood_zones',
              name: 'Flood Zones',
              group: 'Results',
              geometryType: 'Polygon',
              sourceUrl: '/viewer/fema.geojson',
              visibleByDefault: false,
              zIndex: 400,
              legendItems: [],
            },
          ],
          artifactDownloads: [],
          chatEnabled: true,
          warnings: [],
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [DueDiligenceRequestDetail],
      providers: [
        provideRouter([]),
        provideZonelessChangeDetection(),
        {
          provide: ActivatedRoute,
          useValue: {
            paramMap: of(convertToParamMap({ id: '42' })),
          },
        },
        {
          provide: DueDiligenceViewerService,
          useValue: dueDiligenceViewerService,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(DueDiligenceRequestDetail);
    component = fixture.componentInstance;
  });

  it('loads the viewer payload and initializes the visible layer set from defaults', async () => {
    component.ngOnInit();
    await Promise.resolve();

    expect(dueDiligenceViewerService.getViewer).toHaveBeenCalledWith(42);
    expect(component['visibleLayerIds']().has('aoi')).toBe(true);
    expect(component['visibleLayerIds']().has('fema_flood_zones')).toBe(false);
  });

  it('keeps user-hidden default layers hidden when the viewer refreshes', async () => {
    component.ngOnInit();
    await Promise.resolve();

    component['toggleLayer']('aoi');
    expect(component['visibleLayerIds']().has('aoi')).toBe(false);

    await component['loadViewer'](false);

    expect(component['visibleLayerIds']().has('aoi')).toBe(false);
  });

  it('hydrates the processing AOI preview from session storage before viewer layers exist', async () => {
    dueDiligenceViewerService.getViewer.mockReturnValue(
      of({
        request: {
          id: 42,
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
          status: 'PROCESSING',
          outputs: [],
        },
        requestStatus: 'PROCESSING',
        analysisResults: null,
        layerCatalog: [],
        artifactDownloads: [],
        chatEnabled: false,
        warnings: [],
      }),
    );
    window.sessionStorage.setItem(
      'due-diligence:processing-preview:42',
      JSON.stringify({
        geometry: { type: 'Polygon', coordinates: [] },
        bounds: { west: -112.1, south: 33.3, east: -111.9, north: 33.4 },
        warnings: [],
        metadata: {
          sourceMode: 'draw',
          geometryType: 'Polygon',
          featureCount: 1,
          wasPolygonized: false,
        },
      }),
    );

    component.ngOnInit();
    await Promise.resolve();

    expect(component['fallbackPreview']()).toEqual(
      expect.objectContaining({
        metadata: expect.objectContaining({
          sourceMode: 'draw',
        }),
      }),
    );
  });

  it('sends chat messages using the viewer chat endpoint and appends the grounded answer', async () => {
    component['requestId'].set(42);
    component['viewer'].set({
      request: {
        id: 42,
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
        status: 'COMPLETED',
        outputs: [],
      },
      requestStatus: 'COMPLETED',
      analysisResults: {},
      layerCatalog: [],
      artifactDownloads: [],
      chatEnabled: true,
      warnings: [],
    });
    component['chatDraft'].set('What percent is floodplain?');

    await component['sendChat']();

    expect(dueDiligenceViewerService.chat).toHaveBeenCalledWith(42, {
      latestUserMessage: 'What percent is floodplain?',
      recentConversation: [],
    });
    expect(component['chatMessages']()).toEqual([
      {
        role: 'user',
        message: 'What percent is floodplain?',
      },
      {
        role: 'assistant',
        message: 'About 12% of the site is in the mapped floodplain.',
        usedSections: ['fema'],
      },
    ]);
  });

  it('renders user-friendly processing and chat guidance copy', async () => {
    dueDiligenceViewerService.getViewer.mockReturnValue(
      of({
        request: {
          id: 42,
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
          status: 'PROCESSING',
          outputs: [],
        },
        requestStatus: 'PROCESSING',
        analysisResults: null,
        layerCatalog: [],
        artifactDownloads: [],
        chatEnabled: false,
        warnings: [],
      }),
    );

    component.ngOnInit();
    await fixture.whenStable();
    fixture.detectChanges();

    const textContent = fixture.nativeElement.textContent as string;
    expect(textContent).toContain('Ask the analyst');
    expect(textContent).toContain('Ask questions about the completed analysis');
    expect(textContent).toContain('Chat will unlock automatically after the analysis finishes.');
    expect(textContent).toContain('Spatial layers will appear here as soon as processing finishes.');
  });
});
