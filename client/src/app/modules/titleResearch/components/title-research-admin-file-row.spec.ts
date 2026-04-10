import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { TitleResearchAdminFileRow } from './title-research-admin-file-row';

describe('TitleResearchAdminFileRow', () => {
  let fixture: ComponentFixture<TitleResearchAdminFileRow>;
  let component: TitleResearchAdminFileRow;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchAdminFileRow],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchAdminFileRow);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('file', {
      id: 20,
      requestSetId: 10,
      fileName: 'alpha.pdf',
      fileType: 'application/pdf',
      fileSize: 123,
      status: 'FAILED',
      createdUtc: 1,
      createdBy: 'owner',
      modifiedUtc: 1,
      modifiedBy: 'owner',
      downloadUrl: '/download',
      reviewStatus: 'PENDING',
      reviewedUtc: null,
      reviewedBy: null,
      log: 'timed out',
      hasCorrections: false,
      canReview: false,
    });
    fixture.detectChanges();
  });

  it('should render retry controls for failed files', () => {
    expect(fixture.nativeElement.textContent).toContain('Retry');
    expect(fixture.nativeElement.textContent).toContain('timed out');
  });

  it('should emit the file when retry is clicked', () => {
    const emitSpy = vi.spyOn(component.fileRetryRequested, 'emit');
    const buttons = fixture.nativeElement.querySelectorAll(
      'button',
    ) as NodeListOf<HTMLButtonElement>;

    buttons[0].click();

    expect(emitSpy).toHaveBeenCalledWith(
      expect.objectContaining({
        id: 20,
        requestSetId: 10,
      }),
    );
  });
});
