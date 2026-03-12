import { signal, WritableSignal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PenElementData, TextElementData } from '../viewmodels/element-types';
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

  it('should start line drawing with straight defaults', () => {
    const pos = { x: 100, y: 100 };
    const state = service.startDrawing(pos, 'line');

    expect(state.activeElement?.style.lineType).toBe('straight');
    expect(state.activeElement?.style.endArrowHead).toBe('none');
  });

  it('should skip anchor snapping at connector start when disabled', () => {
    const pos = { x: 100, y: 100 };
    (interactionServiceSpy.findAnchor as ReturnType<typeof vi.fn>).mockReturnValue({
      elementId: 'shape-1',
      offsetX: 0.5,
      offsetY: 1,
      point: { x: 200, y: 200 },
    });

    const state = service.startDrawing(pos, 'line', true);

    expect(interactionServiceSpy.findAnchor).not.toHaveBeenCalled();
    expect(state.activeElement?.x).toBe(100);
    expect(state.activeElement?.y).toBe(100);
    expect((state.activeElement?.data as { startAnchor?: unknown }).startAnchor).toBeUndefined();
  });

  it('should start drawing a pen path', () => {
    const pos = { x: 100, y: 100 };
    const state = service.startDrawing(pos, 'pen');

    expect(state.drawingPoints).toEqual([pos]);
    expect((state.activeElement?.data as PenElementData).points).toEqual([pos]);
  });

  it('should start sticky notes with a legible default text color', () => {
    const pos = { x: 100, y: 100 };
    const state = service.startDrawing(pos, 'sticky');

    expect(state.activeElement?.style.strokeColor).toBe('#1f2937');
    expect(state.activeElement?.style.fillColor).toBe('#fef08a');
    expect((state.activeElement?.data as TextElementData).text).toBe('');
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

  it('should skip anchor snapping when disabled for lines', () => {
    const activeElement = {
      id: '1',
      type: 'line',
      x: 100,
      y: 100,
      width: 1,
      height: 1,
      data: {},
    } as WhiteboardElement;
    const pos = { x: 180, y: 190 };
    (interactionServiceSpy.findAnchor as ReturnType<typeof vi.fn>).mockReturnValue({
      elementId: 'shape-1',
      offsetX: 0.5,
      offsetY: 1,
      point: { x: 200, y: 200 },
    });

    service.updateDrawing(pos, activeElement, [], false, true);

    expect(stateServiceSpy.updateElement).toHaveBeenCalledWith(
      '1',
      expect.objectContaining({
        width: 80,
        height: 90,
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

  it('should not inject elbows when finishing a line', () => {
    const activeElement = {
      id: 'line-1',
      type: 'line',
      x: 10,
      y: 10,
      width: 100,
      height: 20,
      rotation: 0,
      zIndex: 0,
      style: {
        lineType: 'straight',
      },
      data: {},
    } as WhiteboardElement;
    (stateServiceSpy.elements as WritableSignal<WhiteboardElement[]>).set([activeElement]);

    service.finishDrawing(activeElement, []);

    expect(stateServiceSpy.updateElement).not.toHaveBeenCalledWith(
      'line-1',
      expect.objectContaining({
        data: expect.objectContaining({
          elbows: expect.anything(),
        }),
      }),
    );
  });
});
