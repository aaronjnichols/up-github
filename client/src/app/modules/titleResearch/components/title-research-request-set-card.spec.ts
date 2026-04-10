import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TitleResearchRequestSetCard } from './title-research-request-set-card';

describe('TitleResearchRequestSetCard', () => {
  let fixture: ComponentFixture<TitleResearchRequestSetCard>;
  let component: TitleResearchRequestSetCard;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchRequestSetCard],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchRequestSetCard);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('setIndex', 0);
    fixture.componentRef.setInput('requestSet', {
      id: 10,
      name: 'Parcel A',
      status: 'FAILED',
      outputUrl: '/runbook',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      completedFileCount: 1,
      failedFileCount: 1,
      reviewStatus: 'PENDING',
      reviewedFileCount: 0,
      reviewableFileCount: 1,
      files: [
        {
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
          reviewStatus: 'PENDING',
          reviewedUtc: null,
          reviewedBy: null,
          hasCorrections: false,
          canReview: true,
        },
      ],
    });
    fixture.detectChanges();
  });

  it('should render review state and runbook action', () => {
    expect(fixture.nativeElement.textContent).toContain('Completed with Errors');
    expect(fixture.nativeElement.textContent).toContain('1 failed');
    expect(fixture.nativeElement.textContent).toContain('Pending Review');
    expect(fixture.nativeElement.textContent).toContain('Download Runbook');
    expect(fixture.nativeElement.textContent).toContain('Review Set');
  });

  it('should emit review and runbook events', () => {
    const reviewSpy = vi.spyOn(component.reviewRequested, 'emit');
    const runbookSpy = vi.spyOn(component.setRunbookRequested, 'emit');

    getButtonByText('Review Set').click();
    getButtonByText('Download Runbook').click();

    expect(reviewSpy).toHaveBeenCalledWith(20);
    expect(runbookSpy).toHaveBeenCalled();
  });

  it('should show in-progress review state for completed sets', () => {
    fixture.componentRef.setInput('requestSet', {
      id: 10,
      name: 'Parcel A',
      status: 'COMPLETED',
      outputUrl: '/runbook',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      reviewStatus: 'IN_PROGRESS',
      reviewedFileCount: 0,
      reviewableFileCount: 1,
      files: [
        {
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
        },
      ],
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('IN_PROGRESS');
  });

  it('should render the runbook action when a failed set still has an available workbook', () => {
    fixture.componentRef.setInput('requestSet', {
      id: 10,
      name: 'Parcel A',
      status: 'FAILED',
      outputUrl: '/runbook',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      completedFileCount: 1,
      failedFileCount: 1,
      reviewStatus: 'REVIEWED',
      reviewedFileCount: 1,
      reviewableFileCount: 1,
      files: [
        {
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
          reviewStatus: 'REVIEWED',
          reviewedUtc: 1,
          reviewedBy: 'owner',
          hasCorrections: false,
          canReview: true,
        },
        {
          id: 21,
          requestSetId: 10,
          fileName: 'failed.pdf',
          fileType: 'application/pdf',
          fileSize: 124,
          status: 'FAILED',
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          downloadUrl: '/download-failed',
          reviewStatus: 'PENDING',
          reviewedUtc: null,
          reviewedBy: null,
          hasCorrections: false,
          canReview: false,
          log: 'Parsing failed',
        },
      ],
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Completed with Errors');
    expect(fixture.nativeElement.textContent).toContain('1 failed');
    expect(fixture.nativeElement.textContent).toContain('Download Runbook');
  });

  it('should keep the failed label when all files failed', () => {
    fixture.componentRef.setInput('requestSet', {
      id: 10,
      name: 'Parcel A',
      status: 'FAILED',
      outputUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      completedFileCount: 0,
      failedFileCount: 1,
      reviewStatus: 'PENDING',
      reviewedFileCount: 0,
      reviewableFileCount: 0,
      files: [
        {
          id: 20,
          requestSetId: 10,
          fileName: 'failed.pdf',
          fileType: 'application/pdf',
          fileSize: 124,
          status: 'FAILED',
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          downloadUrl: '/download-failed',
          reviewStatus: 'PENDING',
          reviewedUtc: null,
          reviewedBy: null,
          hasCorrections: false,
          canReview: false,
          log: 'Parsing failed',
        },
      ],
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('FAILED');
    expect(fixture.nativeElement.textContent).not.toContain('Completed with Errors');
  });

  it('should filter files by failed, in-progress, and pending review states', () => {
    fixture.componentRef.setInput('requestSet', {
      id: 10,
      name: 'Parcel A',
      status: 'FAILED',
      outputUrl: '/runbook',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      reviewStatus: 'IN_PROGRESS',
      reviewedFileCount: 1,
      reviewableFileCount: 3,
      files: [
        {
          id: 20,
          requestSetId: 10,
          fileName: 'failed.pdf',
          fileType: 'application/pdf',
          fileSize: 123,
          status: 'FAILED',
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          downloadUrl: '/failed',
          reviewStatus: 'PENDING',
          reviewedUtc: null,
          reviewedBy: null,
          hasCorrections: false,
          canReview: false,
          log: 'Failed',
        },
        {
          id: 21,
          requestSetId: 10,
          fileName: 'in-progress.pdf',
          fileType: 'application/pdf',
          fileSize: 124,
          status: 'PROCESSING',
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          downloadUrl: '/in-progress',
          reviewStatus: 'PENDING',
          reviewedUtc: null,
          reviewedBy: null,
          hasCorrections: false,
          canReview: false,
        },
        {
          id: 22,
          requestSetId: 10,
          fileName: 'pending-review.pdf',
          fileType: 'application/pdf',
          fileSize: 125,
          status: 'COMPLETED',
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          downloadUrl: '/pending-review',
          reviewStatus: 'PENDING',
          reviewedUtc: null,
          reviewedBy: null,
          hasCorrections: false,
          canReview: true,
        },
        {
          id: 23,
          requestSetId: 10,
          fileName: 'reviewed.pdf',
          fileType: 'application/pdf',
          fileSize: 126,
          status: 'COMPLETED',
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          downloadUrl: '/reviewed',
          reviewStatus: 'REVIEWED',
          reviewedUtc: 1,
          reviewedBy: 'owner',
          hasCorrections: false,
          canReview: true,
        },
      ],
    });
    fixture.detectChanges();

    getButtonByText('All Files').click();
    fixture.detectChanges();
    getMenuButtonByText('Failed').click();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('failed.pdf');
    expect(fixture.nativeElement.textContent).not.toContain('in-progress.pdf');
    expect(fixture.nativeElement.textContent).not.toContain('pending-review.pdf');

    getButtonByText('Failed').click();
    fixture.detectChanges();
    getMenuButtonByText('In Progress').click();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('failed.pdf');
    expect(fixture.nativeElement.textContent).toContain('in-progress.pdf');
    expect(fixture.nativeElement.textContent).not.toContain('pending-review.pdf');

    getButtonByText('In Progress').click();
    fixture.detectChanges();
    getMenuButtonByText('Pending Review').click();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('failed.pdf');
    expect(fixture.nativeElement.textContent).not.toContain('in-progress.pdf');
    expect(fixture.nativeElement.textContent).toContain('pending-review.pdf');
    expect(fixture.nativeElement.textContent).toContain('Clear Filter');
  });

  function getButtonByText(text: string) {
    const buttons = fixture.nativeElement.querySelectorAll(
      'button',
    ) as NodeListOf<HTMLButtonElement>;
    return Array.from(buttons).find((button) =>
      button.textContent?.includes(text),
    ) as HTMLButtonElement;
  }

  function getMenuButtonByText(text: string) {
    const buttons = fixture.nativeElement.querySelectorAll(
      '.dropdown-content button',
    ) as NodeListOf<HTMLButtonElement>;
    return Array.from(buttons).find((button) =>
      button.textContent?.includes(text),
    ) as HTMLButtonElement;
  }
});
