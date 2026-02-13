import {
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  inject,
  input,
  OnDestroy,
  OnInit,
  viewChild,
} from '@angular/core';
import { ThemeSwitcher } from '../../../../services/theme-switcher/theme-switcher';
import { CanvasInteractionService } from '../../services/canvas-interaction.service';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import {
  ImageElementData,
  LineElementData,
  PenElementData,
  TextElementData,
} from '../../viewmodels/element-types';
import { Point, WhiteboardElement } from '../../viewmodels/whiteboard-element';

@Component({
  selector: 'app-canvas-renderer',
  imports: [],
  template: `
    <div class="relative h-full w-full overflow-hidden bg-base-100" #container>
      <canvas #baseCanvas class="absolute inset-0"></canvas>
      <canvas #overlayCanvas class="pointer-events-none absolute inset-0"></canvas>
    </div>
  `,
  styles: [
    `
      :host {
        display: block;
        width: 100%;
        height: 100%;
      }
    `,
  ],
  host: {
    '(window:resize)': 'resize()',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CanvasRenderer implements OnInit, OnDestroy {
  private readonly stateService = inject(WhiteboardStateService);
  private readonly interactionService = inject(CanvasInteractionService);
  private readonly themeSwitcher = inject(ThemeSwitcher);

  readonly editingElementId = input<string | null>(null);

  private readonly container = viewChild.required<ElementRef<HTMLDivElement>>('container');
  private readonly baseCanvas = viewChild.required<ElementRef<HTMLCanvasElement>>('baseCanvas');
  private readonly overlayCanvas =
    viewChild.required<ElementRef<HTMLCanvasElement>>('overlayCanvas');

  private resizeObserver?: ResizeObserver;
  private renderScheduled = false;
  private readonly imageCache = new Map<string, HTMLImageElement>();

  constructor() {
    effect(() => {
      // Re-render when elements or viewport change
      this.stateService.elements();
      this.stateService.viewport();
      this.stateService.showGrid();
      this.stateService.gridSize();
      this.themeSwitcher.selectedTheme();
      this.scheduleRender();
    });

    effect(() => {
      // Re-render overlay when selection changes
      this.stateService.selectedElementIds();
      this.renderOverlay();
    });
  }

  private scheduleRender(): void {
    if (this.renderScheduled) return;
    this.renderScheduled = true;
    requestAnimationFrame(() => {
      this.render();
      this.renderScheduled = false;
    });
  }

  ngOnInit(): void {
    this.resizeObserver = new ResizeObserver(() => {
      this.resize();
    });
    this.resizeObserver.observe(this.container().nativeElement);

    setTimeout(() => this.resize(), 0);
  }

  ngOnDestroy(): void {
    this.resizeObserver?.disconnect();
  }

  resize(): void {
    const cont = this.container().nativeElement;
    const base = this.baseCanvas().nativeElement;
    const overlay = this.overlayCanvas().nativeElement;

    if (!cont || !base || !overlay) return;

    base.width = cont.clientWidth;
    base.height = cont.clientHeight;
    overlay.width = cont.clientWidth;
    overlay.height = cont.clientHeight;

    this.render();
    this.renderOverlay();
  }

  private render(): void {
    const canvas = this.baseCanvas()?.nativeElement;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    ctx.clearRect(0, 0, canvas.width, canvas.height);

    const v = this.stateService.viewport();
    ctx.save();
    ctx.translate(v.x, v.y);
    ctx.scale(v.zoom, v.zoom);

    // Render Grid
    if (this.stateService.showGrid()) {
      this.renderGrid(ctx, canvas.width, canvas.height, v);
    }

    // Render Elements
    this.stateService.elements().forEach((el) => {
      this.renderElement(ctx, el);
    });

    ctx.restore();
  }

  private renderGrid(
    ctx: CanvasRenderingContext2D,
    width: number,
    height: number,
    v: { x: number; y: number; zoom: number },
  ): void {
    const gridSize = this.stateService.gridSize();
    if (gridSize <= 0) return;

    const isDark = document.documentElement.getAttribute('data-theme') === 'dark';
    const gridColor = isDark ? 'rgba(255, 255, 255, 0.08)' : '#e5e7eb';

    ctx.beginPath();
    ctx.strokeStyle = gridColor;
    ctx.lineWidth = 0.5 / v.zoom;

    // Calculate grid range based on viewport
    const startX = Math.floor(-v.x / v.zoom / gridSize) * gridSize;
    const startY = Math.floor(-v.y / v.zoom / gridSize) * gridSize;
    const endX = startX + width / v.zoom + gridSize;
    const endY = startY + height / v.zoom + gridSize;

    for (let x = startX; x <= endX; x += gridSize) {
      ctx.moveTo(x, startY);
      ctx.lineTo(x, endY);
    }
    for (let y = startY; y <= endY; y += gridSize) {
      ctx.moveTo(startX, y);
      ctx.lineTo(endX, y);
    }
    ctx.stroke();
  }

  private resolveColor(color: string | undefined): string {
    if (!color) return 'transparent';
    if (color.startsWith('var(')) {
      const varName = color.substring(4, color.length - 1);
      return getComputedStyle(document.documentElement).getPropertyValue(varName).trim() || '#000';
    }
    return color;
  }

  private renderElement(ctx: CanvasRenderingContext2D, el: WhiteboardElement): void {
    const isEditing = el.id === this.editingElementId();

    ctx.save();
    ctx.translate(el.x, el.y);
    ctx.rotate((el.rotation * Math.PI) / 180);

    ctx.strokeStyle = this.resolveColor(el.style.strokeColor) || '#000';
    ctx.fillStyle = this.resolveColor(el.style.fillColor) || 'transparent';
    ctx.lineWidth = el.style.strokeWidth || 1;

    if (el.style.lineStyle === 'dashed') {
      ctx.setLineDash([10, 5]);
    } else if (el.style.lineStyle === 'dotted') {
      ctx.setLineDash([2, 4]);
    } else {
      ctx.setLineDash([]);
    }

    switch (el.type) {
      case 'rectangle':
        ctx.fillRect(0, 0, el.width, el.height);
        ctx.strokeRect(0, 0, el.width, el.height);
        break;
      case 'ellipse':
        ctx.beginPath();
        ctx.ellipse(el.width / 2, el.height / 2, el.width / 2, el.height / 2, 0, 0, Math.PI * 2);
        ctx.fill();
        ctx.stroke();
        break;
      case 'pen': {
        const data = el.data as PenElementData;
        if (data.points && data.points.length > 1) {
          ctx.beginPath();
          ctx.moveTo(data.points[0].x - el.x, data.points[0].y - el.y);
          for (let i = 1; i < data.points.length; i++) {
            ctx.lineTo(data.points[i].x - el.x, data.points[i].y - el.y);
          }
          ctx.stroke();
        }
        break;
      }
      case 'line':
      case 'arrow':
        this.renderLine(ctx, el);
        break;
      case 'text':
      case 'sticky': {
        const data = el.data as TextElementData;
        if (isEditing) {
          ctx.save();
          ctx.setLineDash([5, 5]);
          ctx.strokeStyle = '#3b82f6';
          ctx.lineWidth = 1;
          ctx.strokeRect(0, 0, el.width, el.height);
          ctx.restore();
        }
        if (el.type === 'sticky') {
          ctx.fillRect(0, 0, el.width, el.height);
          ctx.strokeRect(0, 0, el.width, el.height);
        }
        if (data.text && !isEditing) {
          ctx.fillStyle = this.resolveColor(el.style.strokeColor) || '#000';
          const fontSize = el.style.fontSize || 16;
          ctx.font = `${fontSize}px ${el.style.fontFamily || 'sans-serif'}`;
          ctx.textBaseline = 'top';
          this.wrapText(ctx, data.text, 5, 5, el.width - 10, fontSize);
        }
        break;
      }
      case 'image':
        this.renderImage(ctx, el);
        break;
    }

    ctx.restore();
  }

  private renderImage(ctx: CanvasRenderingContext2D, el: WhiteboardElement): void {
    const data = el.data as ImageElementData;
    if (!data.src) return;

    const cachedImage = this.imageCache.get(data.src);
    if (!cachedImage) {
      const img = new Image();
      img.onload = () => this.scheduleRender();
      img.src = data.src;
      this.imageCache.set(data.src, img);
      return;
    }

    if (!cachedImage.complete) {
      return;
    }

    ctx.drawImage(cachedImage, 0, 0, el.width, el.height);
  }

  private renderLine(ctx: CanvasRenderingContext2D, el: WhiteboardElement): void {
    const data = el.data as LineElementData;
    const points: Point[] = [{ x: 0, y: 0 }];
    if (data.elbows) {
      points.push(...data.elbows.map((p) => this.interactionService.getLocalPoint(el, p)));
    }
    const worldEnd = { x: el.x + el.width, y: el.y + el.height };
    points.push(this.interactionService.getLocalPoint(el, worldEnd));

    ctx.beginPath();
    if (el.style.lineType === 'curved' && points.length > 2) {
      ctx.moveTo(points[0].x, points[0].y);
      for (let i = 1; i < points.length - 2; i++) {
        const xc = (points[i].x + points[i + 1].x) / 2;
        const yc = (points[i].y + points[i + 1].y) / 2;
        ctx.quadraticCurveTo(points[i].x, points[i].y, xc, yc);
      }
      ctx.quadraticCurveTo(
        points[points.length - 2].x,
        points[points.length - 2].y,
        points[points.length - 1].x,
        points[points.length - 1].y,
      );
    } else if (el.style.lineType === 'orthogonal') {
      ctx.moveTo(points[0].x, points[0].y);
      for (let i = 1; i < points.length; i++) {
        const prev = points[i - 1];
        const curr = points[i];
        ctx.lineTo(curr.x, prev.y);
        ctx.lineTo(curr.x, curr.y);
      }
    } else {
      ctx.moveTo(points[0].x, points[0].y);
      for (let i = 1; i < points.length; i++) {
        ctx.lineTo(points[i].x, points[i].y);
      }
    }
    ctx.stroke();

    // Arrowheads
    const startHead = el.style.startArrowHead || (el.type === 'arrow' ? 'none' : 'none');
    const endHead = el.style.endArrowHead || (el.type === 'arrow' ? 'arrow' : 'none');

    if (startHead !== 'none') {
      const p1 = points[0];
      const p2 = points[1];
      const angle = Math.atan2(p2.y - p1.y, p2.x - p1.x);
      this.renderArrowHead(ctx, p1.x, p1.y, angle, startHead);
    }

    if (endHead !== 'none') {
      const p1 = points[points.length - 1];
      const p2 = points[points.length - 2];
      const angle = Math.atan2(p2.y - p1.y, p2.x - p1.x);
      this.renderArrowHead(ctx, p1.x, p1.y, angle, endHead);
    }
  }

  private renderArrowHead(
    ctx: CanvasRenderingContext2D,
    x: number,
    y: number,
    angle: number,
    type: string,
  ): void {
    const size = 12;
    ctx.save();
    ctx.translate(x, y);
    ctx.rotate(angle);
    ctx.beginPath();

    switch (type) {
      case 'arrow':
        ctx.moveTo(0, 0);
        ctx.lineTo(size, size / 2);
        ctx.lineTo(size, -size / 2);
        ctx.closePath();
        ctx.fillStyle = ctx.strokeStyle;
        ctx.fill();
        break;
      case 'hollow-arrow':
        ctx.moveTo(0, 0);
        ctx.lineTo(size, size / 2);
        ctx.lineTo(size, -size / 2);
        ctx.closePath();
        ctx.fillStyle = ctx.canvas.parentElement?.style.backgroundColor || '#fff';
        ctx.fill();
        ctx.stroke();
        break;
      case 'dot':
        ctx.arc(size / 2, 0, size / 2, 0, Math.PI * 2);
        ctx.fillStyle = ctx.strokeStyle;
        ctx.fill();
        break;
      case 'square':
        ctx.rect(0, -size / 2, size, size);
        ctx.fillStyle = ctx.strokeStyle;
        ctx.fill();
        break;
    }

    ctx.restore();
  }

  private wrapText(
    ctx: CanvasRenderingContext2D,
    text: string,
    x: number,
    y: number,
    maxWidth: number,
    lineHeight: number,
  ): void {
    const lines = text.split('\n');
    let currentY = y;
    for (const line of lines) {
      const words = line.split(' ');
      let currentLine = '';
      for (const word of words) {
        const testLine = currentLine + word + ' ';
        const metrics = ctx.measureText(testLine);
        if (metrics.width > maxWidth && currentLine.length > 0) {
          ctx.fillText(currentLine, x, currentY);
          currentLine = word + ' ';
          currentY += lineHeight;
        } else {
          currentLine = testLine;
        }
      }
      ctx.fillText(currentLine, x, currentY);
      currentY += lineHeight;
    }
  }

  private renderOverlay(): void {
    const canvas = this.overlayCanvas()?.nativeElement;
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    ctx.clearRect(0, 0, canvas.width, canvas.height);

    const selected = this.stateService.selectedElements();
    if (selected.length === 0) return;

    const v = this.stateService.viewport();
    ctx.save();
    ctx.translate(v.x, v.y);
    ctx.scale(v.zoom, v.zoom);

    ctx.strokeStyle = '#3b82f6'; // blue-500
    ctx.lineWidth = 1 / v.zoom;
    ctx.setLineDash([5 / v.zoom, 5 / v.zoom]);

    selected.forEach((el) => {
      ctx.save();
      const s = 8 / v.zoom; // handle size

      if (el.type === 'line' || el.type === 'arrow') {
        const data = el.data as LineElementData;
        ctx.setLineDash([]);
        ctx.fillStyle = '#3b82f6';
        ctx.strokeStyle = '#3b82f6';

        const worldPoints: Point[] = [this.interactionService.getAnchorPoint(el, 0, 0)];
        if (data.elbows) {
          worldPoints.push(...data.elbows);
        }
        worldPoints.push(this.interactionService.getAnchorPoint(el, el.width, el.height));

        const padding = 4 / v.zoom;
        const arrowHeadLength = 12;
        const hasStartArrow = Boolean(
          el.style.startArrowHead && el.style.startArrowHead !== 'none',
        );
        const hasEndArrow = Boolean(el.style.endArrowHead && el.style.endArrowHead !== 'none');
        const segments = this.buildLineSegments(
          worldPoints,
          hasStartArrow,
          hasEndArrow,
          arrowHeadLength,
        );

        ctx.setLineDash([5 / v.zoom, 5 / v.zoom]);
        segments.forEach((segment) => this.drawLineSegmentBounds(ctx, segment, padding));

        ctx.setLineDash([]);
        ctx.beginPath();
        worldPoints.forEach((point, index) => {
          if (index === 0) {
            ctx.moveTo(point.x, point.y);
          } else {
            ctx.lineTo(point.x, point.y);
          }
        });
        ctx.stroke();

        worldPoints.forEach((point) => {
          ctx.beginPath();
          ctx.arc(point.x, point.y, s / 2, 0, Math.PI * 2);
          ctx.fill();
        });
      } else {
        ctx.translate(el.x, el.y);
        ctx.rotate((el.rotation * Math.PI) / 180);

        // Selection box
        ctx.strokeRect(-2 / v.zoom, -2 / v.zoom, el.width + 4 / v.zoom, el.height + 4 / v.zoom);

        // Resize Handles (4 corners)
        ctx.setLineDash([]);
        ctx.fillStyle = '#3b82f6';

        // Top-left
        ctx.fillRect(-s / 2, -s / 2, s, s);
        // Top-right
        ctx.fillRect(el.width - s / 2, -s / 2, s, s);
        // Bottom-left
        ctx.fillRect(-s / 2, el.height - s / 2, s, s);
        // Bottom-right
        ctx.fillRect(el.width - s / 2, el.height - s / 2, s, s);

        // Rotation Handle
        ctx.beginPath();
        ctx.moveTo(el.width / 2, -2 / v.zoom);
        ctx.lineTo(el.width / 2, -30 / v.zoom);
        ctx.stroke();
        const rs = s * 1.2; // Rotation handle slightly larger
        ctx.fillRect(el.width / 2 - rs / 2, -30 / v.zoom - rs / 2, rs, rs);
      }

      ctx.restore();
    });

    ctx.restore();
  }

  private buildLineSegments(
    worldPoints: Point[],
    hasStartArrow: boolean,
    hasEndArrow: boolean,
    arrowHeadLength: number,
  ): { start: Point; end: Point; extendStart: number; extendEnd: number }[] {
    const segments: { start: Point; end: Point; extendStart: number; extendEnd: number }[] = [];
    for (let i = 1; i < worldPoints.length; i++) {
      const isFirst = i === 1;
      const isLast = i === worldPoints.length - 1;
      segments.push({
        start: worldPoints[i - 1],
        end: worldPoints[i],
        extendStart: isFirst && hasStartArrow ? arrowHeadLength : 0,
        extendEnd: isLast && hasEndArrow ? arrowHeadLength : 0,
      });
    }
    return segments;
  }

  private drawLineSegmentBounds(
    ctx: CanvasRenderingContext2D,
    segment: { start: Point; end: Point; extendStart: number; extendEnd: number },
    padding: number,
  ): void {
    const dx = segment.end.x - segment.start.x;
    const dy = segment.end.y - segment.start.y;
    const length = Math.hypot(dx, dy);
    if (length === 0) return;

    const unitX = dx / length;
    const unitY = dy / length;

    let start = segment.start;
    let end = segment.end;

    if (segment.extendStart) {
      start = {
        x: start.x - unitX * segment.extendStart,
        y: start.y - unitY * segment.extendStart,
      };
    }

    if (segment.extendEnd) {
      end = {
        x: end.x + unitX * segment.extendEnd,
        y: end.y + unitY * segment.extendEnd,
      };
    }

    const paddedDx = end.x - start.x;
    const paddedDy = end.y - start.y;
    const paddedLength = Math.hypot(paddedDx, paddedDy);
    if (paddedLength === 0) return;

    const angle = Math.atan2(paddedDy, paddedDx);
    const midX = (start.x + end.x) / 2;
    const midY = (start.y + end.y) / 2;

    ctx.save();
    ctx.translate(midX, midY);
    ctx.rotate(angle);
    ctx.strokeRect(-paddedLength / 2 - padding, -padding, paddedLength + padding * 2, padding * 2);
    ctx.restore();
  }
}
