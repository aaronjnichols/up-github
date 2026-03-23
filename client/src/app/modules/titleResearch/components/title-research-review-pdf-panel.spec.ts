import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { PdfViewer } from 'app/components/pdf-viewer/pdf-viewer';
import { TitleResearchReviewPdfPanel } from './title-research-review-pdf-panel';

describe('TitleResearchReviewPdfPanel', () => {
  let fixture: ComponentFixture<TitleResearchReviewPdfPanel>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TitleResearchReviewPdfPanel],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(TitleResearchReviewPdfPanel);
    fixture.componentRef.setInput('pdfUrl', '/download.pdf');
    fixture.componentRef.setInput('viewerPage', 2);
    fixture.componentRef.setInput('selectedBoundingBox', {
      page: 2,
      x: 0.2,
      y: 0.3,
      width: 0.2,
      height: 0.1,
    });
    fixture.componentRef.setInput('isDraftSaved', false);
    fixture.detectChanges();
  });

  it('should render viewer status text and pass inputs through to the pdf viewer', () => {
    const pdfViewer = fixture.debugElement.query(By.directive(PdfViewer))
      .componentInstance as PdfViewer;

    expect(fixture.nativeElement.textContent).toContain('Page 2 with selected field overlay');
    expect(fixture.nativeElement.textContent).toContain('Unsaved changes');
    expect(pdfViewer.pageNumber()).toBe(2);
  });
});
