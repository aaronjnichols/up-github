import {
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  input,
  OnDestroy,
  signal,
  viewChild,
} from '@angular/core';
import * as pdfjsLib from 'pdfjs-dist';
import { TextItem } from 'pdfjs-dist/types/src/display/api';

@Component({
  selector: 'app-pdf-viewer',
  template: `
    <div class="flex flex-col items-center gap-4">
      <div class="flex items-center gap-4 pt-4">
        <button
          class="btn btn-circle btn-sm"
          [disabled]="currentPage() <= 1"
          (click)="previousPage()">
          <span class="material-symbols-outlined">chevron_left</span>
        </button>
        <span class="text-sm font-medium"> Page {{ currentPage() }} of {{ totalPages() }} </span>
        <button
          class="btn btn-circle btn-sm"
          [disabled]="currentPage() >= totalPages()"
          (click)="nextPage()">
          <span class="material-symbols-outlined">chevron_right</span>
        </button>
      </div>

      <div
        class="no-scrollbar relative max-h-[90vh] min-h-0 overflow-auto border border-base-300 bg-base-200 shadow-inner">
        <canvas #pdfCanvas class="mx-auto block max-w-full"></canvas>
        @if (isLoading()) {
          <div class="absolute inset-0 flex items-center justify-center bg-base-100/50">
            <span class="loading loading-lg loading-spinner"></span>
          </div>
        }
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PdfViewer implements OnDestroy {
  /** The URL of the PDF document to load. */
  readonly url = input.required<string>();

  /** The initial page number to display. */
  readonly pageNumber = input<number>(1);

  /** The text to highlight on the page. */
  readonly highlightText = input<string>();

  /** Additional texts to highlight on the page. */
  readonly highlightTexts = input<string[]>();

  protected readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('pdfCanvas');
  protected readonly currentPage = signal(1);
  protected readonly totalPages = signal(0);
  protected readonly isLoading = signal(false);
  private pdfDoc: pdfjsLib.PDFDocumentProxy | null = null;

  constructor() {
    pdfjsLib.GlobalWorkerOptions.workerSrc = '/assets/pdf.worker.min.mjs';

    effect(() => {
      const url = this.url();
      if (url) {
        this.loadDocument(url);
      }
    });

    effect(() => {
      const page = this.pageNumber();
      if (page && this.pdfDoc) {
        this.currentPage.set(page);
        this.renderPage(page);
      }
    });
  }

  ngOnDestroy(): void {
    if (this.pdfDoc) {
      this.pdfDoc.destroy();
    }
  }

  private async loadDocument(url: string) {
    this.isLoading.set(true);
    this.pdfDoc = null;
    try {
      const loadingTask = pdfjsLib.getDocument(url);
      this.pdfDoc = await loadingTask.promise;
      this.totalPages.set(this.pdfDoc.numPages);

      const initialPage = this.pageNumber() || 1;
      this.currentPage.set(initialPage);
      await this.renderPage(initialPage);
    } catch (error) {
      console.error('Error loading PDF:', error);
    } finally {
      this.isLoading.set(false);
    }
  }

  private async renderPage(pageNumber: number) {
    if (!this.pdfDoc) return;

    const page = await this.pdfDoc.getPage(pageNumber);
    const viewport = page.getViewport({ scale: 2.0 });
    const canvas = this.canvas().nativeElement;
    const context = canvas.getContext('2d');

    if (!context) return;

    canvas.height = viewport.height;
    canvas.width = viewport.width;

    const renderContext = {
      canvasContext: context,
      viewport: viewport,
      canvas: canvas,
    };

    await page.render(renderContext).promise;

    const highlight = this.highlightText();
    const highlights = this.highlightTexts();
    if (highlight || (highlights && highlights.length > 0)) {
      await this.applyHighlight(page, viewport, context);
    }
  }

  private async applyHighlight(
    page: pdfjsLib.PDFPageProxy,
    viewport: pdfjsLib.PageViewport,
    context: CanvasRenderingContext2D,
  ) {
    const textContent = await page.getTextContent();
    const segments: string[] = [];
    const singleHighlight = this.highlightText();
    if (singleHighlight) {
      segments.push(...singleHighlight.split('\n\n'));
    }
    const arrayHighlights = this.highlightTexts();
    if (arrayHighlights) {
      segments.push(...arrayHighlights);
    }

    const highlightSegments = segments
      .map((s) => s.toLowerCase().replace(/\s+/g, ' ').trim())
      .filter((s) => s.length > 0);

    const items = textContent.items.filter((item): item is TextItem => 'str' in item);
    const pageText = items.map((item) => item.str).join('');
    const normalizedPageText = pageText.toLowerCase().replace(/\s+/g, '');

    context.fillStyle = 'rgba(255, 255, 0, 0.4)';

    for (const segment of highlightSegments) {
      const normalizedHighlight = segment.replace(/\s+/g, '');
      const startIdx = normalizedPageText.indexOf(normalizedHighlight);

      if (startIdx !== -1) {
        const endIdx = startIdx + normalizedHighlight.length;
        let charCount = 0;

        for (const item of items) {
          const itemStr = item.str.toLowerCase().replace(/\s+/g, '');
          const itemStart = charCount;
          const itemEnd = charCount + itemStr.length;

          if (itemEnd > startIdx && itemStart < endIdx) {
            const [x, y] = viewport.convertToViewportPoint(item.transform[4], item.transform[5]);
            const width = item.width * viewport.scale;
            const fontSize = Math.abs(item.transform[0] || item.transform[3]);
            const height = fontSize * viewport.scale;

            context.fillRect(x, y - height, width, height * 1.2);
          }
          charCount = itemEnd;
        }
      }
    }
  }

  protected previousPage() {
    if (this.currentPage() > 1) {
      const newPage = this.currentPage() - 1;
      this.currentPage.set(newPage);
      this.renderPage(newPage);
    }
  }

  protected nextPage() {
    if (this.currentPage() < this.totalPages()) {
      const newPage = this.currentPage() + 1;
      this.currentPage.set(newPage);
      this.renderPage(newPage);
    }
  }
}
