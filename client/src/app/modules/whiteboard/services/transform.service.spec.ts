import { signal, WritableSignal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { WhiteboardElement } from '../viewmodels/whiteboard-element';
import { CanvasInteractionService } from './canvas-interaction.service';
import { HistoryService } from './history.service';
import { TransformService } from './transform.service';
import { WhiteboardStateService } from './whiteboard-state.service';

describe('TransformService', () => {
  let service: TransformService;
  let stateServiceSpy: Partial<WhiteboardStateService>;
  let interactionServiceSpy: Partial<CanvasInteractionService>;
  let historyServiceSpy: Partial<HistoryService>;

  beforeEach(() => {
    stateServiceSpy = {
      elements: signal([]),
      selectedElements: signal([]),
      viewport: signal({ x: 0, y: 0, zoom: 1 }),
      updateElement: vi.fn(),
    };

    interactionServiceSpy = {
      snapToGrid: vi.fn((x) => x),
      findAnchor: vi.fn().mockReturnValue(null),
      getAnchorPoint: vi.fn((el, ox, oy) => {
        const rad = ((el.rotation || 0) * Math.PI) / 180;
        return {
          x: el.x + ox * Math.cos(rad) - oy * Math.sin(rad),
          y: el.y + ox * Math.sin(rad) + oy * Math.cos(rad),
        };
      }),
    };

    historyServiceSpy = {
      record: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        TransformService,
        { provide: WhiteboardStateService, useValue: stateServiceSpy },
        { provide: CanvasInteractionService, useValue: interactionServiceSpy },
        { provide: HistoryService, useValue: historyServiceSpy },
      ],
    });

    service = TestBed.inject(TransformService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should handle move', () => {
    const el = {
      id: '1',
      x: 100,
      y: 100,
      type: 'rectangle',
      data: {},
      zIndex: 0,
    } as WhiteboardElement;
    (stateServiceSpy.selectedElements as WritableSignal<WhiteboardElement[]>).set([el]);

    service.moveSelectedElements({ x: 10, y: 10 });

    expect(stateServiceSpy.updateElement).toHaveBeenCalledWith(
      '1',
      expect.objectContaining({
        x: 110,
        y: 110,
      }),
    );
  });

  it('should handle corner resize (bottom-right)', () => {
    const el = {
      id: '1',
      type: 'rectangle',
      x: 100,
      y: 100,
      width: 50,
      height: 50,
      rotation: 0,
      data: {},
      zIndex: 0,
    } as WhiteboardElement;
    (stateServiceSpy.elements as WritableSignal<WhiteboardElement[]>).set([el]);

    service.handleResize({ elementId: '1', type: 'bottom-right' }, { x: 200, y: 200 }, false);

    expect(stateServiceSpy.updateElement).toHaveBeenCalledWith(
      '1',
      expect.objectContaining({
        width: 100,
        height: 100,
      }),
    );
  });

  it('should handle rotation', () => {
    const el = {
      id: '1',
      type: 'rectangle',
      x: 100,
      y: 100,
      width: 100,
      height: 100,
      rotation: 0,
      data: {},
      zIndex: 0,
    } as WhiteboardElement;
    (stateServiceSpy.elements as WritableSignal<WhiteboardElement[]>).set([el]);

    service.handleResize({ elementId: '1', type: 'rotation' }, { x: 150, y: 250 }, false);

    expect(stateServiceSpy.updateElement).toHaveBeenCalledWith(
      '1',
      expect.objectContaining({
        rotation: 180,
      }),
    );
  });

  it('should handle line move with elbows', () => {
    const el = {
      id: '1',
      type: 'line',
      x: 100,
      y: 100,
      width: 100,
      height: 100,
      rotation: 0,
      data: { elbows: [{ x: 150, y: 150 }] },
      zIndex: 0,
    } as WhiteboardElement;
    (stateServiceSpy.selectedElements as WritableSignal<WhiteboardElement[]>).set([el]);

    service.moveSelectedElements({ x: 50, y: 50 });

    expect(stateServiceSpy.updateElement).toHaveBeenCalledWith(
      '1',
      expect.objectContaining({
        x: 150,
        y: 150,
        data: expect.objectContaining({
          elbows: [{ x: 200, y: 200 }],
        }),
      }),
    );
  });

  it('should handle line resize (top-left) with elbows', () => {
    const el = {
      id: '1',
      type: 'line',
      x: 100,
      y: 100,
      width: 100,
      height: 100,
      rotation: 0,
      data: { elbows: [{ x: 150, y: 150 }] },
      zIndex: 0,
    } as WhiteboardElement;
    (stateServiceSpy.elements as WritableSignal<WhiteboardElement[]>).set([el]);

    service.handleResize({ elementId: '1', type: 'top-left' }, { x: 50, y: 50 }, false);

    expect(stateServiceSpy.updateElement).toHaveBeenCalledWith(
      '1',
      expect.objectContaining({
        x: 50,
        y: 50,
        width: 150,
        height: 150,
        data: expect.objectContaining({
          elbows: [{ x: 125, y: 125 }],
        }),
      }),
    );
  });

  it('should handle line resize (bottom-right) with elbows', () => {
    const el = {
      id: '1',
      type: 'line',
      x: 100,
      y: 100,
      width: 100,
      height: 100,
      rotation: 0,
      data: { elbows: [{ x: 150, y: 150 }] },
      zIndex: 0,
    } as WhiteboardElement;
    (stateServiceSpy.elements as WritableSignal<WhiteboardElement[]>).set([el]);

    service.handleResize({ elementId: '1', type: 'bottom-right' }, { x: 250, y: 250 }, false);

    expect(stateServiceSpy.updateElement).toHaveBeenCalledWith(
      '1',
      expect.objectContaining({
        width: 150,
        height: 150,
        data: expect.objectContaining({
          elbows: [{ x: 175, y: 175 }],
        }),
      }),
    );
  });

  it('should handle line elbow resize', () => {
    const el = {
      id: '1',
      type: 'line',
      x: 100,
      y: 100,
      width: 100,
      height: 100,
      rotation: 0,
      data: { elbows: [{ x: 150, y: 150 }] },
      zIndex: 0,
    } as WhiteboardElement;
    (stateServiceSpy.elements as WritableSignal<WhiteboardElement[]>).set([el]);

    service.handleResize({ elementId: '1', type: 'elbow', index: 0 }, { x: 160, y: 140 }, false);

    expect(stateServiceSpy.updateElement).toHaveBeenCalledWith(
      '1',
      expect.objectContaining({
        data: expect.objectContaining({
          elbows: [{ x: 160, y: 140 }],
        }),
      }),
    );
  });
});
