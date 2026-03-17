import { inject, Injectable, signal } from '@angular/core';
import { LineElementData, TextElementData } from '../viewmodels/element-types';
import { ToolType } from '../viewmodels/tool-types';
import { Point, WhiteboardElement } from '../viewmodels/whiteboard-element';
import {
  CanvasInteractionService,
  ConnectionPreview,
  HandleHit,
} from './canvas-interaction.service';
import { DrawingService } from './drawing.service';
import { HistoryService } from './history.service';
import { TransformService } from './transform.service';
import { WhiteboardStateService } from './whiteboard-state.service';

export type CanvasState = {
  isDragging: boolean;
  isPanning: boolean;
  isErasing: boolean;
  isSelecting: boolean;
  activeHandle: HandleHit | null;
  activeElement: WhiteboardElement | null;
  drawingPoints: Point[];
  elementsBeforeAction: WhiteboardElement[];
  selectionStart: Point | null;
  selectionEnd: Point | null;
  selectionStartIds: string[];
  lastMousePos: Point;
};

export type CursorType =
  | 'default'
  | 'grab'
  | 'grabbing'
  | 'crosshair'
  | 'text'
  | 'cell'
  | 'move'
  | 'nwse-resize'
  | 'nesw-resize';

function shouldReturnToSelectTool(type: WhiteboardElement['type']): boolean {
  return (
    type === 'rectangle' ||
    type === 'ellipse' ||
    type === 'line' ||
    type === 'arrow' ||
    type === 'text' ||
    type === 'sticky'
  );
}

@Injectable({ providedIn: 'root' })
export class CanvasEventHandlerService {
  private readonly stateService = inject(WhiteboardStateService);
  private readonly interactionService = inject(CanvasInteractionService);
  private readonly historyService = inject(HistoryService);
  private readonly drawingService = inject(DrawingService);
  private readonly transformService = inject(TransformService);

  readonly state = signal<CanvasState>({
    isDragging: false,
    isPanning: false,
    isErasing: false,
    isSelecting: false,
    activeHandle: null,
    activeElement: null,
    drawingPoints: [],
    elementsBeforeAction: [],
    selectionStart: null,
    selectionEnd: null,
    selectionStartIds: [],
    lastMousePos: { x: 0, y: 0 },
  });

  readonly hoveredLine = signal<Point | null>(null);
  readonly connectionPreview = signal<ConnectionPreview | null>(null);

  resetState(): void {
    this.state.set({
      isDragging: false,
      isPanning: false,
      isErasing: false,
      isSelecting: false,
      activeHandle: null,
      activeElement: null,
      drawingPoints: [],
      elementsBeforeAction: [],
      selectionStart: null,
      selectionEnd: null,
      selectionStartIds: [],
      lastMousePos: { x: 0, y: 0 },
    });
    this.hoveredLine.set(null);
    this.connectionPreview.set(null);
  }

  handleMouseDown(
    screenPos: Point,
    tool: ToolType,
    spacePressed: boolean,
    button: number,
    altKey: boolean,
    ctrlOrMetaPressed: boolean,
  ): { shouldStartEditing: false } | { shouldStartEditing: true; element: WhiteboardElement } {
    const canvasPos = this.interactionService.screenToCanvas(screenPos);

    this.state.update((s) => ({ ...s, lastMousePos: screenPos }));

    if (tool === 'hand' || button === 1 || (spacePressed && button === 0)) {
      this.state.update((s) => ({ ...s, isPanning: true }));
      this.connectionPreview.set(null);
      return { shouldStartEditing: false };
    }

    if (tool === 'eraser') {
      this.state.update((s) => ({ ...s, isErasing: true }));
      this.connectionPreview.set(null);
      const hit = this.interactionService.hitTest(canvasPos);
      if (hit) {
        this.eraseElement(hit);
      }
      return { shouldStartEditing: false };
    }

    if (tool === 'select') {
      return this.handleSelectToolMouseDown(canvasPos, altKey, ctrlOrMetaPressed);
    }

    const drawingState = this.drawingService.startDrawing(canvasPos, tool, ctrlOrMetaPressed);
    this.state.update((s) => ({
      ...s,
      activeElement: drawingState.activeElement,
      drawingPoints: drawingState.drawingPoints,
    }));
    this.connectionPreview.set(
      tool === 'line' || tool === 'arrow'
        ? this.interactionService.getConnectionPreview(canvasPos, drawingState.activeElement?.id)
        : null,
    );

    return { shouldStartEditing: false };
  }

  private handleSelectToolMouseDown(
    canvasPos: Point,
    altKey: boolean,
    ctrlKey: boolean,
  ): { shouldStartEditing: false } {
    const handleHit = this.interactionService.hitTestHandle(canvasPos);
    if (handleHit) {
      const el = this.stateService.elements().find((e) => e.id === handleHit.elementId);
      this.state.update((s) => ({
        ...s,
        activeHandle: handleHit,
        elementsBeforeAction: el ? [{ ...el }] : [],
      }));
      return { shouldStartEditing: false };
    }

    const hit = this.interactionService.hitTest(canvasPos);
    if (hit) {
      if (altKey && (hit.type === 'line' || hit.type === 'arrow')) {
        this.addElbowToLine(hit, canvasPos);
        return { shouldStartEditing: false };
      }

      const isAlreadySelected = this.stateService.selectedElementIds().has(hit.id);
      if (!isAlreadySelected || ctrlKey) {
        this.stateService.selectElement(hit.id, ctrlKey);
      }
      this.state.update((s) => ({
        ...s,
        isDragging: true,
        elementsBeforeAction: this.stateService.selectedElements().map((el) => ({ ...el })),
      }));
    } else {
      const selectionStartIds = ctrlKey ? Array.from(this.stateService.selectedElementIds()) : [];
      if (!ctrlKey) {
        this.stateService.clearSelection();
      }
      this.state.update((s) => ({
        ...s,
        isSelecting: true,
        selectionStart: canvasPos,
        selectionEnd: canvasPos,
        selectionStartIds,
      }));
    }

    return { shouldStartEditing: false };
  }

  private addElbowToLine(hit: WhiteboardElement, canvasPos: Point): void {
    const data = hit.data as LineElementData;
    const elbows = [...(data.elbows || [])];
    const insertIndex = this.interactionService.findClosestSegment(hit, canvasPos);
    elbows.splice(insertIndex - 1, 0, canvasPos);

    this.stateService.updateElement(hit.id, {
      data: { ...data, elbows },
    });

    this.state.update((s) => ({
      ...s,
      activeHandle: { elementId: hit.id, type: 'elbow', index: insertIndex - 1 },
      elementsBeforeAction: [{ ...hit }],
    }));
  }

  handleDoubleClick(
    screenPos: Point,
  ):
    | { shouldStartEditing: true; element: WhiteboardElement; text: string }
    | { shouldStartEditing: false } {
    const canvasPos = this.interactionService.screenToCanvas(screenPos);

    const handleHit = this.interactionService.hitTestHandle(canvasPos);
    if (handleHit && handleHit.type === 'elbow' && handleHit.index !== undefined) {
      const el = this.stateService.elements().find((e) => e.id === handleHit.elementId);
      if (el) {
        const data = el.data as LineElementData;
        const elbows = [...(data.elbows || [])];
        elbows.splice(handleHit.index, 1);
        this.stateService.updateElement(el.id, {
          data: { ...data, elbows },
        });
        return { shouldStartEditing: false };
      }
    }

    const hit = this.interactionService.hitTest(canvasPos);
    if (hit && (hit.type === 'text' || hit.type === 'sticky')) {
      this.state.update((s) => ({
        ...s,
        elementsBeforeAction: [{ ...hit }],
      }));
      return {
        shouldStartEditing: true,
        element: hit,
        text: (hit.data as TextElementData).text || '',
      };
    }

    return { shouldStartEditing: false };
  }

  handleMouseMove(
    screenPos: Point,
    tool: ToolType,
    spacePressed: boolean,
    shiftPressed: boolean,
    ctrlOrMetaPressed: boolean,
  ): CursorType {
    const canvasPos = this.interactionService.screenToCanvas(screenPos);
    const currentState = this.state();
    const delta = {
      x: screenPos.x - currentState.lastMousePos.x,
      y: screenPos.y - currentState.lastMousePos.y,
    };

    this.state.update((s) => ({ ...s, lastMousePos: screenPos }));

    if (currentState.isPanning) {
      this.connectionPreview.set(null);
      const v = this.stateService.viewport();
      this.stateService.setViewport({
        ...v,
        x: v.x + delta.x,
        y: v.y + delta.y,
      });
      return 'grabbing';
    }

    if (currentState.isErasing) {
      this.connectionPreview.set(null);
      const hit = this.interactionService.hitTest(canvasPos);
      if (hit) {
        this.eraseElement(hit);
      }
      return 'crosshair';
    }

    if (currentState.activeHandle) {
      this.connectionPreview.set(null);
      this.transformService.handleResize(currentState.activeHandle, canvasPos, shiftPressed);
      return this.getResizeCursor(currentState.activeHandle.type);
    }

    if (currentState.isDragging) {
      this.connectionPreview.set(null);
      this.transformService.moveSelectedElements(delta, false);
      return 'move';
    }

    if (currentState.isSelecting) {
      this.connectionPreview.set(null);
      this.state.update((s) => ({ ...s, selectionEnd: canvasPos }));
      this.updateMarqueeSelection(
        currentState.selectionStart,
        canvasPos,
        currentState.selectionStartIds,
      );
      return 'crosshair';
    }

    if (currentState.activeElement) {
      const newPoints = this.drawingService.updateDrawing(
        canvasPos,
        currentState.activeElement,
        currentState.drawingPoints,
        shiftPressed,
        ctrlOrMetaPressed,
      );
      this.state.update((s) => ({ ...s, drawingPoints: newPoints }));
      this.connectionPreview.set(
        currentState.activeElement.type === 'line' || currentState.activeElement.type === 'arrow'
          ? this.interactionService.getConnectionPreview(
              canvasPos,
              currentState.activeElement.id,
              ctrlOrMetaPressed,
            )
          : null,
      );
      return 'crosshair';
    }

    return this.getIdleCursor(tool, canvasPos, screenPos, spacePressed, ctrlOrMetaPressed);
  }

  private getIdleCursor(
    tool: ToolType,
    canvasPos: Point,
    screenPos: Point,
    spacePressed: boolean,
    ctrlOrMetaPressed: boolean,
  ): CursorType {
    if (tool === 'hand' || spacePressed) {
      this.connectionPreview.set(null);
      return 'grab';
    }

    if (tool === 'eraser' || tool === 'pen' || tool === 'rectangle' || tool === 'ellipse') {
      this.connectionPreview.set(null);
      return 'crosshair';
    }

    if (tool === 'line' || tool === 'arrow') {
      this.connectionPreview.set(
        this.interactionService.getConnectionPreview(canvasPos, undefined, ctrlOrMetaPressed),
      );
      return 'crosshair';
    }

    if (tool === 'text') {
      this.connectionPreview.set(null);
      return 'text';
    }

    if (tool === 'sticky') {
      this.connectionPreview.set(null);
      return 'cell';
    }

    if (tool === 'select') {
      this.connectionPreview.set(null);
      const handleHit = this.interactionService.hitTestHandle(canvasPos);
      if (handleHit) {
        this.hoveredLine.set(null);
        return this.getResizeCursor(handleHit.type);
      }

      const hit = this.interactionService.hitTest(canvasPos);
      if (hit && (hit.type === 'line' || hit.type === 'arrow')) {
        this.hoveredLine.set(screenPos);
      } else {
        this.hoveredLine.set(null);
      }

      return hit ? 'move' : 'default';
    }

    this.hoveredLine.set(null);
    this.connectionPreview.set(null);
    return 'default';
  }

  private getResizeCursor(handleType: string): CursorType {
    if (handleType === 'rotation') {
      return 'grab';
    }
    if (handleType === 'top-left' || handleType === 'bottom-right') {
      return 'nwse-resize';
    }
    return 'nesw-resize';
  }

  handleMouseUp():
    | { shouldStartEditing: true; element: WhiteboardElement }
    | { shouldStartEditing: false } {
    const currentState = this.state();

    if (currentState.isPanning) {
      this.state.update((s) => ({ ...s, isPanning: false }));
      this.connectionPreview.set(null);
      return { shouldStartEditing: false };
    }

    if (currentState.isErasing) {
      this.state.update((s) => ({ ...s, isErasing: false }));
      this.connectionPreview.set(null);
      return { shouldStartEditing: false };
    }

    if (currentState.activeHandle) {
      this.transformService.recordResizeAction(
        currentState.activeHandle,
        currentState.elementsBeforeAction,
      );
      this.state.update((s) => ({ ...s, activeHandle: null }));
      this.connectionPreview.set(null);
      return { shouldStartEditing: false };
    }

    if (currentState.isDragging) {
      this.transformService.recordMoveAction(currentState.elementsBeforeAction);
      this.state.update((s) => ({ ...s, isDragging: false }));
      this.connectionPreview.set(null);
      return { shouldStartEditing: false };
    }

    if (currentState.isSelecting) {
      this.state.update((s) => ({
        ...s,
        isSelecting: false,
        selectionStart: null,
        selectionEnd: null,
        selectionStartIds: [],
      }));
      this.connectionPreview.set(null);
      return { shouldStartEditing: false };
    }

    if (currentState.activeElement) {
      this.drawingService.finishDrawing(currentState.activeElement, currentState.drawingPoints);

      // Select newly created element
      const elementId = currentState.activeElement.id;
      if (shouldReturnToSelectTool(currentState.activeElement.type)) {
        this.stateService.setTool('select');
      }
      this.stateService.selectElement(elementId);

      this.state.update((s) => ({
        ...s,
        activeElement: null,
        drawingPoints: [],
      }));
      this.connectionPreview.set(null);

      // Re-read from state to get the finished element (with elbows etc)
      const finishedEl = this.stateService.elements().find((e) => e.id === elementId);

      if (finishedEl && finishedEl.type === 'text') {
        this.state.update((s) => ({
          ...s,
          elementsBeforeAction: [{ ...finishedEl }],
        }));
        return { shouldStartEditing: true, element: finishedEl };
      }
    }

    this.connectionPreview.set(null);
    return { shouldStartEditing: false };
  }

  handleWheel(screenPos: Point, deltaX: number, deltaY: number, ctrlOrMeta: boolean): void {
    if (ctrlOrMeta) {
      const zoomSpeed = 0.001;
      const delta = -deltaY;
      const v = this.stateService.viewport();
      const newZoom = Math.min(Math.max(v.zoom + delta * zoomSpeed, 0.1), 4.0);

      const mouseCanvas = this.interactionService.screenToCanvas(screenPos);

      this.stateService.setViewport({
        x: screenPos.x - mouseCanvas.x * newZoom,
        y: screenPos.y - mouseCanvas.y * newZoom,
        zoom: newZoom,
      });
    } else {
      const v = this.stateService.viewport();
      this.stateService.setViewport({
        ...v,
        x: v.x - deltaX,
        y: v.y - deltaY,
      });
    }
  }

  private eraseElement(el: WhiteboardElement): void {
    const action = {
      type: 'remove' as const,
      elementsBefore: [{ ...el }],
    };
    this.stateService.removeElement(el.id);
    this.historyService.record(action);
  }

  deleteSelected(): void {
    const selected = this.stateService.selectedElements();
    if (selected.length === 0) return;

    const action = {
      type: 'remove' as const,
      elementsBefore: [...selected],
    };
    selected.forEach((el) => this.stateService.removeElement(el.id));
    this.historyService.record(action);
  }

  moveSelected(dx: number, dy: number): void {
    const selected = this.stateService.selectedElements();
    if (selected.length === 0) return;

    const before = selected.map((el) => ({ ...el }));

    selected.forEach((el) => {
      const updates: Partial<WhiteboardElement> = {
        x: el.x + dx,
        y: el.y + dy,
      };

      if (el.type === 'line' || el.type === 'arrow') {
        const data = el.data as LineElementData;
        const updatedElbows = data.elbows?.map((elbow) => ({
          x: elbow.x + dx,
          y: elbow.y + dy,
        }));

        updates.data = {
          ...data,
          startAnchor: undefined,
          endAnchor: undefined,
          elbows: updatedElbows,
        };
      } else if (el.type === 'pen') {
        const data = el.data as { points: Point[] };
        updates.data = {
          ...data,
          points: data.points.map((p) => ({ x: p.x + dx, y: p.y + dy })),
        };
      }

      this.stateService.updateElement(el.id, updates);
    });

    this.transformService.recordMoveAction(before);
  }

  getSelectionBox(): { x: number; y: number; width: number; height: number } | null {
    const currentState = this.state();
    if (!currentState.isSelecting || !currentState.selectionStart || !currentState.selectionEnd) {
      return null;
    }
    return this.normalizeRect(currentState.selectionStart, currentState.selectionEnd);
  }

  private updateMarqueeSelection(
    start: Point | null,
    end: Point,
    selectionStartIds: string[],
  ): void {
    if (!start) {
      return;
    }

    const rect = this.normalizeRect(start, end);
    const selectedIds = new Set(selectionStartIds);

    this.stateService.elements().forEach((element) => {
      const bounds = this.interactionService.getElementBounds(element);
      const fitsWithin =
        bounds.x >= rect.x &&
        bounds.y >= rect.y &&
        bounds.x + bounds.width <= rect.x + rect.width &&
        bounds.y + bounds.height <= rect.y + rect.height;

      if (fitsWithin) {
        selectedIds.add(element.id);
      }
    });

    this.stateService.setSelection(selectedIds);
  }

  private normalizeRect(
    start: Point,
    end: Point,
  ): { x: number; y: number; width: number; height: number } {
    const x = Math.min(start.x, end.x);
    const y = Math.min(start.y, end.y);
    const width = Math.abs(end.x - start.x);
    const height = Math.abs(end.y - start.y);
    return { x, y, width, height };
  }
}
