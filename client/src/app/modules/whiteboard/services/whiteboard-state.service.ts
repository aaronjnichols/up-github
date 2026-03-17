import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { Subject } from 'rxjs';
import { getTextElementPlainText } from '../utils/text-content';
import { LineElementData, TextElementData } from '../viewmodels/element-types';
import { ToolType } from '../viewmodels/tool-types';
import { Viewport, WhiteboardBoard, WhiteboardMember } from '../viewmodels/whiteboard-board';
import { Point, WhiteboardElement } from '../viewmodels/whiteboard-element';
import { WhiteboardSignalRService } from './whiteboard-signalr.service';

@Injectable({ providedIn: 'root' })
export class WhiteboardStateService {
  private readonly signalRService = inject(WhiteboardSignalRService);

  readonly currentBoard = signal<WhiteboardBoard | null>(null);
  readonly isAdmin = computed(() => this.currentBoard()?.currentUserRole === 'Admin');
  readonly elements = signal<WhiteboardElement[]>([]);
  readonly selectedElementIds = signal<Set<string>>(new Set());
  readonly currentTool = signal<ToolType>('select');
  readonly viewport = signal<Viewport>(
    { x: 0, y: 0, zoom: 1.0 },
    {
      equal: (a, b) => a.x === b.x && a.y === b.y && a.zoom === b.zoom,
    },
  );
  readonly snapToGrid = signal<boolean>(true);
  readonly showGrid = signal<boolean>(true);
  readonly gridSize = signal<number>(10);

  readonly viewportChangedLocally$ = new Subject<Viewport>();

  constructor() {
    effect(() => {
      const updatedElement = this.signalRService.elementUpdated();
      if (updatedElement) {
        this.handleRemoteElementUpdate(updatedElement);
      }
    });

    effect(() => {
      const addedElement = this.signalRService.elementAdded();
      if (addedElement) {
        this.handleRemoteElementAdd(addedElement);
      }
    });

    effect(() => {
      const deletedElementId = this.signalRService.elementDeleted();
      if (deletedElementId) {
        this.handleRemoteElementDelete(deletedElementId);
      }
    });

    effect(() => {
      const nameUpdate = this.signalRService.nameUpdated();
      if (nameUpdate && this.currentBoard()?.id === nameUpdate.boardId) {
        this.updateBoardName(nameUpdate.name, true);
        this.signalRService.resetNameUpdated();
      }
    });

    effect(() => {
      const viewportJson = this.signalRService.viewportUpdated();
      if (viewportJson) {
        try {
          const viewport = JSON.parse(viewportJson);
          this.setViewport(viewport, true);
        } catch {
          // Ignore parse errors
        }
      }
    });
  }

  setViewport(viewport: Viewport, isRemote = false): void {
    this.viewport.set(viewport);
    if (!isRemote) {
      this.viewportChangedLocally$.next(viewport);
    }
  }

  updateBoardName(name: string, isRemote = false): void {
    this.currentBoard.update((b) => (b ? { ...b, name } : null));
    if (!isRemote) {
      this.signalRService.sendNameUpdate(name);
    }
  }

  readonly selectedElements = computed(() => {
    const ids = this.selectedElementIds();
    return this.elements().filter((el) => ids.has(el.id));
  });

  readonly selectionBounds = computed(() => {
    const selected = this.selectedElements();
    if (selected.length === 0) return null;

    let minX = Infinity;
    let minY = Infinity;
    let maxX = -Infinity;
    let maxY = -Infinity;

    selected.forEach((el) => {
      minX = Math.min(minX, el.x);
      minY = Math.min(minY, el.y);
      maxX = Math.max(maxX, el.x + el.width);
      maxY = Math.max(maxY, el.y + el.height);
    });

    return { x: minX, y: minY, width: maxX - minX, height: maxY - minY };
  });

  setBoard(board: WhiteboardBoard | null): void {
    this.currentBoard.set(board);
    if (board) {
      try {
        let elements: WhiteboardElement[] = JSON.parse(board.elementsJson);

        // Data Cleanup: Remove accidental 'eraser' elements and fix 0-size text
        elements = elements.filter((el) => (el.type as string) !== 'eraser');
        elements = elements.map((el) => {
          if (el.type === 'line' || el.type === 'arrow') {
            return {
              ...el,
              style: {
                ...el.style,
                lineStyle: el.style.lineStyle ?? 'solid',
                lineType: el.style.lineType ?? 'curved',
                startArrowHead: el.style.startArrowHead ?? 'none',
                endArrowHead: el.style.endArrowHead ?? (el.type === 'arrow' ? 'arrow' : 'none'),
              },
            };
          }
          if ((el.type === 'text' || el.type === 'sticky') && (el.width === 0 || el.height === 0)) {
            return {
              ...el,
              data: {
                ...el.data,
                text: getTextElementPlainText(el.data as TextElementData),
              },
              width: el.width || (el.type === 'text' ? 100 : 150),
              height: el.height || (el.type === 'text' ? 30 : 150),
            };
          }
          if (el.type === 'text' || el.type === 'sticky') {
            return {
              ...el,
              data: {
                ...el.data,
                text: getTextElementPlainText(el.data as TextElementData),
              },
            };
          }
          return el;
        });

        this.elements.set(elements);
      } catch {
        this.elements.set([]);
      }
      this.setViewport(this.parseViewport(board.viewportJson), true);
      this.selectedElementIds.set(new Set());
    } else {
      this.elements.set([]);
      this.selectedElementIds.set(new Set());
    }
  }

  private parseViewport(viewportJson: string | null | undefined): Viewport {
    if (!viewportJson) {
      return { x: 0, y: 0, zoom: 1.0 };
    }

    try {
      const parsed = JSON.parse(viewportJson) as Partial<Viewport>;
      const x = typeof parsed.x === 'number' && Number.isFinite(parsed.x) ? parsed.x : 0;
      const y = typeof parsed.y === 'number' && Number.isFinite(parsed.y) ? parsed.y : 0;
      const zoom =
        typeof parsed.zoom === 'number' && Number.isFinite(parsed.zoom) ? parsed.zoom : 1.0;

      return {
        x,
        y,
        zoom: Math.min(Math.max(zoom, 0.1), 4.0),
      };
    } catch {
      return { x: 0, y: 0, zoom: 1.0 };
    }
  }

  private handleRemoteElementUpdate(element: WhiteboardElement): void {
    this.elements.update((elements) => elements.map((el) => (el.id === element.id ? element : el)));
  }

  private handleRemoteElementAdd(element: WhiteboardElement): void {
    this.elements.update((elements) => {
      if (elements.some((el) => el.id === element.id)) {
        return elements;
      }
      return [...elements, element];
    });
  }

  private handleRemoteElementDelete(elementId: string): void {
    this.elements.update((elements) => elements.filter((el) => el.id !== elementId));
    this.selectedElementIds.update((ids) => {
      const newIds = new Set(ids);
      newIds.delete(elementId);
      return newIds;
    });
  }

  addElement(element: WhiteboardElement): void {
    this.elements.update((elements) => [...elements, element]);
    this.signalRService.sendElementAdd(element);
  }

  updateElement(id: string, updates: Partial<WhiteboardElement>): void {
    this.elements.update((elements) => {
      const index = elements.findIndex((el) => el.id === id);
      if (index === -1) return elements;

      const el = elements[index];
      let changed = false;

      // Type-safe property check
      for (const key in updates) {
        const k = key as keyof WhiteboardElement;
        if (updates[k] !== el[k]) {
          // For nested objects like style or data, we might need a deeper check or just assume change
          // For simplicity in this optimization, we'll treat them as changed if the reference differs
          // but primitive properties (x, y, width, etc) will be checked
          changed = true;
          break;
        }
      }

      if (!changed) return elements;

      const newElements = [...elements];
      newElements[index] = { ...el, ...updates };

      const movedElement = newElements[index];

      if (movedElement) {
        this.signalRService.sendElementUpdateRealtime(movedElement);
        this.signalRService.queueElementUpdateForPersistence(movedElement);
      }

      if (
        movedElement &&
        (updates.x !== undefined ||
          updates.y !== undefined ||
          updates.width !== undefined ||
          updates.height !== undefined ||
          updates.rotation !== undefined)
      ) {
        const withAnchored = this.updateAnchoredArrows(newElements, id);

        // Broadcast changed anchored arrows
        withAnchored.forEach((ael) => {
          if (ael.id !== id) {
            const oldEl = newElements.find((oe) => oe.id === ael.id);
            if (
              oldEl &&
              (oldEl.x !== ael.x ||
                oldEl.y !== ael.y ||
                oldEl.width !== ael.width ||
                oldEl.height !== ael.height)
            ) {
              this.signalRService.sendElementUpdateRealtime(ael);
              this.signalRService.queueElementUpdateForPersistence(ael);
            }
          }
        });

        return withAnchored;
      }

      return newElements;
    });
  }

  private updateAnchoredArrows(
    elements: WhiteboardElement[],
    elementId: string,
  ): WhiteboardElement[] {
    // This is simple: find any element of type 'line' or 'arrow' that has an anchor to elementId
    return elements.map((el) => {
      if (el.type !== 'line' && el.type !== 'arrow') {
        return el;
      }

      const data = el.data as LineElementData;
      if (!data.startAnchor && !data.endAnchor) {
        return el;
      }

      let changed = false;

      const startAnchor = data.startAnchor;
      const endAnchor = data.endAnchor;

      let currentStart = { x: el.x, y: el.y };
      let currentEnd = { x: el.x + el.width, y: el.y + el.height };

      if (startAnchor && startAnchor.elementId === elementId) {
        const target = elements.find((e) => e.id === elementId);
        if (target) {
          const p = this.calculatePointFromAnchor(target, startAnchor.offsetX, startAnchor.offsetY);
          currentStart = p;
          changed = true;
        }
      }

      if (endAnchor && endAnchor.elementId === elementId) {
        const target = elements.find((e) => e.id === elementId);
        if (target) {
          const p = this.calculatePointFromAnchor(target, endAnchor.offsetX, endAnchor.offsetY);
          currentEnd = p;
          changed = true;
        }
      }

      if (changed) {
        return {
          ...el,
          x: currentStart.x,
          y: currentStart.y,
          width: currentEnd.x - currentStart.x,
          height: currentEnd.y - currentStart.y,
        };
      }

      return el;
    });
  }

  private calculatePointFromAnchor(
    element: WhiteboardElement,
    offsetX: number,
    offsetY: number,
  ): Point {
    const rad = (element.rotation * Math.PI) / 180;
    const cos = Math.cos(rad);
    const sin = Math.sin(rad);

    const relX = offsetX * element.width;
    const relY = offsetY * element.height;

    const rotatedX = relX * cos - relY * sin;
    const rotatedY = relX * sin + relY * cos;

    return {
      x: element.x + rotatedX,
      y: element.y + rotatedY,
    };
  }

  removeElement(id: string): void {
    this.elements.update((elements) => {
      // Detach any arrows anchored to this element
      const detached = elements.map((el) => {
        if (el.type !== 'line' && el.type !== 'arrow') return el;
        let changed = false;
        const data = { ...el.data } as LineElementData;
        if (data.startAnchor?.elementId === id) {
          delete data.startAnchor;
          changed = true;
        }
        if (data.endAnchor?.elementId === id) {
          delete data.endAnchor;
          changed = true;
        }
        if (changed) {
          const newEl = { ...el, data };
          this.signalRService.sendElementUpdateRealtime(newEl);
          this.signalRService.queueElementUpdateForPersistence(newEl);
          return newEl;
        }
        return el;
      });
      return detached.filter((el) => el.id !== id);
    });
    this.signalRService.sendElementDelete(id);
    this.selectedElementIds.update((ids) => {
      const newIds = new Set(ids);
      newIds.delete(id);
      return newIds;
    });
  }

  selectElement(id: string, multi = false): void {
    this.selectedElementIds.update((ids) => {
      const newIds = multi ? new Set<string>(ids) : new Set<string>();
      newIds.add(id);
      return newIds;
    });
  }

  setSelection(ids: Iterable<string>): void {
    this.selectedElementIds.set(new Set(ids));
  }

  deselectElement(id: string): void {
    this.selectedElementIds.update((ids) => {
      const newIds = new Set<string>(ids);
      newIds.delete(id);
      return newIds;
    });
  }

  clearSelection(): void {
    this.selectedElementIds.set(new Set());
  }

  flushPendingElementUpdates(): void {
    this.signalRService.flushPendingElementUpdates();
  }

  setTool(tool: ToolType): void {
    this.currentTool.set(tool);
    if (tool !== 'select') {
      this.clearSelection();
    }
  }

  addMemberToState(member: WhiteboardMember): void {
    this.currentBoard.update((b) => {
      if (!b) return null;
      const members = b.members ? [...b.members, member] : [member];
      return { ...b, members };
    });
  }

  removeMemberFromState(email: string): void {
    this.currentBoard.update((b) => {
      if (!b || !b.members) return b;
      const members = b.members.filter((m) => m.user.email !== email);
      return { ...b, members };
    });
  }

  updateMemberRoleInState(email: string, role: string): void {
    this.currentBoard.update((b) => {
      if (!b || !b.members) return b;
      const members = b.members.map((m) => (m.user.email === email ? { ...m, role } : m));
      return { ...b, members };
    });
  }
}
