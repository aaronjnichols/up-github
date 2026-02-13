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

  beforeEach(() => {
    stateServiceSpy = {
      elements: signal([]),
      currentTool: signal('select'),
      selectedElements: signal([]),
      viewport: signal({ x: 0, y: 0, zoom: 1 }),
      selectElement: vi.fn(),
      clearSelection: vi.fn(),
      setViewport: vi.fn((v: Viewport) =>
        (stateServiceSpy.viewport as WritableSignal<Viewport>).set(v),
      ),
    };

    interactionServiceSpy = {
      screenToCanvas: vi.fn((p) => p),
      hitTest: vi.fn().mockReturnValue(null),
      hitTestHandle: vi.fn().mockReturnValue(null),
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
    const el = { id: '1' } as WhiteboardElement;
    (interactionServiceSpy.hitTest as Mock).mockReturnValue(el);

    service.handleMouseDown({ x: 0, y: 0 }, 'select', false, 0, false, false);

    expect(stateServiceSpy.selectElement).toHaveBeenCalledWith('1', false);
    expect(service.state().isDragging).toBe(true);
  });

  it('should handle mouse move for panning', () => {
    service.handleMouseDown({ x: 0, y: 0 }, 'hand', false, 0, false, false);
    service.handleMouseMove({ x: 10, y: 10 }, 'hand', false, false);

    expect(stateServiceSpy.viewport!().x).toBe(10);
    expect(stateServiceSpy.viewport!().y).toBe(10);
  });

  it('should reset state on mouse up', () => {
    service.handleMouseDown({ x: 0, y: 0 }, 'hand', false, 0, false, false);
    service.handleMouseUp();

    expect(service.state().isPanning).toBe(false);
  });
});
