import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TitleResearchReviewHeader } from './title-research-review-header';

describe('TitleResearchReviewHeader', () => {
  let fixture: ComponentFixture<TitleResearchReviewHeader>;
  let component: TitleResearchReviewHeader;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchReviewHeader],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchReviewHeader);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('review', {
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
        downloadUrl: '/download',
        reviewStatus: 'PENDING',
        reviewedUtc: null,
        reviewedBy: null,
        hasCorrections: false,
        canReview: true,
      },
      originalExtraction: null,
      correctedExtraction: null,
      effectiveExtraction: { records: [] },
    });
    fixture.detectChanges();
  });

  it('should render file summary', () => {
    expect(fixture.nativeElement.textContent).toContain('alpha.pdf');
    expect(fixture.nativeElement.textContent).toContain('Parcel A');
  });
});
