import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { PdfViewer } from 'app/components/pdf-viewer/pdf-viewer';
import { ToastService } from 'app/components/toast/toast.service';
import { BehaviorSubject, of } from 'rxjs';
import { vi } from 'vitest';
import { TitleResearchReviewHeader } from '../components/title-research-review-header';
import { TitleResearchReviewRecordList } from '../components/title-research-review-record-list';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import {
  TitleResearchFileReviewViewModel,
  TitleResearchRequestViewModel,
} from '../viewmodels/title-research-request';
import { TitleResearchReview } from './review';

describe('TitleResearchReview', () => {
  let fixture: ComponentFixture<TitleResearchReview>;
  let component: TitleResearchReview;
  let loadDocumentSpy: { mockRestore: () => void };
  let router: Router;
  let titleResearchRequestsService: {
    completeFileReview: ReturnType<typeof vi.fn>;
    getById: ReturnType<typeof vi.fn>;
    getFileReview: ReturnType<typeof vi.fn>;
    saveFileReview: ReturnType<typeof vi.fn>;
  };

  const requestDetailResponse: TitleResearchRequestViewModel = {
    id: 7,
    name: 'Request 7',
    status: 'IN_PROGRESS',
    runbookUrl: null,
    createdBy: 'owner',
    createdUtc: 1,
    modifiedBy: 'owner',
    modifiedUtc: 1,
    requestSets: [
      {
        id: 8,
        name: 'Parcel A',
        status: 'COMPLETED',
        outputUrl: null,
        createdBy: 'owner',
        createdUtc: 1,
        modifiedBy: 'owner',
        modifiedUtc: 1,
        reviewStatus: 'IN_PROGRESS',
        reviewedFileCount: 0,
        reviewableFileCount: 2,
        files: [
          {
            id: 9,
            requestSetId: 8,
            fileName: 'alpha.pdf',
            fileType: 'application/pdf',
            fileSize: 100,
            status: 'COMPLETED',
            createdBy: 'owner',
            createdUtc: 1,
            modifiedBy: 'owner',
            modifiedUtc: 1,
            downloadUrl: '/titleresearch/requests/7/files/9/download',
            reviewStatus: 'PENDING',
            reviewedUtc: null,
            reviewedBy: null,
            hasCorrections: false,
            canReview: true,
          },
          {
            id: 10,
            requestSetId: 8,
            fileName: 'beta.pdf',
            fileType: 'application/pdf',
            fileSize: 100,
            status: 'COMPLETED',
            createdBy: 'owner',
            createdUtc: 1,
            modifiedBy: 'owner',
            modifiedUtc: 1,
            downloadUrl: '/titleresearch/requests/7/files/10/download',
            reviewStatus: 'PENDING',
            reviewedUtc: null,
            reviewedBy: null,
            hasCorrections: false,
            canReview: true,
          },
        ],
      },
    ],
  };

  const routeParams = new BehaviorSubject(
    convertToParamMap({
      fileId: '9',
      requestId: '7',
      requestSetId: '8',
    }),
  );

  const reviewResponse: TitleResearchFileReviewViewModel = {
    requestId: 7,
    requestSetId: 8,
    requestSet: {
      id: 8,
      name: 'Parcel A',
      status: 'COMPLETED',
      outputUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      reviewStatus: 'IN_PROGRESS',
      reviewedFileCount: 0,
      reviewableFileCount: 2,
      files: [],
    },
    file: {
      id: 9,
      requestSetId: 8,
      fileName: 'alpha.pdf',
      fileType: 'application/pdf',
      fileSize: 100,
      status: 'COMPLETED',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      downloadUrl: '/titleresearch/requests/7/files/9/download',
      reviewStatus: 'PENDING',
      reviewedUtc: null,
      reviewedBy: null,
      hasCorrections: false,
      canReview: true,
    },
    originalExtraction: null,
    correctedExtraction: null,
    effectiveExtraction: {
      schema_version: '1.0',
      parcel_id: 'parcel-1',
      records: [
        {
          instrument: 'Instrument A',
          book: '123',
          field_bboxes: {
            instrument: {
              page: 2,
              x: 0.2,
              y: 0.3,
              width: 0.2,
              height: 0.1,
              x1: 0.21,
              y1: 0.29,
              x2: 0.42,
              y2: 0.4,
            },
          },
        },
        {
          instrument: 'Instrument B',
          comments: 'Needs review',
          field_bboxes: {},
        },
      ],
    },
  };

  beforeEach(async () => {
    loadDocumentSpy = vi
      .spyOn(
        PdfViewer.prototype as unknown as {
          loadDocument: (url: string) => Promise<void>;
        },
        'loadDocument',
      )
      .mockResolvedValue(undefined);

    titleResearchRequestsService = {
      completeFileReview: vi.fn().mockReturnValue(of({})),
      getById: vi.fn().mockReturnValue(of(requestDetailResponse)),
      getFileReview: vi.fn().mockReturnValue(of(reviewResponse)),
      saveFileReview: vi.fn().mockImplementation((_requestId, _requestSetId, _fileId, request) =>
        of({
          ...reviewResponse,
          correctedExtraction: request.correctedExtraction,
          effectiveExtraction: request.correctedExtraction,
          file: {
            ...reviewResponse.file,
            hasCorrections: true,
            reviewStatus: 'IN_PROGRESS',
          },
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [TitleResearchReview],
      providers: [
        provideRouter([]),
        provideZonelessChangeDetection(),
        {
          provide: ActivatedRoute,
          useValue: {
            paramMap: routeParams.asObservable(),
          },
        },
        {
          provide: TitleResearchRequestsService,
          useValue: titleResearchRequestsService,
        },
        {
          provide: ToastService,
          useValue: {
            error: vi.fn(),
            success: vi.fn(),
            warning: vi.fn(),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchReview);
    component = fixture.componentInstance;
    router = TestBed.inject(Router);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  afterEach(() => {
    loadDocumentSpy.mockRestore();
  });

  it('should render the extracted review header and record list components', () => {
    expect(fixture.debugElement.query(By.directive(TitleResearchReviewHeader))).not.toBeNull();
    expect(fixture.debugElement.query(By.directive(TitleResearchReviewRecordList))).not.toBeNull();
    expect(component['recordsArray'].length).toBe(2);
  });

  it('should update the viewer page and overlay when a field is selected', () => {
    component['selectField'](0, 'instrument');
    fixture.detectChanges();

    const pdfViewer = fixture.debugElement.query(By.directive(PdfViewer))
      .componentInstance as PdfViewer;

    expect(component['viewerPage']()).toBe(2);
    expect(pdfViewer.pageNumber()).toBe(2);
  });

  it('should show the selected page without an overlay when the bounding box is invalid', () => {
    component['recordBoundingBoxes'].set([
      {
        document_date: {
          page: 1,
          x: 0.2,
          y: 1.3,
          width: 0.2,
          height: 0.1,
        },
      },
      {},
    ]);

    component['selectField'](0, 'document_date');
    fixture.detectChanges();

    const pdfViewer = fixture.debugElement.query(By.directive(PdfViewer))
      .componentInstance as PdfViewer;

    expect(component['viewerPage']()).toBe(1);
    expect(pdfViewer.pageNumber()).toBe(1);
    expect(component['selectedBoundingBox']()).toBeNull();
    expect(pdfViewer.bbox()).toBeNull();
  });

  it('should display record dates as M/D/YYYY and normalize them to ISO when saving', () => {
    component['applyReview']({
      ...reviewResponse,
      effectiveExtraction: {
        ...reviewResponse.effectiveExtraction,
        records: [
          {
            ...reviewResponse.effectiveExtraction.records[0],
            document_date: '2026-03-18',
            filing_date: '03/20/2026',
          },
          ...reviewResponse.effectiveExtraction.records.slice(1),
        ],
      },
    });
    fixture.detectChanges();

    expect(component['recordsArray'].at(0).controls.document_date.value).toBe('3/18/2026');
    expect(component['recordsArray'].at(0).controls.filing_date.value).toBe('3/20/2026');

    component['recordsArray'].at(0).controls.document_date.setValue('4/2/2026');
    component['recordsArray'].at(0).controls.filing_date.setValue('04/05/2026');

    component['save']();

    expect(titleResearchRequestsService.saveFileReview).toHaveBeenCalledWith(7, 8, 9, {
      correctedExtraction: {
        schema_version: '1.0',
        parcel_id: 'parcel-1',
        records: [
          {
            instrument: 'Instrument A',
            book: '123',
            page: null,
            reception: null,
            document_date: '2026-04-02',
            filing_date: '2026-04-05',
            grantor: null,
            grantee: null,
            legal_description: null,
            comments: null,
            field_bboxes: {
              instrument: {
                page: 2,
                x: 0.2,
                y: 0.3,
                width: 0.2,
                height: 0.1,
                x1: 0.21,
                y1: 0.29,
                x2: 0.42,
                y2: 0.4,
              },
            },
          },
          {
            instrument: 'Instrument B',
            book: null,
            page: null,
            reception: null,
            document_date: null,
            filing_date: null,
            grantor: null,
            grantee: null,
            legal_description: null,
            comments: 'Needs review',
            field_bboxes: {},
          },
        ],
      },
    });
  });

  it('should clamp invalid bounding box values before saving the corrected payload', () => {
    component['recordBoundingBoxes'].set([
      {
        document_date: {
          page: 1,
          x: 0.2,
          y: 1.3,
          width: 0.2,
          height: -0.1,
          x1: -0.4,
          y1: 1.2,
          x2: 1.6,
          y2: 0.8,
        },
      },
      {},
    ]);

    component['save']();

    expect(titleResearchRequestsService.saveFileReview).toHaveBeenCalledWith(7, 8, 9, {
      correctedExtraction: {
        schema_version: '1.0',
        parcel_id: 'parcel-1',
        records: [
          {
            instrument: 'Instrument A',
            book: '123',
            page: null,
            reception: null,
            document_date: null,
            filing_date: null,
            grantor: null,
            grantee: null,
            legal_description: null,
            comments: null,
            field_bboxes: {
              document_date: {
                page: 1,
                x: 0.2,
                y: 1,
                width: 0.2,
                height: 0,
                x1: 0,
                y1: 1,
                x2: 1,
                y2: 0.8,
              },
            },
          },
          {
            instrument: 'Instrument B',
            book: null,
            page: null,
            reception: null,
            document_date: null,
            filing_date: null,
            grantor: null,
            grantee: null,
            legal_description: null,
            comments: 'Needs review',
            field_bboxes: {},
          },
        ],
      },
    });
  });

  it('should omit removed rows when saving the corrected payload', () => {
    component['removeRecord'](1);

    component['save']();

    expect(titleResearchRequestsService.saveFileReview).toHaveBeenCalledWith(7, 8, 9, {
      correctedExtraction: {
        schema_version: '1.0',
        parcel_id: 'parcel-1',
        records: [
          {
            instrument: 'Instrument A',
            book: '123',
            page: null,
            reception: null,
            document_date: null,
            filing_date: null,
            grantor: null,
            grantee: null,
            legal_description: null,
            comments: null,
            field_bboxes: {
              instrument: {
                page: 2,
                x: 0.2,
                y: 0.3,
                width: 0.2,
                height: 0.1,
                x1: 0.21,
                y1: 0.29,
                x2: 0.42,
                y2: 0.4,
              },
            },
          },
        ],
      },
    });
  });

  it('should save the corrected payload when save button is clicked', () => {
    const saveButton = fixture.debugElement.query(By.css('app-button[text="Save Draft"]'));
    saveButton.triggerEventHandler('click', null);

    expect(titleResearchRequestsService.saveFileReview).toHaveBeenCalledWith(7, 8, 9, {
      correctedExtraction: {
        schema_version: '1.0',
        parcel_id: 'parcel-1',
        records: [
          {
            instrument: 'Instrument A',
            book: '123',
            page: null,
            reception: null,
            document_date: null,
            filing_date: null,
            grantor: null,
            grantee: null,
            legal_description: null,
            comments: null,
            field_bboxes: {
              instrument: {
                page: 2,
                x: 0.2,
                y: 0.3,
                width: 0.2,
                height: 0.1,
                x1: 0.21,
                y1: 0.29,
                x2: 0.42,
                y2: 0.4,
              },
            },
          },
          {
            instrument: 'Instrument B',
            book: null,
            page: null,
            reception: null,
            document_date: null,
            filing_date: null,
            grantor: null,
            grantee: null,
            legal_description: null,
            comments: 'Needs review',
            field_bboxes: {},
          },
        ],
      },
    });
    expect(titleResearchRequestsService.completeFileReview).not.toHaveBeenCalled();
  });

  it('should navigate to the next reviewable file when mark reviewed button is clicked', () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const markReviewedButton = fixture.debugElement.query(By.css('app-button[icon="task_alt"]'));

    markReviewedButton.triggerEventHandler('click', null);

    expect(titleResearchRequestsService.completeFileReview).toHaveBeenCalledWith(7, 8, 9);
    expect(navigateSpy).toHaveBeenCalledWith([
      '/title-research/requests',
      7,
      'review',
      8,
      'files',
      10,
    ]);
  });
});
