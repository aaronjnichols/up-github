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
      status: 'COMPLETED',
      outputUrl: '/runbook',
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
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
    expect(fixture.nativeElement.textContent).toContain('Pending Review');
    expect(fixture.nativeElement.textContent).toContain('Download Runbook');
    expect(fixture.nativeElement.textContent).toContain('Review Set');
  });

  it('should emit review and runbook events', () => {
    const reviewSpy = vi.spyOn(component.reviewRequested, 'emit');
    const runbookSpy = vi.spyOn(component.setRunbookRequested, 'emit');

    const buttons = fixture.nativeElement.querySelectorAll('button');
    buttons[0].click();
    buttons[1].click();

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
});
