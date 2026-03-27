import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { DueDiligenceReportRequestsService } from 'app/modules/dueDiligence/services/due-diligence-report-requests.service';
import { DueDiligenceServicesService } from 'app/modules/dueDiligence/services/due-diligence-services.service';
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

  beforeEach(async () => {
    const dueDiligenceServicesServiceSpy = {
      getAllServices: vi.fn(),
      getServiceById: vi.fn(),
    };

    const dueDiligenceReportRequestsServiceSpy = {
      create: vi.fn(),
      getAll: vi.fn(),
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
    fileService = TestBed.inject(FileService) as MockedObject<FileService>;

    dueDiligenceServicesService.getAllServices.mockReturnValue(of(mockServices));
    dueDiligenceServicesService.getServiceById.mockReturnValue(of(mockServices[0]));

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
    fixture.detectChanges();
    expect(dueDiligenceServicesService.getAllServices).toHaveBeenCalled();
    expect(component['services']().length).toBe(1);
  });

  it('shows an API-unreachable message when configuration loading fails with status 0', () => {
    dueDiligenceServicesService.getAllServices.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 0 })),
    );

    fixture.detectChanges();

    expect(component['errorMessage']()).toBe(
      'Failed to load Due Diligence configuration. The API may not be reachable.',
    );
  });

  it('toggles selected service', () => {
    fixture.detectChanges();
    component['toggleService'](1);
    expect(component['selectedServiceCount']()).toBe(0);
    component['toggleService'](1);
    expect(component['selectedServiceCount']()).toBe(1);
  });

  it('starts processing by uploading a drawn geojson file and creating request', () => {
    fixture.detectChanges();

    const infoCard = component['projectInfoCard']();
    expect(infoCard).toBeTruthy();

    infoCard!['form'].patchValue({
      projectName: 'Project',
      projectNumber: 'PN',
      companyName: 'Company',
      drawnBy: 'AI',
      mapScale: '0',
      includeReport: true,
    });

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
    expect(infoCard!['form'].getRawValue()).toEqual({
      projectName: '',
      projectNumber: '',
      companyName: 'Atwell',
      drawnBy: '',
      mapScale: '0',
      includeReport: true,
    });
  });

  it('includes service in payload if it has selected exhibits even if the service itself is not selected', () => {
    fixture.detectChanges();

    const infoCard = component['projectInfoCard']();
    infoCard!['form'].patchValue({
      projectName: 'Project',
      projectNumber: 'PN',
      companyName: 'Company',
      drawnBy: 'AI',
      mapScale: '0',
      includeReport: true,
    });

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
    fixture.detectChanges();

    const infoCard = component['projectInfoCard']();
    infoCard!['form'].patchValue({
      projectName: 'Project',
      projectNumber: 'PN',
      companyName: 'Company',
      drawnBy: 'AI',
      mapScale: '0',
      includeReport: true,
    });

    expect(component['canSubmit']()).toBe(false);

    component['aoiFiles'].set([new File(['{}'], 'aoi.geojson', { type: 'application/geo+json' })]);

    expect(component['canSubmit']()).toBe(true);
  });

  it('opens service options modal and loads details', () => {
    fixture.detectChanges();

    component['openServiceOptions'](1);

    expect(component['showServiceOptionsModal']()).toBe(true);
    expect(dueDiligenceServicesService.getServiceById).toHaveBeenCalledWith(1);
  });

  it('refreshes request history', () => {
    fixture.detectChanges();

    component['switchToHistory']();
    fixture.detectChanges();

    expect(dueDiligenceReportRequestsService.getAll).toHaveBeenCalledTimes(1);

    component['refreshHistory']();
    fixture.detectChanges();

    expect(dueDiligenceReportRequestsService.getAll).toHaveBeenCalledTimes(2);
  });
});
