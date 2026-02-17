import { inject, Injectable } from '@angular/core';
import { LineElementData } from '../viewmodels/element-types';
import { Point, WhiteboardElement } from '../viewmodels/whiteboard-element';
import { CanvasInteractionService, HandleHit } from './canvas-interaction.service';
import { HistoryService } from './history.service';
import { WhiteboardStateService } from './whiteboard-state.service';

export type TransformResult = {
  hasChanged: boolean;
  label?: string;
};

@Injectable({ providedIn: 'root' })
export class TransformService {
  private readonly stateService = inject(WhiteboardStateService);
  private readonly interactionService = inject(CanvasInteractionService);
  private readonly historyService = inject(HistoryService);

  handleResize(handle: HandleHit, canvasPos: Point, shiftPressed: boolean): void {
    const el = this.stateService.elements().find((e) => e.id === handle.elementId);
    if (!el) return;

    let targetPoint = canvasPos;
    let anchor: { elementId: string; offsetX: number; offsetY: number } | undefined = undefined;

    if (el.type === 'line' || el.type === 'arrow') {
      const foundAnchor = this.interactionService.findAnchor(canvasPos, el.id);
      if (foundAnchor) {
        targetPoint = foundAnchor.point;
        anchor = {
          elementId: foundAnchor.elementId,
          offsetX: foundAnchor.offsetX,
          offsetY: foundAnchor.offsetY,
        };
      } else {
        targetPoint = {
          x: this.interactionService.snapToGrid(canvasPos.x),
          y: this.interactionService.snapToGrid(canvasPos.y),
        };
      }

      this.handleLineResize(el, handle, targetPoint, anchor);
      return;
    }

    targetPoint = {
      x: this.interactionService.snapToGrid(canvasPos.x),
      y: this.interactionService.snapToGrid(canvasPos.y),
    };

    if (handle.type === 'rotation') {
      this.handleRotation(el, targetPoint);
      return;
    }

    this.handleCornerResize(el, handle, targetPoint, shiftPressed);
  }

  private handleLineResize(
    el: WhiteboardElement,
    handle: HandleHit,
    targetPoint: Point,
    anchor?: { elementId: string; offsetX: number; offsetY: number },
  ): void {
    const data = el.data as LineElementData;
    if (handle.type === 'top-left') {
      const worldEnd = this.interactionService.getAnchorPoint(el, el.width, el.height);
      const endX = worldEnd.x;
      const endY = worldEnd.y;
      const newWidth = endX - targetPoint.x;
      const newHeight = endY - targetPoint.y;

      const scaleX = el.width !== 0 ? newWidth / el.width : 1;
      const scaleY = el.height !== 0 ? newHeight / el.height : 1;

      const updatedElbows = data.elbows?.map((elbow) => ({
        x: targetPoint.x + (elbow.x - el.x) * scaleX,
        y: targetPoint.y + (elbow.y - el.y) * scaleY,
      }));

      this.stateService.updateElement(el.id, {
        x: targetPoint.x,
        y: targetPoint.y,
        width: newWidth,
        height: newHeight,
        data: { ...data, startAnchor: anchor, elbows: updatedElbows },
      });
    } else if (handle.type === 'bottom-right') {
      const newWidth = targetPoint.x - el.x;
      const newHeight = targetPoint.y - el.y;

      const scaleX = newWidth / el.width;
      const scaleY = newHeight / el.height;

      const updatedElbows = data.elbows?.map((elbow) => ({
        x: el.x + (elbow.x - el.x) * scaleX,
        y: el.y + (elbow.y - el.y) * scaleY,
      }));

      this.stateService.updateElement(el.id, {
        width: newWidth,
        height: newHeight,
        data: { ...data, endAnchor: anchor, elbows: updatedElbows },
      });
    } else if (handle.type === 'elbow' && handle.index !== undefined) {
      const elbows = [...(data.elbows || [])];
      elbows[handle.index] = targetPoint;
      this.stateService.updateElement(el.id, {
        data: { ...data, elbows },
      });
    }
  }

  private handleRotation(el: WhiteboardElement, targetPoint: Point): void {
    const center = this.interactionService.getAnchorPoint(el, el.width / 2, el.height / 2);
    const centerX = center.x;
    const centerY = center.y;
    const angle = Math.atan2(targetPoint.y - centerY, targetPoint.x - centerX);
    this.stateService.updateElement(el.id, { rotation: (angle * 180) / Math.PI + 90 });
  }

  private handleCornerResize(
    el: WhiteboardElement,
    handle: HandleHit,
    targetPoint: Point,
    shiftPressed: boolean,
  ): void {
    const rad = (el.rotation * Math.PI) / 180;
    const localX =
      (targetPoint.x - el.x) * Math.cos(-rad) - (targetPoint.y - el.y) * Math.sin(-rad);
    const localY =
      (targetPoint.x - el.x) * Math.sin(-rad) + (targetPoint.y - el.y) * Math.cos(-rad);

    const updates: Partial<WhiteboardElement> = {};
    const originalX = el.x;
    const originalY = el.y;
    const originalWidth = el.width;
    const originalHeight = el.height;
    const shouldLockRatio =
      shiftPressed && (el.type === 'rectangle' || el.type === 'ellipse') && originalHeight !== 0;
    const aspectRatio = shouldLockRatio ? Math.abs(originalWidth / originalHeight) : 1;
    let widthCandidate = 0;
    let heightCandidate = 0;

    switch (handle.type) {
      case 'bottom-right':
        widthCandidate = localX;
        heightCandidate = localY;
        break;
      case 'bottom-left':
        widthCandidate = el.width - localX;
        heightCandidate = localY;
        if (widthCandidate !== 10) {
          const dx = el.width - widthCandidate;
          updates.x = el.x + dx * Math.cos(rad);
          updates.y = el.y + dx * Math.sin(rad);
        }
        break;
      case 'top-right':
        widthCandidate = localX;
        heightCandidate = el.height - localY;
        if (heightCandidate !== 10) {
          const dy = el.height - heightCandidate;
          updates.x = el.x - dy * Math.sin(rad);
          updates.y = el.y + dy * Math.cos(rad);
        }
        break;
      case 'top-left':
        widthCandidate = el.width - localX;
        heightCandidate = el.height - localY;
        if (widthCandidate !== 10 || heightCandidate !== 10) {
          const dx = el.width - widthCandidate;
          const dy = el.height - heightCandidate;
          updates.x = el.x + dx * Math.cos(rad) - dy * Math.sin(rad);
          updates.y = el.y + dx * Math.sin(rad) + dy * Math.cos(rad);
        }
        break;
    }

    if (shouldLockRatio) {
      const absWidth = Math.abs(widthCandidate);
      const absHeight = Math.abs(heightCandidate);
      if (absWidth / absHeight > aspectRatio) {
        widthCandidate = Math.sign(widthCandidate) * absHeight * aspectRatio;
      } else {
        heightCandidate = (Math.sign(heightCandidate) * absWidth) / aspectRatio;
      }
    }

    if (handle.type === 'bottom-right') {
      updates.width = Math.max(10, widthCandidate);
      updates.height = Math.max(10, heightCandidate);
    }

    if (handle.type === 'bottom-left') {
      updates.width = Math.max(10, widthCandidate);
      updates.height = Math.max(10, heightCandidate);
      if (updates.width !== 10) {
        const dx = el.width - updates.width;
        updates.x = el.x + dx * Math.cos(rad);
        updates.y = el.y + dx * Math.sin(rad);
      }
    }

    if (handle.type === 'top-right') {
      updates.width = Math.max(10, widthCandidate);
      updates.height = Math.max(10, heightCandidate);
      if (updates.height !== 10) {
        const dy = el.height - updates.height;
        updates.x = el.x - dy * Math.sin(rad);
        updates.y = el.y + dy * Math.cos(rad);
      }
    }

    if (handle.type === 'top-left') {
      updates.width = Math.max(10, widthCandidate);
      updates.height = Math.max(10, heightCandidate);
      if (updates.width !== 10 || updates.height !== 10) {
        const dx = el.width - (updates.width ?? el.width);
        const dy = el.height - (updates.height ?? el.height);
        updates.x = el.x + dx * Math.cos(rad) - dy * Math.sin(rad);
        updates.y = el.y + dx * Math.sin(rad) + dy * Math.cos(rad);
      }
    }

    if (el.type === 'pen') {
      const nextX = updates.x ?? originalX;
      const nextY = updates.y ?? originalY;
      const nextWidth = updates.width ?? originalWidth;
      const nextHeight = updates.height ?? originalHeight;
      const scaleX = originalWidth !== 0 ? nextWidth / originalWidth : 1;
      const scaleY = originalHeight !== 0 ? nextHeight / originalHeight : 1;
      const data = el.data as { points: Point[] };
      updates.data = {
        ...data,
        points: data.points.map((p) => ({
          x: nextX + (p.x - originalX) * scaleX,
          y: nextY + (p.y - originalY) * scaleY,
        })),
      };
    }

    this.stateService.updateElement(el.id, updates);
  }

  moveSelectedElements(delta: Point, snapToGrid = true): void {
    const v = this.stateService.viewport();
    this.stateService.selectedElements().forEach((el) => {
      const newX = el.x + delta.x / v.zoom;
      const newY = el.y + delta.y / v.zoom;

      const updates: Partial<WhiteboardElement> = {
        x: snapToGrid ? this.interactionService.snapToGrid(newX) : newX,
        y: snapToGrid ? this.interactionService.snapToGrid(newY) : newY,
      };

      if (el.type === 'line' || el.type === 'arrow') {
        const data = el.data as LineElementData;
        const actualDeltaX = updates.x! - el.x;
        const actualDeltaY = updates.y! - el.y;

        const updatedElbows = data.elbows?.map((elbow) => ({
          x: elbow.x + actualDeltaX,
          y: elbow.y + actualDeltaY,
        }));

        updates.data = {
          ...data,
          startAnchor: undefined,
          endAnchor: undefined,
          elbows: updatedElbows,
        };
      } else if (el.type === 'pen') {
        const data = el.data as { points: Point[] };
        const actualDeltaX = updates.x! - el.x;
        const actualDeltaY = updates.y! - el.y;
        updates.data = {
          ...data,
          points: data.points.map((p) => ({ x: p.x + actualDeltaX, y: p.y + actualDeltaY })),
        };
      }

      this.stateService.updateElement(el.id, updates);
    });
  }

  recordResizeAction(handle: HandleHit, elementsBefore: WhiteboardElement[]): TransformResult {
    const el = this.stateService.elements().find((e) => e.id === handle.elementId);
    const before = elementsBefore[0];

    const hasChanged =
      el &&
      before &&
      (el.x !== before.x ||
        el.y !== before.y ||
        el.width !== before.width ||
        el.height !== before.height ||
        el.rotation !== before.rotation);

    if (el && hasChanged) {
      this.historyService.record({
        type: 'update',
        label: handle.type === 'rotation' ? 'Rotate' : 'Resize',
        elementsBefore,
        elementsAfter: [{ ...el }],
      });
    }

    return {
      hasChanged: !!hasChanged,
      label: handle.type === 'rotation' ? 'Rotate' : 'Resize',
    };
  }

  recordMoveAction(elementsBefore: WhiteboardElement[]): TransformResult {
    const selected = this.stateService.selectedElements();

    const hasMoved = selected.some((el) => {
      const before = elementsBefore.find((b) => b.id === el.id);
      return before && (before.x !== el.x || before.y !== el.y);
    });

    if (selected.length > 0 && hasMoved) {
      this.historyService.record({
        type: 'update',
        label: `Move ${selected.length > 1 ? selected.length + ' items' : selected[0].type}`,
        elementsBefore,
        elementsAfter: selected.map((el) => ({ ...el })),
      });
    }

    return { hasChanged: hasMoved };
  }
}
