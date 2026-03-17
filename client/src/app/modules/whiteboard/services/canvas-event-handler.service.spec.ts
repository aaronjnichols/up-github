import { signal, WritableSignal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Mock } from 'vitest';
import { Viewport } from '../viewmodels/whiteboard-board';
import { WhiteboardElement } from '../viewmodels/whiteboard-element';
import { CanvasEventHandlerService } from './canvas-event-handler.service';
import { CanvasInteractionService } from './canvas-interaction.service';
import { DrawingService } from './drawing.service';
import { HistoryService } from './history.service';
import { TransformService } from './transform.service';
import { WhiteboardStateService } from './whiteboard-state.service';

describe('CanvasEventHandlerService', () => {
  let service: CanvasEventHandlerService;
  let stateServiceSpy: Partial<WhiteboardStateService>;
  let interactionServiceSpy: Partial<CanvasInteractionService>;
  let drawingServiceSpy: Partial<DrawingService>;
  let transformServiceSpy: Partial<TransformService>;
  let elements: WritableSignal<WhiteboardElement[]>;
  let selectedElementIds: WritableSignal<Set<string>>;
  let selectedElements: WritableSignal<WhiteboardElement[]>;

  beforeEach(() => {
    elements = signal<WhiteboardElement[]>([]);
    selectedElementIds = signal(new Set<string>());
    selectedElements = signal<WhiteboardElement[]>([]);

    stateServiceSpy = {
      elements,
      currentTool: signal('select'),
      selectedElementIds,
      selectedElements,
      viewport: signal({ x: 0, y: 0, zoom: 1 }),
      selectElement: vi.fn((id: string, multi = false) => {
        const nextIds = multi ? new Set(selectedElementIds()) : new Set<string>();
        nextIds.add(id);
        selectedElementIds.set(nextIds);
        selectedElements.set(elements().filter((element) => nextIds.has(element.id)));
      }),
      setSelection: vi.fn((ids: Iterable<string>) => {
        const nextIds = new Set(ids);
        selectedElementIds.set(nextIds);
        selectedElements.set(elements().filter((element) => nextIds.has(element.id)));
      }),
      clearSelection: vi.fn(() => {
        selectedElementIds.set(new Set());
        selectedElements.set([]);
      }),
      setTool: vi.fn(),
      setViewport: vi.fn((v: Viewport) =>
        (stateServiceSpy.viewport as WritableSignal<Viewport>).set(v),
      ),
    };

    interactionServiceSpy = {
      screenToCanvas: vi.fn((p) => p),
      hitTest: vi.fn().mockReturnValue(null),
      hitTestHandle: vi.fn().mockReturnValue(null),
      getConnectionPreview: vi.fn().mockReturnValue(null),
      getElementBounds: vi.fn((element: WhiteboardElement) => ({
        x: element.x,
        y: element.y,
        width: element.width,
        height: element.height,
      })),
    };

    drawingServiceSpy = {
      startDrawing: vi.fn().mockReturnValue({ activeElement: null, drawingPoints: [] }),
      updateDrawing: vi.fn().mockReturnValue([]),
      finishDrawing: vi.fn().mockReturnValue(null),
    };

    transformServiceSpy = {
      handleResize: vi.fn(),
      moveSelectedElements: vi.fn(),
      recordResizeAction: vi.fn(),
      recordMoveAction: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        CanvasEventHandlerService,
        { provide: WhiteboardStateService, useValue: stateServiceSpy },
        { provide: CanvasInteractionService, useValue: interactionServiceSpy },
        { provide: DrawingService, useValue: drawingServiceSpy },
        { provide: TransformService, useValue: transformServiceSpy },
        { provide: HistoryService, useValue: {} },
      ],
    });

    service = TestBed.inject(CanvasEventHandlerService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should handle panning on mouse down with hand tool', () => {
    service.handleMouseDown({ x: 0, y: 0 }, 'hand', false, 0, false, false);
    expect(service.state().isPanning).toBe(true);
  });

  it('should handle panning on mouse down with space pressed', () => {
    service.handleMouseDown({ x: 0, y: 0 }, 'select', true, 0, false, false);
    expect(service.state().isPanning).toBe(true);
  });

  it('should handle element selection on mouse down', () => {
    const el = {
      id: '1',
      type: 'rectangle',
      x: 0,
      y: 0,
      width: 10,
      height: 10,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 0,
    } as WhiteboardElement;
    elements.set([el]);
    (interactionServiceSpy.hitTest as Mock).mockReturnValue(el);

    service.handleMouseDown({ x: 0, y: 0 }, 'select', false, 0, false, false);

    expect(stateServiceSpy.selectElement).toHaveBeenCalledWith('1', false);
    expect(service.state().isDragging).toBe(true);
  });

  it('should preserve existing multi-selection when dragging a selected element', () => {
    const first = {
      id: '1',
      type: 'rectangle',
      x: 0,
      y: 0,
      width: 10,
      height: 10,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 0,
    } as WhiteboardElement;
    const second = {
      id: '2',
      type: 'rectangle',
      x: 20,
      y: 20,
      width: 10,
      height: 10,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 1,
    } as WhiteboardElement;
    elements.set([first, second]);
    selectedElementIds.set(new Set(['1', '2']));
    selectedElements.set([first, second]);
    (interactionServiceSpy.hitTest as Mock).mockReturnValue(first);

    service.handleMouseDown({ x: 0, y: 0 }, 'select', false, 0, false, false);

    expect(stateServiceSpy.selectElement).not.toHaveBeenCalled();
    expect(service.state().isDragging).toBe(true);
    expect(service.state().elementsBeforeAction.map((element) => element.id)).toEqual(['1', '2']);
  });

  it('should start marquee selection on empty canvas', () => {
    service.handleMouseDown({ x: 10, y: 20 }, 'select', false, 0, false, false);

    expect(stateServiceSpy.clearSelection).toHaveBeenCalled();
    expect(service.state().isSelecting).toBe(true);
    expect(service.getSelectionBox()).toEqual({ x: 10, y: 20, width: 0, height: 0 });
  });

  it('should select enclosed elements while marquee dragging', () => {
    const first = {
      id: '1',
      type: 'rectangle',
      x: 20,
      y: 20,
      width: 20,
      height: 20,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 0,
    } as WhiteboardElement;
    const second = {
      id: '2',
      type: 'rectangle',
      x: 80,
      y: 80,
      width: 20,
      height: 20,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 1,
    } as WhiteboardElement;
    elements.set([first, second]);

    service.handleMouseDown({ x: 10, y: 10 }, 'select', false, 0, false, false);
    service.handleMouseMove({ x: 50, y: 50 }, 'select', false, false, false);

    expect(stateServiceSpy.setSelection).toHaveBeenCalled();
    expect(selectedElementIds().has('1')).toBe(true);
    expect(selectedElementIds().has('2')).toBe(false);
    expect(service.getSelectionBox()).toEqual({ x: 10, y: 10, width: 40, height: 40 });
  });

  it('should preserve prior selection when ctrl-dragging a marquee', () => {
    const first = {
      id: '1',
      type: 'rectangle',
      x: 20,
      y: 20,
      width: 20,
      height: 20,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 0,
    } as WhiteboardElement;
    const second = {
      id: '2',
      type: 'rectangle',
      x: 80,
      y: 80,
      width: 20,
      height: 20,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 1,
    } as WhiteboardElement;
    elements.set([first, second]);
    selectedElementIds.set(new Set(['2']));
    selectedElements.set([second]);

    service.handleMouseDown({ x: 10, y: 10 }, 'select', false, 0, false, true);
    service.handleMouseMove({ x: 50, y: 50 }, 'select', false, false, false);

    expect(stateServiceSpy.clearSelection).not.toHaveBeenCalled();
    expect(selectedElementIds().has('1')).toBe(true);
    expect(selectedElementIds().has('2')).toBe(true);
  });

  it('should handle mouse move for panning', () => {
    service.handleMouseDown({ x: 0, y: 0 }, 'hand', false, 0, false, false);
    service.handleMouseMove({ x: 10, y: 10 }, 'hand', false, false, false);

    expect(stateServiceSpy.viewport!().x).toBe(10);
    expect(stateServiceSpy.viewport!().y).toBe(10);
  });

  it('should use the default cursor on empty canvas when select is active', () => {
    const cursor = service.handleMouseMove({ x: 10, y: 10 }, 'select', false, false, false);

    expect(cursor).toBe('default');
  });

  it('should reset state on mouse up', () => {
    service.handleMouseDown({ x: 0, y: 0 }, 'hand', false, 0, false, false);
    service.handleMouseUp();

    expect(service.state().isPanning).toBe(false);
  });

  it('should clear marquee state on mouse up', () => {
    service.handleMouseDown({ x: 10, y: 10 }, 'select', false, 0, false, false);
    service.handleMouseMove({ x: 30, y: 30 }, 'select', false, false, false);
    service.handleMouseUp();

    expect(service.state().isSelecting).toBe(false);
    expect(service.getSelectionBox()).toBeNull();
  });

  it('should switch back to select after creating a shape', () => {
    const created = {
      id: 'new-rectangle',
      type: 'rectangle',
      x: 10,
      y: 10,
      width: 100,
      height: 80,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 0,
    } as WhiteboardElement;
    (drawingServiceSpy.startDrawing as Mock).mockReturnValue({
      activeElement: created,
      drawingPoints: [],
    });
    (drawingServiceSpy.finishDrawing as Mock).mockImplementation(() => {
      elements.set([created]);
      return null;
    });

    service.handleMouseDown({ x: 10, y: 10 }, 'rectangle', false, 0, false, false);
    service.handleMouseUp();

    expect(stateServiceSpy.setTool).toHaveBeenCalledWith('select');
    expect(stateServiceSpy.selectElement).toHaveBeenCalledWith('new-rectangle');
  });

  it('should keep the pen tool active after finishing a stroke', () => {
    const created = {
      id: 'new-pen',
      type: 'pen',
      x: 10,
      y: 10,
      width: 100,
      height: 80,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 0,
    } as WhiteboardElement;
    (drawingServiceSpy.startDrawing as Mock).mockReturnValue({
      activeElement: created,
      drawingPoints: [{ x: 10, y: 10 }],
    });
    (drawingServiceSpy.finishDrawing as Mock).mockImplementation(() => {
      elements.set([created]);
      return null;
    });

    service.handleMouseDown({ x: 10, y: 10 }, 'pen', false, 0, false, false);
    service.handleMouseUp();

    expect(stateServiceSpy.setTool).not.toHaveBeenCalled();
    expect(stateServiceSpy.selectElement).toHaveBeenCalledWith('new-pen');
  });

  it('should show connection preview for line tool hover', () => {
    const preview = {
      elementId: 'shape-1',
      anchors: [],
      activeAnchor: null,
    };
    (interactionServiceSpy.getConnectionPreview as Mock).mockReturnValue(preview);

    const cursor = service.handleMouseMove({ x: 10, y: 10 }, 'line', false, false, false);

    expect(cursor).toBe('crosshair');
    expect(service.connectionPreview()).toEqual(preview);
  });
});
