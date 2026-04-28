import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { DueDiligenceReportPromptProfilesService } from 'app/modules/dueDiligence/services/due-diligence-report-prompt-profiles.service';
import { DueDiligenceReportRequestsService } from 'app/modules/dueDiligence/services/due-diligence-report-requests.service';
import { DueDiligenceServicesService } from 'app/modules/dueDiligence/services/due-diligence-services.service';
import { DueDiligenceReportPromptProfileSummaryViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-report-prompt-profile';
import { DueDiligenceServiceViewModel } from 'app/modules/dueDiligence/viewmodels/due-diligence-service';
import { DueDiligenceIndex } from 'app/modules/dueDiligence/views/index';
import { FileService } from 'app/services/files/file-service';
import { of, throwError } from 'rxjs';
import type { MockedObject } from 'vitest';

describe('DueDiligenceIndex', () => {
  let component: DueDiligenceIndex;
  let fixture: ComponentFixture<DueDiligenceIndex>;
  let dueDiligenceServicesService: MockedObject<DueDiligenceServicesService>;
  let dueDiligenceReportRequestsService: MockedObject<DueDiligenceReportRequestsService>;
  let dueDiligenceReportPromptProfilesService: MockedObject<DueDiligenceReportPromptProfilesService>;
  let fileService: MockedObject<FileService>;

  const mockServices: DueDiligenceServiceViewModel[] = [
    {
      id: 1,
      code: 'SVC1',
      name: 'Service 1',
      description: 'desc',
      baseUrl: 'http://svc1',
      isActive: true,
      createdUtc: 0,
      createdBy: 'test',
      modifiedUtc: 0,
      modifiedBy: 'test',
      options: [
        {
          id: 10,
          serviceId: 1,
          typeCode: 'Text',
          code: 'OPT1',
          name: 'Option 1',
          defaultValue: 'abc',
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
          code: 'OUT1',
          name: 'Output 1',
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
              code: 'OOPT1',
              name: 'Output Option 1',
              defaultValue: 'xyz',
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
  const mockPromptProfiles: DueDiligenceReportPromptProfileSummaryViewModel[] = [
    {
      id: 1,
      code: 'DEFAULT',
      name: 'Default Due Diligence',
      description: 'Default profile',
      isActive: true,
      hasRequiredPrompts: true,
    },
  ];

  beforeEach(async () => {
    const dueDiligenceServicesServiceSpy = {
      getAllServices: vi.fn(),
      getServiceById: vi.fn(),
    };

    const dueDiligenceReportRequestsServiceSpy = {
      create: vi.fn(),
      getAll: vi.fn(),
    };

    const dueDiligenceReportPromptProfilesServiceSpy = {
      getActiveProfiles: vi.fn(),
    };

    const fileServiceSpy = {
      uploadAttachment: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [DueDiligenceIndex],
      providers: [
        { provide: DueDiligenceServicesService, useValue: dueDiligenceServicesServiceSpy },
        {
          provide: DueDiligenceReportRequestsService,
          useValue: dueDiligenceReportRequestsServiceSpy,
        },
        {
          provide: DueDiligenceReportPromptProfilesService,
          useValue: dueDiligenceReportPromptProfilesServiceSpy,
        },
        { provide: FileService, useValue: fileServiceSpy },
        provideRouter([]),
      ],
    }).compileComponents();

    dueDiligenceServicesService = TestBed.inject(
      DueDiligenceServicesService,
    ) as MockedObject<DueDiligenceServicesService>;
    dueDiligenceReportRequestsService = TestBed.inject(
      DueDiligenceReportRequestsService,
    ) as MockedObject<DueDiligenceReportRequestsService>;
    dueDiligenceReportPromptProfilesService = TestBed.inject(
      DueDiligenceReportPromptProfilesService,
    ) as MockedObject<DueDiligenceReportPromptProfilesService>;
    fileService = TestBed.inject(FileService) as MockedObject<FileService>;

    dueDiligenceServicesService.getAllServices.mockReturnValue(of(mockServices));
    dueDiligenceServicesService.getServiceById.mockReturnValue(of(mockServices[0]));
    dueDiligenceReportPromptProfilesService.getActiveProfiles.mockReturnValue(
      of(mockPromptProfiles),
    );

    fileService.uploadAttachment.mockReturnValue(
      of({ id: 1, uniqueId: 'u', fileName: 'f', contentType: 't', azureUri: 'https://file' }),
    );

    dueDiligenceReportRequestsService.create.mockReturnValue(
      of({
        id: 123,
        projectName: 'Project',
        projectNumber: 'PN',
        companyName: 'Company',
        drawnBy: 'AI',
        logoUrl: 'https://file',
        mapScale: 0,
        includeReport: true,
        promptProfileId: 1,
        promptProfileCode: 'DEFAULT',
        promptProfileName: 'Default Due Diligence',
        createdUtc: 0,
        createdBy: 'test',
        modifiedUtc: 0,
        modifiedBy: 'test',
        status: 'PENDING',
        files: [],
      }),
    );
    dueDiligenceReportRequestsService.getAll.mockReturnValue(of([]));

    fixture = TestBed.createComponent(DueDiligenceIndex);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('loads services on init', () => {
    component.ngOnInit();
    expect(dueDiligenceServicesService.getAllServices).toHaveBeenCalled();
    expect(component['services']().length).toBe(1);
  });

  it('renders downloads and exhibits together in the request builder', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('app-due-diligence-service-list-card')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('app-due-diligence-output-list-card')).toBeTruthy();
    expect(fixture.nativeElement.textContent).toContain('Submission Requirements');
    expect(fixture.nativeElement.textContent).toContain(
      'These inputs are required before processing can begin.',
    );
  });

  it('shows an API-unreachable message when configuration loading fails with status 0', () => {
    dueDiligenceServicesService.getAllServices.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 0 })),
    );

    component.ngOnInit();

    expect(component['errorMessage']()).toBe(
      'Failed to load Due Diligence configuration. The API may not be reachable.',
    );
  });

  it('toggles selected service', () => {
    component.ngOnInit();
    component['toggleService'](1);
    expect(component['selectedServiceCount']()).toBe(0);
    component['toggleService'](1);
    expect(component['selectedServiceCount']()).toBe(1);
  });

  it('starts processing by uploading a drawn geojson file and creating request', () => {
    component.ngOnInit();
    const reset = vi.fn();
    mockProjectInfoCard(component, reset);
    mockAoiCard(component);

    const aoiFile = new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' });
    component['aoiFiles'].set([aoiFile]);

    component['startProcessing']();

    expect(fileService.uploadAttachment).toHaveBeenCalledTimes(1);
    expect(fileService.uploadAttachment).toHaveBeenCalledWith(aoiFile, 'duediligence');
    expect(dueDiligenceReportRequestsService.create).toHaveBeenCalledTimes(1);
    expect(dueDiligenceReportRequestsService.getAll).toHaveBeenCalledTimes(1);
    expect(component['createdRequestId']()).toBe(123);
    expect(component['showSuccessModal']()).toBe(true);
    expect(component['activeTab']()).toBe('history');
    expect(component['aoiFiles']()).toEqual([]);
    expect(reset).toHaveBeenCalledTimes(1);
  });

  it('starts processing by uploading a zipped shapefile bundle unchanged', () => {
    component.ngOnInit();
    mockProjectInfoCard(component);
    mockAoiCard(component);

    const aoiFile = new File(['zip'], 'site.zip', { type: 'application/zip' });
    component['aoiFiles'].set([aoiFile]);

    component['startProcessing']();

    expect(fileService.uploadAttachment).toHaveBeenCalledWith(aoiFile, 'duediligence');
    expect(dueDiligenceReportRequestsService.create).toHaveBeenCalled();
  });

  it('starts processing by uploading a normalized geojson file from an imported kml', () => {
    component.ngOnInit();
    mockProjectInfoCard(component);
    mockAoiCard(component);

    const aoiFile = new File(['{}'], 'site.geojson', { type: 'application/geo+json' });
    component['aoiFiles'].set([aoiFile]);

    component['startProcessing']();

    expect(fileService.uploadAttachment).toHaveBeenCalledWith(aoiFile, 'duediligence');
    expect(dueDiligenceReportRequestsService.create).toHaveBeenCalled();
  });

  it('includes service in payload if it has selected exhibits even if the service itself is not selected', () => {
    component.ngOnInit();
    mockProjectInfoCard(component);
    mockAoiCard(component);

    component['aoiFiles'].set([new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' })]);

    component['selectedServiceIds'].set(new Set());
    component['selectedOutputIds'].set(new Set([20]));

    component['startProcessing']();

    expect(dueDiligenceReportRequestsService.create).toHaveBeenCalledWith(
      expect.objectContaining({
        services: expect.arrayContaining([
          expect.objectContaining({
            serviceId: 1,
            selectedOutputs: expect.arrayContaining([
              expect.objectContaining({
                code: 'OUT1',
              }),
            ]),
          }),
        ]),
      }),
    );
  });

  it('can submit with a saved drawn geojson AOI file', () => {
    component.ngOnInit();
    mockProjectInfoCard(component);

    expect(component['canSubmit']()).toBe(false);

    component['aoiFiles'].set([new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' })]);

    expect(component['canSubmit']()).toBe(true);
  });

  it('tracks request readiness details for the desktop request builder', () => {
    component.ngOnInit();
    mockProjectInfoCard(component);

    expect(component['hasSelectedAoi']()).toBe(false);
    expect(component['isProjectInfoReady']()).toBe(true);
    expect(component['hasSelectedItems']()).toBe(true);

    component['aoiFiles'].set([new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' })]);

    expect(component['hasSelectedAoi']()).toBe(true);
  });

  it('opens service options modal and loads details', () => {
    component.ngOnInit();

    component['openServiceOptions'](1);

    expect(component['showServiceOptionsModal']()).toBe(true);
    expect(dueDiligenceServicesService.getServiceById).toHaveBeenCalledWith(1);
  });

  it('refreshes request history', () => {
    component['switchToHistory']();

    expect(dueDiligenceReportRequestsService.getAll).toHaveBeenCalledTimes(1);

    component['refreshHistory']();

    expect(dueDiligenceReportRequestsService.getAll).toHaveBeenCalledTimes(2);
  });
});

function mockProjectInfoCard(component: DueDiligenceIndex, reset = vi.fn()) {
  Object.defineProperty(component, 'projectInfoCard', {
    value: () => ({
      valid: () => true,
      reset,
      value: () => ({
        projectName: 'Project',
        projectNumber: 'PN',
        companyName: 'Company',
        drawnBy: 'AI',
        mapScale: '0',
        includeReport: true,
        promptProfileId: 1,
      }),
    }),
  });
}

function mockAoiCard(component: DueDiligenceIndex) {
  Object.defineProperty(component, 'aoiCard', {
    value: () => ({
      reset: vi.fn(),
    }),
  });
}
