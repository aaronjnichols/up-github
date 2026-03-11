import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { PdfViewer } from 'app/components/pdf-viewer/pdf-viewer';
import { ToastService } from 'app/components/toast/toast.service';
import { BehaviorSubject, of } from 'rxjs';
import { vi } from 'vitest';
import { TitleResearchRequestsService } from '../services/title-research-requests.service';
import { TitleResearchFileReviewViewModel } from '../viewmodels/title-research-request';
import { TitleResearchReview } from './review';

describe('TitleResearchReview', () => {
  let fixture: ComponentFixture<TitleResearchReview>;
  let component: TitleResearchReview;
  let titleResearchRequestsService: {
    completeFileReview: ReturnType<typeof vi.fn>;
    getFileReview: ReturnType<typeof vi.fn>;
    saveFileReview: ReturnType<typeof vi.fn>;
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
    originalExtraction: {
      schema_version: '1.0',
      parcel_id: 'parcel-1',
      records: [
        {
          instrument: 'Original Instrument',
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
    routeParams.next(
      convertToParamMap({
        fileId: '9',
        requestId: '7',
        requestSetId: '8',
      }),
    );

    titleResearchRequestsService = {
      completeFileReview: vi.fn().mockReturnValue(
        of({
          ...reviewResponse,
          file: {
            ...reviewResponse.file,
            reviewStatus: 'REVIEWED',
            reviewedUtc: 123,
            reviewedBy: 'owner',
          },
        }),
      ),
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
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('should load the effective extraction from the review endpoint', () => {
    expect(titleResearchRequestsService.getFileReview).toHaveBeenCalledWith(7, 8, 9);
    expect(component['recordsArray'].length).toBe(2);
    expect(component['recordsArray'].at(0).controls.instrument.value).toBe('Instrument A');
    expect(fixture.nativeElement.textContent).toContain('COMPLETED');
    expect(fixture.nativeElement.textContent).not.toContain('PENDING');
  });

  it('should update the viewer page and overlay when a field is selected', () => {
    component['selectField'](0, 'instrument');
    fixture.detectChanges();

    const pdfViewer = fixture.debugElement.query(By.directive(PdfViewer))
      .componentInstance as PdfViewer;

    expect(component['viewerPage']()).toBe(2);
    expect(pdfViewer.pageNumber()).toBe(2);
    expect(pdfViewer.bbox()).toEqual({
      page: 2,
      x: 0.2,
      y: 0.3,
      width: 0.2,
      height: 0.1,
      x1: 0.21,
      y1: 0.29,
      x2: 0.42,
      y2: 0.4,
    });
  });

  it('should omit removed rows when saving the corrected payload', () => {
    component['removeRecord'](1);
    fixture.detectChanges();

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

  it('should require a saved draft before mark reviewed is enabled', () => {
    expect(component['canMarkReviewed']()).toBe(true);

    component['recordsArray'].at(0).controls.instrument.setValue('Updated Instrument');
    fixture.detectChanges();

    expect(component['canMarkReviewed']()).toBe(false);

    component['save']();
    fixture.detectChanges();

    expect(component['canMarkReviewed']()).toBe(true);
  });
});
