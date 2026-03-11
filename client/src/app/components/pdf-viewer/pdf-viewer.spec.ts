import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { vi } from 'vitest';
import { PdfViewer, PdfViewerBoundingBox } from './pdf-viewer';

const { getPage } = vi.hoisted(() => ({
  getPage: vi.fn().mockResolvedValue({
    getTextContent: vi.fn().mockResolvedValue({ items: [] }),
    getViewport: vi.fn().mockReturnValue({
      convertToViewportPoint: (x: number, y: number) => [x, y],
      height: 100,
      scale: 1,
      width: 100,
    }),
    getOperatorList: vi.fn().mockResolvedValue({
      fnArray: [],
      argsArray: [],
    }),
    render: vi.fn().mockReturnValue({
      promise: Promise.resolve(),
    }),
  }),
}));

vi.mock('pdfjs-dist', () => {
  return {
    OPS: {
      paintImageMaskXObject: 83,
      paintImageXObject: 85,
      paintInlineImageXObject: 86,
      restore: 122,
      save: 10,
      transform: 12,
    },
    GlobalWorkerOptions: { workerSrc: '' },
    getDocument: vi.fn().mockReturnValue({
      promise: Promise.resolve({
        destroy: vi.fn(),
        numPages: 3,
        getPage,
      }),
    }),
  };
});

@Component({
  imports: [PdfViewer],
  template: ` <app-pdf-viewer [url]="url" [bbox]="bbox" /> `,
})
class HostComponent {
  url = 'blob:test.pdf';
  bbox: PdfViewerBoundingBox | null = null;
}

describe('PdfViewer', () => {
  let fixture: ComponentFixture<HostComponent>;
  let component: PdfViewer;

  beforeEach(async () => {
    getPage.mockClear();
    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideZonelessChangeDetection()],
    }).compileComponents();

    fixture = TestBed.createComponent(HostComponent);
    component = fixture.debugElement.query(By.directive(PdfViewer)).componentInstance as PdfViewer;
  });

  it('should create', () => {
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });

  it('should render a bbox overlay for the active page', async () => {
    fixture.componentInstance.bbox = {
      page: 1,
      x: 0.1,
      y: 0.2,
      width: 0.3,
      height: 0.4,
    };

    fixture.detectChanges();
    await fixture.whenStable();

    const overlay = fixture.nativeElement.querySelector('.pdf-bbox-overlay') as HTMLDivElement | null;

    expect(overlay).not.toBeNull();
    expect(overlay?.style.left).toBe('10%');
    expect(overlay?.style.top).toBe('20%');
    expect(overlay?.style.width).toBe('30%');
    expect(overlay?.style.height).toBe('40%');
  });

  it('should hide the bbox overlay when the selected bbox is on another page', async () => {
    fixture.componentInstance.bbox = {
      page: 2,
      x: 0.1,
      y: 0.2,
      width: 0.3,
      height: 0.4,
    };

    fixture.detectChanges();
    await fixture.whenStable();

    const overlay = fixture.nativeElement.querySelector('.pdf-bbox-overlay');

    expect(overlay).toBeNull();
  });

  it('should toggle bbox overlays on and off', async () => {
    fixture.componentInstance.bbox = {
      page: 1,
      x: 0.1,
      y: 0.2,
      width: 0.3,
      height: 0.4,
    };

    fixture.detectChanges();
    await fixture.whenStable();

    const toggle = fixture.nativeElement.querySelector('.toggle') as HTMLInputElement | null;
    expect(toggle).not.toBeNull();
    expect(fixture.nativeElement.querySelector('.pdf-bbox-overlay')).not.toBeNull();

    toggle?.click();
    fixture.detectChanges();
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('.pdf-bbox-overlay')).toBeNull();

    toggle?.click();
    fixture.detectChanges();
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('.pdf-bbox-overlay')).not.toBeNull();
  });

  it('should prefer corner coordinates when they are available', async () => {
    fixture.componentInstance.bbox = {
      page: 1,
      x: 0.1,
      y: 0.2,
      width: 0.3,
      height: 0.4,
      x1: 0.12,
      y1: 0.18,
      x2: 0.44,
      y2: 0.52,
    };

    fixture.detectChanges();
    await fixture.whenStable();

    const overlay = fixture.nativeElement.querySelector('.pdf-bbox-overlay') as HTMLDivElement | null;

    expect(overlay).not.toBeNull();
    expect(overlay?.style.left).toBe('12%');
    expect(overlay?.style.top).toBe('18%');
    expect(overlay?.style.width).toBe('32%');
    expect(overlay?.style.height).toBe('34%');
  });

  it('should offset bbox overlays into the rendered page image bounds', async () => {
    getPage.mockResolvedValueOnce({
      getTextContent: vi.fn().mockResolvedValue({ items: [] }),
      getViewport: vi.fn().mockReturnValue({
        convertToViewportPoint: (x: number, y: number) => [x, y],
        height: 100,
        scale: 1,
        width: 100,
      }),
      getOperatorList: vi.fn().mockResolvedValue({
        fnArray: [10, 12, 85, 122],
        argsArray: [null, [98, 0, 0, 92, 1, 3], ['img', 1000, 1000], null],
      }),
      render: vi.fn().mockReturnValue({
        promise: Promise.resolve(),
      }),
    });
    fixture = TestBed.createComponent(HostComponent);
    fixture.componentInstance.bbox = {
      page: 1,
      x: 0.1,
      y: 0.2,
      width: 0.3,
      height: 0.4,
    };

    fixture.detectChanges();
    await fixture.whenStable();

    const overlay = fixture.nativeElement.querySelector('.pdf-bbox-overlay') as HTMLDivElement | null;

    expect(overlay).not.toBeNull();
    expect(overlay?.style.left).toBe('10.8%');
    expect(overlay?.style.top).toBe('21.400000000000002%');
    expect(overlay?.style.width).toBe('29.4%');
    expect(overlay?.style.height).toBe('36.800000000000004%');
  });
});
