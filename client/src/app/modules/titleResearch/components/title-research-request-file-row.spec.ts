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
      log: 'The worker could not parse page 2.',
      hasCorrections: false,
      canReview: true,
    });
    fixture.detectChanges();
  });

  it('should render failed logs and pending review state', () => {
    expect(fixture.nativeElement.textContent).toContain('Pending Review');
    expect(fixture.nativeElement.textContent).toContain('Log');
    expect(fixture.nativeElement.textContent).toContain('The worker could not parse page 2.');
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

  it('should not render the log section when no log is provided', () => {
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
      log: null,
      hasCorrections: false,
      canReview: false,
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Log');
  });
});
