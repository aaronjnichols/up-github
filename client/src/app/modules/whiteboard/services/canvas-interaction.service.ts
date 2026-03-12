import { inject, Injectable } from '@angular/core';
import simplify from 'simplify-js';
import { LineElementData, PenElementData } from '../viewmodels/element-types';
import { Point, WhiteboardElement } from '../viewmodels/whiteboard-element';
import { WhiteboardStateService } from './whiteboard-state.service';

export type HandleType =
  | 'top-left'
  | 'top-right'
  | 'bottom-left'
  | 'bottom-right'
  | 'rotation'
  | 'elbow';

export type HandleHit = {
  elementId: string;
  type: HandleType;
  index?: number;
};

export type AnchorCandidate = {
  elementId: string;
  offsetX: number;
  offsetY: number;
  point: Point;
};

export type ConnectionPreview = {
  elementId: string;
  anchors: AnchorCandidate[];
  activeAnchor: AnchorCandidate | null;
};

@Injectable({ providedIn: 'root' })
export class CanvasInteractionService {
  private readonly stateService = inject(WhiteboardStateService);

  screenToCanvas(point: Point): Point {
    const v = this.stateService.viewport();
    return {
      x: (point.x - v.x) / v.zoom,
      y: (point.y - v.y) / v.zoom,
    };
  }

  canvasToScreen(point: Point): Point {
    const v = this.stateService.viewport();
    return {
      x: point.x * v.zoom + v.x,
      y: point.y * v.zoom + v.y,
    };
  }

  snapToGrid(val: number): number {
    if (!this.stateService.snapToGrid()) return val;
    const grid = this.stateService.gridSize();
    return Math.round(val / grid) * grid;
  }

  getAnchorPoint(element: WhiteboardElement, localOffsetX: number, localOffsetY: number): Point {
    const rad = (element.rotation * Math.PI) / 180;
    const cos = Math.cos(rad);
    const sin = Math.sin(rad);

    const relX = localOffsetX;
    const relY = localOffsetY;

    const rotatedX = relX * cos - relY * sin;
    const rotatedY = relX * sin + relY * cos;

    return {
      x: element.x + rotatedX,
      y: element.y + rotatedY,
    };
  }

  getLocalPoint(element: WhiteboardElement, worldPoint: Point): Point {
    const rad = (-element.rotation * Math.PI) / 180;
    const cos = Math.cos(rad);
    const sin = Math.sin(rad);

    const relX = worldPoint.x - element.x;
    const relY = worldPoint.y - element.y;

    return {
      x: relX * cos - relY * sin,
      y: relX * sin + relY * cos,
    };
  }

  findAnchor(p: Point, excludeId?: string): AnchorCandidate | null {
    const elements = this.getConnectableElements(excludeId);
    const snapDistance = 20;

    for (let i = elements.length - 1; i >= 0; i--) {
      const el = elements[i];
      for (const anchor of this.getAnchorCandidates(el)) {
        const dist = Math.sqrt((anchor.point.x - p.x) ** 2 + (anchor.point.y - p.y) ** 2);
        if (dist < snapDistance) {
          return anchor;
        }
      }
    }
    return null;
  }

  getConnectionPreview(
    point: Point,
    excludeId?: string,
    disableSnapping = false,
  ): ConnectionPreview | null {
    const target = this.getConnectableElements(excludeId)
      .slice()
      .reverse()
      .find((element) => this.isPointInElement(point, element));

    if (!target) {
      return null;
    }

    const anchors = this.getAnchorCandidates(target);
    const activeAnchor = disableSnapping
      ? null
      : (anchors.find((anchor) => {
          const dx = anchor.point.x - point.x;
          const dy = anchor.point.y - point.y;
          return Math.sqrt(dx * dx + dy * dy) < 20;
        }) ?? null);

    return {
      elementId: target.id,
      anchors,
      activeAnchor,
    };
  }

  getAnchorCandidates(element: WhiteboardElement): AnchorCandidate[] {
    return [
      { offsetX: 0.5, offsetY: 0 },
      { offsetX: 0.5, offsetY: 1 },
      { offsetX: 0, offsetY: 0.5 },
      { offsetX: 1, offsetY: 0.5 },
      { offsetX: 0.5, offsetY: 0.5 },
    ].map((anchor) => ({
      elementId: element.id,
      offsetX: anchor.offsetX,
      offsetY: anchor.offsetY,
      point: this.getAnchorPoint(
        element,
        anchor.offsetX * element.width,
        anchor.offsetY * element.height,
      ),
    }));
  }

  hitTestHandle(point: Point): HandleHit | null {
    const selected = this.stateService.selectedElements();
    const zoom = this.stateService.viewport().zoom;
    const handleSize = 12 / zoom;

    for (const el of selected) {
      if (el.type === 'line' || el.type === 'arrow') {
        const data = el.data as LineElementData;
        // Start handle
        const startPoint = this.getAnchorPoint(el, 0, 0);
        if (
          Math.sqrt((point.x - startPoint.x) ** 2 + (point.y - startPoint.y) ** 2) <= handleSize
        ) {
          return { elementId: el.id, type: 'top-left' };
        }
        // End handle
        const endPoint = this.getAnchorPoint(el, el.width, el.height);
        if (Math.sqrt((point.x - endPoint.x) ** 2 + (point.y - endPoint.y) ** 2) <= handleSize) {
          return { elementId: el.id, type: 'bottom-right' };
        }
        // Elbow handles
        if (data.elbows) {
          for (let i = 0; i < data.elbows.length; i++) {
            const elbow = data.elbows[i];
            if (Math.sqrt((point.x - elbow.x) ** 2 + (point.y - elbow.y) ** 2) <= handleSize) {
              return { elementId: el.id, type: 'elbow', index: i };
            }
          }
        }
        continue;
      }

      const rad = (el.rotation * Math.PI) / 180;
      const cos = Math.cos(rad);
      const sin = Math.sin(rad);

      const handles: { type: HandleType; x: number; y: number }[] = [
        { type: 'top-left', x: 0, y: 0 },
        { type: 'top-right', x: el.width, y: 0 },
        { type: 'bottom-left', x: 0, y: el.height },
        { type: 'bottom-right', x: el.width, y: el.height },
      ];

      for (const h of handles) {
        let hx = el.x + h.x;
        let hy = el.y + h.y;

        if (el.rotation !== 0) {
          const relX = h.x;
          const relY = h.y;
          hx = el.x + relX * cos - relY * sin;
          hy = el.y + relX * sin + relY * cos;
        }

        if (Math.abs(point.x - hx) <= handleSize / 2 && Math.abs(point.y - hy) <= handleSize / 2) {
          return { elementId: el.id, type: h.type };
        }
      }

      // Check rotation handle
      const rx = el.width / 2;
      const ry = -30 / zoom;
      const rotX = el.x + rx * cos - ry * sin;
      const rotY = el.y + rx * sin + ry * cos;

      const rotHitSize = handleSize * 1.5; // Make rotation hit target larger
      if (
        Math.abs(point.x - rotX) <= rotHitSize / 2 &&
        Math.abs(point.y - rotY) <= rotHitSize / 2
      ) {
        return { elementId: el.id, type: 'rotation' };
      }
    }
    return null;
  }

  hitTest(point: Point): WhiteboardElement | null {
    const elements = this.stateService.elements();
    for (let i = elements.length - 1; i >= 0; i--) {
      const el = elements[i];
      // Skip invisible utility elements like the accidental 'eraser' type
      if ((el.type as string) === 'eraser') continue;

      if (this.isPointInElement(point, el)) {
        return el;
      }
    }
    return null;
  }

  getElementBounds(el: WhiteboardElement): { x: number; y: number; width: number; height: number } {
    if (el.type === 'line' || el.type === 'arrow') {
      const data = el.data as LineElementData;
      const points: Point[] = [this.getAnchorPoint(el, 0, 0)];
      if (data.elbows) {
        points.push(...data.elbows);
      }
      points.push(this.getAnchorPoint(el, el.width, el.height));
      return this.getBoundsFromPoints(points);
    }

    if (el.type === 'pen') {
      const data = el.data as PenElementData;
      if (data.points?.length) {
        return this.getBoundsFromPoints(data.points);
      }
    }

    if (el.rotation === 0) {
      const left = Math.min(el.x, el.x + el.width);
      const right = Math.max(el.x, el.x + el.width);
      const top = Math.min(el.y, el.y + el.height);
      const bottom = Math.max(el.y, el.y + el.height);
      return { x: left, y: top, width: right - left, height: bottom - top };
    }

    return this.getBoundsFromPoints([
      this.getAnchorPoint(el, 0, 0),
      this.getAnchorPoint(el, el.width, 0),
      this.getAnchorPoint(el, 0, el.height),
      this.getAnchorPoint(el, el.width, el.height),
    ]);
  }

  private isPointInElement(p: Point, el: WhiteboardElement): boolean {
    if (el.type === 'line' || el.type === 'arrow') {
      const data = el.data as LineElementData;
      const points: Point[] = [this.getAnchorPoint(el, 0, 0)];
      if (data.elbows) {
        points.push(...data.elbows);
      }
      points.push(this.getAnchorPoint(el, el.width, el.height));

      const threshold = 10 / this.stateService.viewport().zoom;

      for (let i = 0; i < points.length - 1; i++) {
        const p1 = points[i];
        const p2 = points[i + 1];
        if (this.distToSegment(p, p1, p2) <= threshold) {
          return true;
        }
      }
      return false;
    }

    if (el.type === 'pen') {
      const data = el.data as PenElementData;
      if (!data.points || data.points.length < 2) return false;

      const threshold = 15 / this.stateService.viewport().zoom;

      for (let i = 0; i < data.points.length - 1; i++) {
        const p1 = data.points[i];
        const p2 = data.points[i + 1];
        if (this.distToSegment(p, p1, p2) <= threshold) {
          return true;
        }
      }
      return false;
    }

    const rad = (-el.rotation * Math.PI) / 180;
    const cos = Math.cos(rad);
    const sin = Math.sin(rad);

    const relX = p.x - el.x;
    const relY = p.y - el.y;

    const localX = relX * cos - relY * sin;
    const localY = relX * sin + relY * cos;

    const padding = el.type === 'text' ? 10 : 0;
    const left = Math.min(0, el.width) - padding;
    const right = Math.max(0, el.width) + padding;
    const top = Math.min(0, el.height) - padding;
    const bottom = Math.max(0, el.height) + padding;

    return localX >= left && localX <= right && localY >= top && localY <= bottom;
  }

  private distToSegment(p: Point, v: Point, w: Point): number {
    const l2 = (v.x - w.x) ** 2 + (v.y - w.y) ** 2;
    if (l2 === 0) return Math.sqrt((p.x - v.x) ** 2 + (p.y - v.y) ** 2);
    let t = ((p.x - v.x) * (w.x - v.x) + (p.y - v.y) * (w.y - v.y)) / l2;
    t = Math.max(0, Math.min(1, t));
    return Math.sqrt((p.x - (v.x + t * (w.x - v.x))) ** 2 + (p.y - (v.y + t * (w.y - v.y))) ** 2);
  }

  private getBoundsFromPoints(points: Point[]): {
    x: number;
    y: number;
    width: number;
    height: number;
  } {
    let minX = Infinity;
    let minY = Infinity;
    let maxX = -Infinity;
    let maxY = -Infinity;

    points.forEach((point) => {
      minX = Math.min(minX, point.x);
      minY = Math.min(minY, point.y);
      maxX = Math.max(maxX, point.x);
      maxY = Math.max(maxY, point.y);
    });

    return {
      x: minX,
      y: minY,
      width: maxX - minX,
      height: maxY - minY,
    };
  }

  findClosestSegment(el: WhiteboardElement, p: Point): number {
    const data = el.data as LineElementData;
    const points: Point[] = [this.getAnchorPoint(el, 0, 0)];
    if (data.elbows) {
      points.push(...data.elbows);
    }
    points.push(this.getAnchorPoint(el, el.width, el.height));

    let minDist = Infinity;
    let index = 0;

    for (let i = 0; i < points.length - 1; i++) {
      const d = this.distToSegment(p, points[i], points[i + 1]);
      if (d < minDist) {
        minDist = d;
        index = i + 1;
      }
    }
    return index;
  }

  simplifyPath(points: Point[]): Point[] {
    if (points.length < 3) return points;
    // Map to the format simplify-js expects (x, y properties)
    return simplify(points, 1, true) as Point[];
  }

  private getConnectableElements(excludeId?: string): WhiteboardElement[] {
    return this.stateService
      .elements()
      .filter(
        (element) =>
          element.id !== excludeId &&
          element.type !== 'line' &&
          element.type !== 'arrow' &&
          element.type !== 'pen',
      );
  }
}
