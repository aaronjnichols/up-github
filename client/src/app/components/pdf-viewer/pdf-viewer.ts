import { HttpClient } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  OnDestroy,
  signal,
  viewChild,
} from '@angular/core';
import * as pdfjsLib from 'pdfjs-dist';
import { TextItem } from 'pdfjs-dist/types/src/display/api';
import { firstValueFrom } from 'rxjs';

export type PdfViewerBoundingBox = {
  page: number;
  x: number;
  y: number;
  width: number;
  height: number;
  x1?: number | null;
  y1?: number | null;
  x2?: number | null;
  y2?: number | null;
};

type PdfViewerNormalizedBounds = {
  left: number;
  top: number;
  width: number;
  height: number;
};

@Component({
  selector: 'app-pdf-viewer',
  host: {
    class: 'flex h-full min-h-0 w-full flex-col',
  },
  template: `
    <div class="flex min-h-0 w-full flex-1 flex-col items-center gap-4">
      <div class="flex shrink-0 items-center gap-4">
        <button
          class="btn btn-circle btn-sm"
          title="Previous Page"
          [disabled]="currentPage() <= 1"
          (click)="previousPage()">
          <span class="material-symbols-outlined">chevron_left</span>
        </button>
        <span
          class="inline-flex w-32 items-center justify-center text-center text-sm font-medium whitespace-nowrap tabular-nums">
          Page {{ currentPage() }} of {{ totalPages() }}
        </span>
        <button
          class="btn btn-circle btn-sm"
          title="Next Page"
          [disabled]="currentPage() >= totalPages()"
          (click)="nextPage()">
          <span class="material-symbols-outlined">chevron_right</span>
        </button>
        <div class="ml-2 flex items-center gap-2">
          <button class="btn btn-circle btn-sm" title="Fit to Width" (click)="resetZoom()">
            <span class="material-symbols-outlined">fit_screen</span>
          </button>
          <div class="mx-1 h-6 w-px bg-base-300"></div>
          <button
            class="btn btn-circle btn-sm"
            title="Zoom Out"
            [disabled]="zoom() <= minZoom"
            (click)="zoomOut()">
            <span class="material-symbols-outlined">remove</span>
          </button>
          <span class="min-w-12 text-center text-sm font-medium"> {{ zoomPercent() }}% </span>
          <button
            class="btn btn-circle btn-sm"
            title="Zoom In"
            [disabled]="zoom() >= maxZoom"
            (click)="zoomIn()">
            <span class="material-symbols-outlined">add</span>
          </button>
        </div>
        @if (showBoxesToggle()) {
          <div class="mx-1 h-6 w-px bg-base-300"></div>
          <label class="label flex cursor-pointer items-center gap-3 p-0">
            <span class="label-text text-sm">Bounding Boxes</span>
            <input
              class="toggle toggle-info toggle-sm"
              type="checkbox"
              [checked]="showBoundingBoxes()"
              (change)="toggleBoundingBoxes()" />
          </label>
        }
      </div>

      <div
        #pdfScrollContainer
        class="relative min-h-0 w-full flex-1 overflow-auto border border-base-300 bg-base-200 shadow-inner"
        [class.cursor-grab]="!isDragging()"
        [class.cursor-grabbing]="isDragging()"
        (mousedown)="onMouseDown($event)"
        (mousemove)="onMouseMove($event)"
        (mouseup)="onMouseUp()"
        (mouseleave)="onMouseUp()"
        (wheel)="onWheel($event)">
        <div
          class="pointer-events-none relative mx-auto"
          [style.width.px]="scaledCanvasWidth()"
          [style.height.px]="scaledCanvasHeight()">
          <div
            class="absolute top-0 left-0 origin-top-left"
            [style.width.px]="canvasDimensions().width"
            [style.height.px]="canvasDimensions().height"
            [style.transform]="zoomTransform()">
            <canvas #pdfCanvas class="mx-auto block"></canvas>
            <div class="pointer-events-none absolute inset-0">
              @if (showBoundingBoxes() && activeBboxStyle(); as bboxStyle) {
                <div
                  class="pdf-bbox-overlay absolute box-border border-2 border-info bg-info/25"
                  [style.left]="bboxStyle.left"
                  [style.top]="bboxStyle.top"
                  [style.width]="bboxStyle.width"
                  [style.height]="bboxStyle.height"></div>
              }
            </div>
          </div>
        </div>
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
  private static readonly horizontalFocusPadding = 0.25;
  private static readonly minHorizontalFocusPadding = 0.04;
  private static readonly minContentBoundsDimension = 0.5;
  private static readonly minVerticalFocusPadding = 0.06;
  private static readonly verticalFocusPadding = 0.35;

  /** The URL of the PDF document to load. */
  readonly url = input.required<string>();

  /** The initial page number to display. */
  readonly pageNumber = input<number>(1);

  /** The text to highlight on the page. */
  readonly highlightText = input<string>();

  /** Additional texts to highlight on the page. */
  readonly highlightTexts = input<string[]>();

  /** A normalized page/x/y/width/height overlay to render on the active page. */
  readonly bbox = input<PdfViewerBoundingBox | null>(null);

  /** Whether the user can toggle bounding boxes on/off. */
  readonly showBoxesToggle = input<boolean>(false);

  protected readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('pdfCanvas');
  protected readonly scrollContainer =
    viewChild.required<ElementRef<HTMLDivElement>>('pdfScrollContainer');
  protected readonly currentPage = signal(1);
  protected readonly totalPages = signal(0);
  protected readonly isLoading = signal(false);
  protected readonly zoom = signal(1);
  protected readonly showBoundingBoxes = signal(false);
  protected readonly zoomPercent = computed(() => Math.round(this.zoom() * 100));
  protected readonly canvasDimensions = signal({ width: 0, height: 0 });
  protected readonly scaledCanvasWidth = computed(
    () => this.canvasDimensions().width * this.zoom(),
  );
  protected readonly scaledCanvasHeight = computed(
    () => this.canvasDimensions().height * this.zoom(),
  );
  protected readonly zoomTransform = computed(() => `scale(${this.zoom()})`);
  protected readonly pageContentBounds = signal<PdfViewerNormalizedBounds | null>(null);
  protected readonly renderedPage = signal<number | null>(null);
  protected readonly isDragging = signal(false);
  protected readonly startX = signal(0);
  protected readonly startY = signal(0);
  protected readonly scrollLeft = signal(0);
  protected readonly scrollTop = signal(0);

  protected readonly activeBboxRect = computed<PdfViewerNormalizedBounds | null>(() => {
    const bbox = this.bbox();
    const contentBounds = this.pageContentBounds();
    if (!bbox || bbox.page !== this.currentPage()) {
      return null;
    }

    const bounds = contentBounds ?? {
      left: 0,
      top: 0,
      width: 1,
      height: 1,
    };

    const hasCornerBox =
      bbox.x1 !== null &&
      bbox.x1 !== undefined &&
      bbox.y1 !== null &&
      bbox.y1 !== undefined &&
      bbox.x2 !== null &&
      bbox.x2 !== undefined &&
      bbox.y2 !== null &&
      bbox.y2 !== undefined;

    if (hasCornerBox) {
      const left = Math.min(bbox.x1!, bbox.x2!);
      const top = Math.min(bbox.y1!, bbox.y2!);
      const right = Math.max(bbox.x1!, bbox.x2!);
      const bottom = Math.max(bbox.y1!, bbox.y2!);

      return {
        left: bounds.left + left * bounds.width,
        top: bounds.top + top * bounds.height,
        width: Math.max(0, right - left) * bounds.width,
        height: Math.max(0, bottom - top) * bounds.height,
      };
    }

    return {
      left: bounds.left + bbox.x * bounds.width,
      top: bounds.top + bbox.y * bounds.height,
      width: bbox.width * bounds.width,
      height: bbox.height * bounds.height,
    };
  });
  protected readonly activeBboxStyle = computed(() => {
    const rect = this.activeBboxRect();
    if (!rect) {
      return null;
    }

    return {
      left: `${rect.left * 100}%`,
      top: `${rect.top * 100}%`,
      width: `${rect.width * 100}%`,
      height: `${rect.height * 100}%`,
    };
  });
  private readonly http = inject(HttpClient);
  private pdfDoc: pdfjsLib.PDFDocumentProxy | null = null;
  private objectUrl: string | null = null;
  private lastAutoFocusSignature: string | null = null;
  private isFirstRender = true;
  protected readonly minZoom = 0.1;
  protected readonly maxZoom = 5;

  constructor() {
    pdfjsLib.GlobalWorkerOptions.workerSrc = '/assets/pdf.worker.min.mjs';

    effect(() => {
      const showToggle = this.showBoxesToggle();
      if (showToggle) {
        this.showBoundingBoxes.set(true);
      }
    });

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

    effect(() => {
      const bbox = this.bbox();
      const rect = this.activeBboxRect();
      const renderedPage = this.renderedPage();
      const canvasDimensions = this.canvasDimensions();
      if (
        !bbox ||
        !rect ||
        renderedPage !== bbox.page ||
        canvasDimensions.width === 0 ||
        canvasDimensions.height === 0
      ) {
        this.lastAutoFocusSignature = null;
        return;
      }

      const focusSignature = this.getAutoFocusSignature(bbox, rect, canvasDimensions);
      if (focusSignature === this.lastAutoFocusSignature) {
        return;
      }

      this.lastAutoFocusSignature = focusSignature;
      this.autoFocusBoundingBox(rect);
    });
  }

  ngOnDestroy(): void {
    if (this.pdfDoc) {
      this.pdfDoc.destroy();
    }
    this.releaseObjectUrl();
  }

  private async loadDocument(url: string) {
    this.isLoading.set(true);
    this.isFirstRender = true;
    this.pdfDoc = null;
    this.renderedPage.set(null);
    this.totalPages.set(0);
    this.releaseObjectUrl();
    try {
      const sourceUrl = await this.resolveDocumentSource(url);
      const loadingTask = pdfjsLib.getDocument(sourceUrl);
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

  private async resolveDocumentSource(url: string) {
    if (url.startsWith('blob:')) {
      return url;
    }

    const blob = await firstValueFrom(this.http.get(url, { responseType: 'blob' }));
    this.objectUrl = URL.createObjectURL(blob);
    return this.objectUrl;
  }

  private async renderPage(pageNumber: number) {
    if (!this.pdfDoc) return;

    this.renderedPage.set(null);
    const page = await this.pdfDoc.getPage(pageNumber);
    const viewport = page.getViewport({ scale: 2.0 });
    const canvas = this.canvas().nativeElement;
    const context = canvas.getContext('2d');

    if (!context) return;

    canvas.height = viewport.height;
    canvas.width = viewport.width;
    this.canvasDimensions.set({
      width: viewport.width,
      height: viewport.height,
    });
    this.pageContentBounds.set(await this.resolvePageContentBounds(page, viewport));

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

    if (this.isFirstRender) {
      this.isFirstRender = false;
      // Use setTimeout to ensure the container is fully rendered and measured
      setTimeout(() => this.fitToWidth(), 0);
    }

    this.renderedPage.set(pageNumber);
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

  protected zoomOut() {
    this.setZoom(this.zoom() - 0.25);
  }

  protected zoomIn() {
    this.setZoom(this.zoom() + 0.25);
  }

  protected resetZoom() {
    this.fitToWidth();
  }

  protected fitToWidth() {
    const container = this.scrollContainer().nativeElement;
    const { width } = this.canvasDimensions();
    // Assuming a small padding and scrollbar space (e.g., 20px)
    if (container.clientWidth > 0 && width > 0) {
      const targetZoom = (container.clientWidth - 32) / width;
      this.setZoom(targetZoom);
    } else {
      // Scale 2.0 viewport means 0.5 is 100% natural resolution
      this.setZoom(0.5);
    }
  }

  protected toggleBoundingBoxes() {
    this.showBoundingBoxes.update((showBoundingBoxes) => !showBoundingBoxes);
  }

  protected onMouseDown(event: MouseEvent) {
    const container = this.scrollContainer().nativeElement;
    this.isDragging.set(true);
    this.startX.set(event.pageX - container.offsetLeft);
    this.startY.set(event.pageY - container.offsetTop);
    this.scrollLeft.set(container.scrollLeft);
    this.scrollTop.set(container.scrollTop);
  }

  protected onMouseMove(event: MouseEvent) {
    if (!this.isDragging()) return;

    event.preventDefault();
    const container = this.scrollContainer().nativeElement;
    const x = event.pageX - container.offsetLeft;
    const y = event.pageY - container.offsetTop;
    const walkX = x - this.startX();
    const walkY = y - this.startY();

    container.scrollLeft = this.scrollLeft() - walkX;
    container.scrollTop = this.scrollTop() - walkY;
  }

  protected onMouseUp() {
    this.isDragging.set(false);
  }

  protected onWheel(event: WheelEvent) {
    if (event.ctrlKey) {
      event.preventDefault();
      const delta = event.deltaY > 0 ? -0.25 : 0.25;
      this.setZoom(this.zoom() + delta);
    }
  }

  private autoFocusBoundingBox(bounds: PdfViewerNormalizedBounds) {
    const bufferedBounds = this.expandBoundsForFocus(bounds);
    this.centerBoundsInViewport(bufferedBounds, this.zoom());
  }

  private expandBoundsForFocus(bounds: PdfViewerNormalizedBounds): PdfViewerNormalizedBounds {
    const horizontalPadding = Math.max(
      bounds.width * PdfViewer.horizontalFocusPadding,
      PdfViewer.minHorizontalFocusPadding,
    );
    const verticalPadding = Math.max(
      bounds.height * PdfViewer.verticalFocusPadding,
      PdfViewer.minVerticalFocusPadding,
    );
    const left = Math.max(0, bounds.left - horizontalPadding);
    const top = Math.max(0, bounds.top - verticalPadding);
    const right = Math.min(1, bounds.left + bounds.width + horizontalPadding);
    const bottom = Math.min(1, bounds.top + bounds.height + verticalPadding);

    return {
      left,
      top,
      width: right - left,
      height: bottom - top,
    };
  }

  private centerBoundsInViewport(bounds: PdfViewerNormalizedBounds, zoom: number) {
    this.scheduleViewportAdjustment(() => {
      const container = this.scrollContainer().nativeElement;
      const { width, height } = this.canvasDimensions();
      if (container.clientWidth <= 0 || container.clientHeight <= 0 || width <= 0 || height <= 0) {
        return;
      }

      const centerX = (bounds.left + bounds.width / 2) * width * zoom;
      const centerY = (bounds.top + bounds.height / 2) * height * zoom;
      const scrollLeft = Math.max(0, centerX - container.clientWidth / 2);
      const scrollTop = Math.max(0, centerY - container.clientHeight / 2);

      container.scrollLeft = scrollLeft;
      container.scrollTop = scrollTop;
    });
  }

  private scheduleViewportAdjustment(callback: () => void) {
    setTimeout(() => {
      if (typeof requestAnimationFrame === 'function') {
        requestAnimationFrame(() => requestAnimationFrame(() => callback()));
        return;
      }

      callback();
    }, 0);
  }

  private releaseObjectUrl() {
    if (this.objectUrl) {
      URL.revokeObjectURL(this.objectUrl);
      this.objectUrl = null;
    }
  }

  private async resolvePageContentBounds(
    page: pdfjsLib.PDFPageProxy,
    viewport: pdfjsLib.PageViewport,
  ): Promise<PdfViewerNormalizedBounds | null> {
    const opList = await page.getOperatorList();
    const ops = pdfjsLib.OPS;
    const stack: number[][] = [];
    let transform = [1, 0, 0, 1, 0, 0];
    let largestBounds: PdfViewerNormalizedBounds | null = null;
    let largestArea = 0;

    for (let index = 0; index < opList.fnArray.length; index++) {
      const fn = opList.fnArray[index];
      const args = opList.argsArray[index];

      if (fn === ops.save) {
        stack.push([...transform]);
        continue;
      }

      if (fn === ops.restore) {
        transform = stack.pop() ?? [1, 0, 0, 1, 0, 0];
        continue;
      }

      if (fn === ops.transform && Array.isArray(args) && args.length === 6) {
        transform = this.multiplyTransforms(transform, args);
        continue;
      }

      if (
        fn !== ops.paintImageXObject &&
        fn !== ops.paintInlineImageXObject &&
        fn !== ops.paintImageMaskXObject
      ) {
        continue;
      }

      const bounds = this.toNormalizedBounds(transform, viewport);
      if (!bounds) {
        continue;
      }

      const area = bounds.width * bounds.height;
      if (area <= largestArea) {
        continue;
      }

      largestBounds = bounds;
      largestArea = area;
    }

    if (!largestBounds) {
      return null;
    }

    if (
      largestBounds.width < PdfViewer.minContentBoundsDimension ||
      largestBounds.height < PdfViewer.minContentBoundsDimension
    ) {
      return null;
    }

    return largestBounds;
  }

  private getAutoFocusSignature(
    bbox: PdfViewerBoundingBox,
    rect: PdfViewerNormalizedBounds,
    canvasDimensions: { width: number; height: number },
  ) {
    return [
      bbox.page,
      bbox.x,
      bbox.y,
      bbox.width,
      bbox.height,
      bbox.x1 ?? '',
      bbox.y1 ?? '',
      bbox.x2 ?? '',
      bbox.y2 ?? '',
      rect.left,
      rect.top,
      rect.width,
      rect.height,
      canvasDimensions.width,
      canvasDimensions.height,
    ].join(':');
  }

  private multiplyTransforms(left: number[], right: number[]) {
    const [a1, b1, c1, d1, e1, f1] = left;
    const [a2, b2, c2, d2, e2, f2] = right;

    return [
      a1 * a2 + c1 * b2,
      b1 * a2 + d1 * b2,
      a1 * c2 + c1 * d2,
      b1 * c2 + d1 * d2,
      a1 * e2 + c1 * f2 + e1,
      b1 * e2 + d1 * f2 + f1,
    ];
  }

  private toNormalizedBounds(transform: number[], viewport: pdfjsLib.PageViewport) {
    const corners = [
      this.applyTransform(transform, 0, 0),
      this.applyTransform(transform, 1, 0),
      this.applyTransform(transform, 0, 1),
      this.applyTransform(transform, 1, 1),
    ].map(([x, y]) => viewport.convertToViewportPoint(x, y));

    const xs = corners.map(([x]) => x);
    const ys = corners.map(([, y]) => y);
    const left = Math.max(0, Math.min(...xs) / viewport.width);
    const top = Math.max(0, Math.min(...ys) / viewport.height);
    const right = Math.min(1, Math.max(...xs) / viewport.width);
    const bottom = Math.min(1, Math.max(...ys) / viewport.height);

    if (right <= left || bottom <= top) {
      return null;
    }

    return {
      left,
      top,
      width: right - left,
      height: bottom - top,
    };
  }

  private applyTransform(transform: number[], x: number, y: number) {
    const [a, b, c, d, e, f] = transform;
    return [a * x + c * y + e, b * x + d * y + f] as const;
  }

  private clampZoom(nextZoom: number) {
    return Math.min(this.maxZoom, Math.max(this.minZoom, Math.round(nextZoom * 100) / 100));
  }

  private setZoom(nextZoom: number) {
    this.zoom.set(this.clampZoom(nextZoom));
  }
}
