import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { vi } from 'vitest';
import { PdfViewer, PdfViewerBoundingBox } from './pdf-viewer';

function createMockPage(
  operatorList: { fnArray: number[]; argsArray: unknown[] } = {
    fnArray: [],
    argsArray: [],
  },
) {
  return {
    getTextContent: vi.fn().mockResolvedValue({ items: [] }),
    getViewport: vi.fn().mockReturnValue({
      convertToViewportPoint: (x: number, y: number) => [x, y],
      height: 100,
      scale: 1,
      width: 100,
    }),
    getOperatorList: vi.fn().mockResolvedValue(operatorList),
    render: vi.fn().mockReturnValue({
      promise: Promise.resolve(),
    }),
  };
}

const { getPage } = vi.hoisted(() => ({
  getPage: vi.fn(),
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
  template: ` <app-pdf-viewer [url]="url" [bbox]="bbox" [showBoxesToggle]="showBoxesToggle" /> `,
})
class HostComponent {
  url = 'blob:test.pdf';
  bbox: PdfViewerBoundingBox | null = null;
  showBoxesToggle = true;
}

function setContainerSize(component: PdfViewer, width: number, height: number) {
  const container = component['scrollContainer']().nativeElement;
  Object.defineProperty(container, 'clientWidth', {
    configurable: true,
    value: width,
  });
  Object.defineProperty(container, 'clientHeight', {
    configurable: true,
    value: height,
  });
  Object.defineProperty(container, 'scrollWidth', {
    configurable: true,
    value: width * 4,
  });
  Object.defineProperty(container, 'scrollHeight', {
    configurable: true,
    value: height * 8,
  });
  Object.defineProperty(container, 'scrollLeft', {
    configurable: true,
    value: 0,
    writable: true,
  });
  Object.defineProperty(container, 'scrollTop', {
    configurable: true,
    value: 0,
    writable: true,
  });
}

describe('PdfViewer', () => {
  let fixture: ComponentFixture<HostComponent>;
  let component: PdfViewer;

  beforeEach(async () => {
    getPage.mockClear();
    getPage.mockResolvedValue(createMockPage());
    await TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideZonelessChangeDetection(),
      ],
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

    const overlay = fixture.nativeElement.querySelector(
      '.pdf-bbox-overlay',
    ) as HTMLDivElement | null;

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

    const overlay = fixture.nativeElement.querySelector(
      '.pdf-bbox-overlay',
    ) as HTMLDivElement | null;

    expect(overlay).not.toBeNull();
    expect(overlay?.style.left).toBe('12%');
    expect(overlay?.style.top).toBe('18%');
    expect(overlay?.style.width).toBe('32%');
    expect(overlay?.style.height).toBe('34%');
  });

  it('should offset bbox overlays into the rendered page image bounds', async () => {
    fixture.componentInstance.bbox = {
      page: 1,
      x: 0.1,
      y: 0.2,
      width: 0.3,
      height: 0.4,
    };

    fixture.detectChanges();
    await fixture.whenStable();

    component['pageContentBounds'].set({
      left: 0.01,
      top: 0.03,
      width: 0.98,
      height: 0.92,
    });
    fixture.detectChanges();

    const overlay = fixture.nativeElement.querySelector(
      '.pdf-bbox-overlay',
    ) as HTMLDivElement | null;

    expect(overlay).not.toBeNull();
    expect(overlay?.style.left).toBe('10.8%');
    expect(overlay?.style.top).toBe('21.400000000000002%');
    expect(overlay?.style.width).toBe('29.4%');
    expect(overlay?.style.height).toBe('36.800000000000004%');
  });

  it('should expand focus bounds with buffer and clamp them to the page', () => {
    const bounds = component['expandBoundsForFocus']({
      left: 0.82,
      top: 0.9,
      width: 0.16,
      height: 0.08,
    });

    expect(bounds).toEqual({
      left: 0.7799999999999999,
      top: 0.8400000000000001,
      width: 0.22000000000000008,
      height: 0.15999999999999992,
    });
  });

  it('should keep the current zoom when auto-focusing a field', async () => {
    fixture.detectChanges();
    await fixture.whenStable();
    setContainerSize(component, 400, 300);
    component['canvasDimensions'].set({
      width: 1000,
      height: 2000,
    });
    component['zoom'].set(1.75);

    component['autoFocusBoundingBox']({
      left: 0.2,
      top: 0.25,
      width: 0.2,
      height: 0.1,
    });

    expect(component['zoom']()).toBe(1.75);
  });

  it('should center the buffered bounds in the viewport without changing zoom', () => {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const centerBoundsInViewportSpy = vi.spyOn(component as any, 'centerBoundsInViewport');
    // eslint-disable-next-line @typescript-eslint/no-empty-function
    centerBoundsInViewportSpy.mockImplementation(() => {});
    component['zoom'].set(2);

    component['autoFocusBoundingBox']({
      left: 0.1,
      top: 0.1,
      width: 0.45,
      height: 0.35,
    });

    expect(component['zoom']()).toBe(2);
    expect(centerBoundsInViewportSpy).toHaveBeenCalledWith(
      {
        left: 0,
        top: 0,
        width: 0.6625000000000001,
        height: 0.5724999999999999,
      },
      2,
    );
  });

  it('should ignore suspiciously small content bounds inferred from image masks', async () => {
    getPage.mockResolvedValue(
      createMockPage({
        fnArray: [12, 83],
        argsArray: [[0.88, 0, 0, 0.04, 0.05, 0.71], []],
      }),
    );
    fixture.componentInstance.bbox = {
      page: 1,
      x: 0.378,
      y: 0.715,
      width: 0.05,
      height: 0.011,
    };

    fixture.detectChanges();
    await fixture.whenStable();

    const overlay = fixture.nativeElement.querySelector(
      '.pdf-bbox-overlay',
    ) as HTMLDivElement | null;

    expect(component['pageContentBounds']()).toBeNull();
    expect(overlay).not.toBeNull();
    expect(overlay?.style.left).toBe('37.8%');
    expect(overlay?.style.top).toBe('71.5%');
    expect(overlay?.style.width).toBe('5%');
    expect(overlay?.style.height).toBe('1.0999999999999999%');
  });
});
