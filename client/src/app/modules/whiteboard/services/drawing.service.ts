import { inject, Injectable } from '@angular/core';
import {
  AnchorData,
  ElementData,
  LineElementData,
  PenElementData,
  TextElementData,
} from '../viewmodels/element-types';
import { ToolType } from '../viewmodels/tool-types';
import { Point, WhiteboardElement } from '../viewmodels/whiteboard-element';
import { CanvasInteractionService } from './canvas-interaction.service';
import { HistoryService } from './history.service';
import { WhiteboardStateService } from './whiteboard-state.service';

export type DrawingState = {
  activeElement: WhiteboardElement | null;
  drawingPoints: Point[];
};

@Injectable({ providedIn: 'root' })
export class DrawingService {
  private readonly stateService = inject(WhiteboardStateService);
  private readonly interactionService = inject(CanvasInteractionService);
  private readonly historyService = inject(HistoryService);

  startDrawing(canvasPos: Point, tool: ToolType): DrawingState {
    if (tool === 'select' || tool === 'hand' || tool === 'eraser') {
      return { activeElement: null, drawingPoints: [] };
    }

    let startPoint = canvasPos;
    let startAnchor: AnchorData | null = null;

    if (tool === 'line' || tool === 'arrow') {
      const anchor = this.interactionService.findAnchor(canvasPos);
      if (anchor) {
        startPoint = anchor.point;
        startAnchor = {
          elementId: anchor.elementId,
          offsetX: anchor.offsetX,
          offsetY: anchor.offsetY,
        };
      } else {
        startPoint = {
          x: this.interactionService.snapToGrid(canvasPos.x),
          y: this.interactionService.snapToGrid(canvasPos.y),
        };
      }
    } else if (tool === 'pen') {
      startPoint = canvasPos;
    } else {
      startPoint = {
        x: this.interactionService.snapToGrid(canvasPos.x),
        y: this.interactionService.snapToGrid(canvasPos.y),
      };
    }

    const id = crypto.randomUUID();
    const el: WhiteboardElement = {
      id,
      type: tool,
      x: startPoint.x,
      y: startPoint.y,
      width: 1,
      height: 1,
      rotation: 0,
      zIndex: this.stateService.elements().length,
      style: {
        strokeColor: 'var(--color-base-content)',
        fillColor: 'transparent',
        strokeWidth: 2,
        fontSize: 16,
        fontFamily: 'sans-serif',
      },
      data: (tool === 'line' || tool === 'arrow'
        ? { startAnchor: startAnchor ?? undefined }
        : {}) as ElementData,
    };

    if (tool === 'line' || tool === 'arrow') {
      el.style.lineStyle = 'solid';
      el.style.lineType = 'curved';
      el.style.startArrowHead = 'none';
      el.style.endArrowHead = tool === 'arrow' ? 'arrow' : 'none';
    }

    let drawingPoints: Point[] = [];

    if (tool === 'pen') {
      drawingPoints = [canvasPos];
      (el.data as PenElementData).points = [canvasPos];
    } else if (tool === 'sticky') {
      el.width = 150;
      el.height = 150;
      el.style.fillColor = '#fef08a';
      (el.data as TextElementData).text = 'Double click to edit';
    } else if (tool === 'text') {
      el.width = 100;
      el.height = 30;
    }

    this.stateService.addElement(el);

    return { activeElement: el, drawingPoints };
  }

  updateDrawing(
    canvasPos: Point,
    activeElement: WhiteboardElement,
    drawingPoints: Point[],
    shiftPressed: boolean,
  ): Point[] {
    let targetPoint = canvasPos;
    let endAnchor: AnchorData | undefined = undefined;

    if (activeElement.type === 'line' || activeElement.type === 'arrow') {
      const anchor = this.interactionService.findAnchor(canvasPos, activeElement.id);
      if (anchor) {
        targetPoint = anchor.point;
        endAnchor = {
          elementId: anchor.elementId,
          offsetX: anchor.offsetX,
          offsetY: anchor.offsetY,
        };
      } else {
        targetPoint = {
          x: this.interactionService.snapToGrid(canvasPos.x),
          y: this.interactionService.snapToGrid(canvasPos.y),
        };
      }
    } else if (activeElement.type === 'pen') {
      targetPoint = canvasPos;
    } else {
      targetPoint = {
        x: this.interactionService.snapToGrid(canvasPos.x),
        y: this.interactionService.snapToGrid(canvasPos.y),
      };
    }

    if (activeElement.type === 'pen') {
      const newPoints = [...drawingPoints, targetPoint];
      const bounds = this.getPointsBounds(newPoints);
      this.stateService.updateElement(activeElement.id, {
        data: { ...(activeElement.data as PenElementData), points: newPoints },
        x: bounds.x,
        y: bounds.y,
        width: bounds.width,
        height: bounds.height,
      });
      return newPoints;
    }

    let newWidth = targetPoint.x - activeElement.x;
    let newHeight = targetPoint.y - activeElement.y;

    if (shiftPressed && (activeElement.type === 'rectangle' || activeElement.type === 'ellipse')) {
      const size = Math.max(Math.abs(newWidth), Math.abs(newHeight));
      newWidth = newWidth < 0 ? -size : size;
      newHeight = newHeight < 0 ? -size : size;
    }

    const minWidth = activeElement.type === 'text' || activeElement.type === 'sticky' ? 50 : 1;
    const minHeight = activeElement.type === 'text' || activeElement.type === 'sticky' ? 20 : 1;

    this.stateService.updateElement(activeElement.id, {
      data: { ...(activeElement.data as LineElementData), endAnchor },
      width: Math.abs(newWidth) < minWidth ? (newWidth >= 0 ? minWidth : -minWidth) : newWidth,
      height:
        Math.abs(newHeight) < minHeight ? (newHeight >= 0 ? minHeight : -minHeight) : newHeight,
    });

    return drawingPoints;
  }

  finishDrawing(
    activeElement: WhiteboardElement,
    drawingPoints: Point[],
  ): WhiteboardElement | null {
    if (activeElement.type === 'pen') {
      const simplified = this.interactionService.simplifyPath(drawingPoints);
      const bounds = this.getPointsBounds(simplified);
      this.stateService.updateElement(activeElement.id, {
        data: { ...(activeElement.data as PenElementData), points: simplified },
        x: bounds.x,
        y: bounds.y,
        width: bounds.width,
        height: bounds.height,
      });
    }

    const finishedEl = this.stateService.elements().find((e) => e.id === activeElement.id);
    if (finishedEl && (finishedEl.type === 'line' || finishedEl.type === 'arrow')) {
      const midPoint = {
        x: finishedEl.x + finishedEl.width / 2,
        y: finishedEl.y + finishedEl.height / 2,
      };
      this.stateService.updateElement(finishedEl.id, {
        data: { ...(finishedEl.data as LineElementData), elbows: [midPoint] },
      });
    }

    const finalEl = this.stateService.elements().find((e) => e.id === activeElement.id);
    if (finalEl) {
      this.historyService.record({
        type: 'add',
        elementsAfter: [finalEl],
      });
    }

    return finishedEl && finishedEl.type === 'text' ? finishedEl : null;
  }

  private getPointsBounds(points: Point[]): {
    x: number;
    y: number;
    width: number;
    height: number;
  } {
    if (points.length === 0) return { x: 0, y: 0, width: 0, height: 0 };
    let minX = points[0].x;
    let maxX = points[0].x;
    let minY = points[0].y;
    let maxY = points[0].y;

    for (let i = 1; i < points.length; i++) {
      const p = points[i];
      if (p.x < minX) minX = p.x;
      if (p.x > maxX) maxX = p.x;
      if (p.y < minY) minY = p.y;
      if (p.y > maxY) maxY = p.y;
    }

    return { x: minX, y: minY, width: maxX - minX, height: maxY - minY };
  }
}
