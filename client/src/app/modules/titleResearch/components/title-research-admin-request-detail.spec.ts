import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TitleResearchAdminRequestDetail } from './title-research-admin-request-detail';

describe('TitleResearchAdminRequestDetail', () => {
  let fixture: ComponentFixture<TitleResearchAdminRequestDetail>;
  let component: TitleResearchAdminRequestDetail;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchAdminRequestDetail],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchAdminRequestDetail);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('request', {
      id: 42,
      name: 'Request 42',
      status: 'FAILED',
      runbookUrl: null,
      createdBy: 'owner',
      createdUtc: 1,
      modifiedBy: 'owner',
      modifiedUtc: 1,
      requestSets: [
        {
          id: 10,
          name: 'Parcel A',
          status: 'FAILED',
          outputUrl: null,
          createdBy: 'owner',
          createdUtc: 1,
          modifiedBy: 'owner',
          modifiedUtc: 1,
          reviewStatus: 'PENDING',
          reviewedFileCount: 0,
          reviewableFileCount: 0,
          files: [
            {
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
              log: 'timed out',
              hasCorrections: false,
              canReview: false,
            },
          ],
        },
      ],
    });
    fixture.detectChanges();
  });

  it('should render retry controls and failed logs', () => {
    expect(fixture.nativeElement.textContent).toContain('Retry');
    expect(fixture.nativeElement.textContent).toContain('Log');
    expect(fixture.nativeElement.textContent).toContain('timed out');
  });

  it('should emit refresh, retry, and back actions', () => {
    const backSpy = vi.spyOn(component.backRequested, 'emit');
    const retrySpy = vi.spyOn(component.retryRequested, 'emit');
    const refreshSpy = vi.spyOn(component.refreshRequested, 'emit');

    const buttons = fixture.nativeElement.querySelectorAll('button');
    buttons[0].click();
    buttons[1].click();
    buttons[2].click();

    expect(backSpy).toHaveBeenCalled();
    expect(retrySpy).toHaveBeenCalledWith(42);
    expect(refreshSpy).toHaveBeenCalledWith(42);
  });
});
