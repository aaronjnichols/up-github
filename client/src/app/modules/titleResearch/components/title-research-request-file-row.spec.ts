import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TitleResearchRequestFileRow } from './title-research-request-file-row';

describe('TitleResearchRequestFileRow', () => {
  let fixture: ComponentFixture<TitleResearchRequestFileRow>;
  let component: TitleResearchRequestFileRow;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchRequestFileRow],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchRequestFileRow);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('file', {
      id: 20,
      requestSetId: 10,
      fileName: 'alpha.pdf',
      fileType: 'application/pdf',
      fileSize: 123,
      status: 'FAILED',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      downloadUrl: '/download',
      reviewStatus: 'PENDING',
      reviewedUtc: null,
      reviewedBy: null,
      failureCode: 'TRANSIENT_MODEL_ERROR',
      failureSummary:
        'The extraction service was temporarily unavailable while processing this file.',
      hasCorrections: false,
      canReview: true,
    });
    fixture.detectChanges();
  });

  it('should render the issue summary and pending review state', () => {
    expect(fixture.nativeElement.textContent).toContain('Pending Review');
    expect(fixture.nativeElement.textContent).toContain('Issue');
    expect(fixture.nativeElement.textContent).toContain(
      'The extraction service was temporarily unavailable while processing this file.',
    );
    expect(fixture.nativeElement.textContent).not.toContain('Log');
  });

  it('should emit download and review events', () => {
    const downloadSpy = vi.spyOn(component.fileDownloadRequested, 'emit');
    const reviewSpy = vi.spyOn(component.reviewRequested, 'emit');

    fixture.nativeElement.querySelector('a').click();
    fixture.nativeElement.querySelector('button').click();

    expect(downloadSpy).toHaveBeenCalled();
    expect(reviewSpy).toHaveBeenCalledWith(20);
  });

  it('should show in-progress review state for completed files', () => {
    fixture.componentRef.setInput('file', {
      id: 20,
      requestSetId: 10,
      fileName: 'alpha.pdf',
      fileType: 'application/pdf',
      fileSize: 123,
      status: 'COMPLETED',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      downloadUrl: '/download',
      reviewStatus: 'IN_PROGRESS',
      reviewedUtc: null,
      reviewedBy: null,
      hasCorrections: true,
      canReview: true,
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('IN_PROGRESS');
  });

  it('should render a fallback issue summary when the API summary is empty', () => {
    fixture.componentRef.setInput('file', {
      id: 20,
      requestSetId: 10,
      fileName: 'alpha.pdf',
      fileType: 'application/pdf',
      fileSize: 123,
      status: 'FAILED',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      downloadUrl: '/download',
      reviewStatus: 'PENDING',
      reviewedUtc: null,
      reviewedBy: null,
      failureCode: 'PROCESSING_ERROR',
      failureSummary: 'This file could not be processed automatically.',
      hasCorrections: false,
      canReview: false,
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Issue');
    expect(fixture.nativeElement.textContent).toContain(
      'This file could not be processed automatically.',
    );
  });
});
