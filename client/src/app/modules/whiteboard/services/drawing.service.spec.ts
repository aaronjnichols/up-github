import { signal, WritableSignal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PenElementData } from '../viewmodels/element-types';
import { WhiteboardElement } from '../viewmodels/whiteboard-element';
import { CanvasInteractionService } from './canvas-interaction.service';
import { DrawingService } from './drawing.service';
import { HistoryService } from './history.service';
import { WhiteboardStateService } from './whiteboard-state.service';

describe('DrawingService', () => {
  let service: DrawingService;
  let stateServiceSpy: Partial<WhiteboardStateService>;
  let interactionServiceSpy: Partial<CanvasInteractionService>;
  let historyServiceSpy: Partial<HistoryService>;

  beforeEach(() => {
    stateServiceSpy = {
      elements: signal([]),
      addElement: vi.fn(),
      updateElement: vi.fn(),
    };

    interactionServiceSpy = {
      findAnchor: vi.fn().mockReturnValue(null),
      snapToGrid: vi.fn((x) => x),
      simplifyPath: vi.fn((pts) => pts),
    };

    historyServiceSpy = {
      record: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        DrawingService,
        { provide: WhiteboardStateService, useValue: stateServiceSpy },
        { provide: CanvasInteractionService, useValue: interactionServiceSpy },
        { provide: HistoryService, useValue: historyServiceSpy },
      ],
    });

    service = TestBed.inject(DrawingService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should start drawing a rectangle', () => {
    const pos = { x: 100, y: 100 };
    const state = service.startDrawing(pos, 'rectangle');

    expect(state.activeElement).toBeTruthy();
    expect(state.activeElement?.type).toBe('rectangle');
    expect(stateServiceSpy.addElement).toHaveBeenCalled();
  });

  it('should start drawing a pen path', () => {
    const pos = { x: 100, y: 100 };
    const state = service.startDrawing(pos, 'pen');

    expect(state.drawingPoints).toEqual([pos]);
    expect((state.activeElement?.data as PenElementData).points).toEqual([pos]);
  });

  it('should update drawing for rectangle', () => {
    const activeElement = {
      id: '1',
      type: 'rectangle',
      x: 100,
      y: 100,
      data: {},
    } as WhiteboardElement;
    const pos = { x: 200, y: 200 };

    service.updateDrawing(pos, activeElement, [], false);

    expect(stateServiceSpy.updateElement).toHaveBeenCalledWith(
      '1',
      expect.objectContaining({
        width: 100,
        height: 100,
      }),
    );
  });

  it('should update drawing for pen', () => {
    const activeElement = {
      id: '1',
      type: 'pen',
      x: 100,
      y: 100,
      width: 1,
      height: 1,
      data: {},
    } as WhiteboardElement;
    const pts = [{ x: 100, y: 100 }];
    const pos = { x: 110, y: 110 };

    const newPts = service.updateDrawing(pos, activeElement, pts, false);

    expect(newPts.length).toBe(2);
    expect(stateServiceSpy.updateElement).toHaveBeenCalledWith(
      '1',
      expect.objectContaining({
        data: expect.objectContaining({ points: newPts }),
      }),
    );
  });

  it('should finish drawing', () => {
    const activeElement = { id: '1', type: 'rectangle' } as WhiteboardElement;
    (stateServiceSpy.elements as WritableSignal<WhiteboardElement[]>).set([activeElement]);

    service.finishDrawing(activeElement, []);

    expect(historyServiceSpy.record).toHaveBeenCalledWith(
      expect.objectContaining({
        type: 'add',
      }),
    );
  });
});
