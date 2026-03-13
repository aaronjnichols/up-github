import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { WhiteboardElement } from '../viewmodels/whiteboard-element';
import { CanvasInteractionService } from './canvas-interaction.service';
import { WhiteboardStateService } from './whiteboard-state.service';

describe('CanvasInteractionService', () => {
  let service: CanvasInteractionService;
  let stateServiceMock: {
    viewport: ReturnType<typeof signal>;
    snapToGrid: ReturnType<typeof signal>;
    gridSize: ReturnType<typeof signal>;
    elements: ReturnType<typeof signal>;
    selectedElements: ReturnType<typeof signal>;
  };

  beforeEach(() => {
    stateServiceMock = {
      viewport: signal({ x: 10, y: 10, zoom: 2.0 }),
      snapToGrid: signal(true),
      gridSize: signal(20),
      elements: signal([]),
      selectedElements: signal([]),
    };

    TestBed.configureTestingModule({
      providers: [
        CanvasInteractionService,
        { provide: WhiteboardStateService, useValue: stateServiceMock },
      ],
    });
    service = TestBed.inject(CanvasInteractionService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should convert screen to canvas coordinates', () => {
    const screenPoint = { x: 30, y: 30 };
    const canvasPoint = service.screenToCanvas(screenPoint);
    expect(canvasPoint.x).toBe(10);
    expect(canvasPoint.y).toBe(10);
  });

  it('should convert canvas to screen coordinates', () => {
    const canvasPoint = { x: 10, y: 10 };
    const screenPoint = service.canvasToScreen(canvasPoint);
    expect(screenPoint.x).toBe(30);
    expect(screenPoint.y).toBe(30);
  });

  it('should snap to grid', () => {
    expect(service.snapToGrid(28)).toBe(20);
    expect(service.snapToGrid(32)).toBe(40);

    stateServiceMock.snapToGrid.set(false);
    expect(service.snapToGrid(28)).toBe(28);
  });

  it('should perform hit testing on elements', () => {
    const element = {
      id: '1',
      type: 'rectangle',
      x: 10,
      y: 10,
      width: 100,
      height: 100,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 0,
    } as WhiteboardElement;
    stateServiceMock.elements.set([element]);

    expect(service.hitTest({ x: 50, y: 50 })?.id).toBe('1');
    expect(service.hitTest({ x: 120, y: 120 })).toBeNull();
  });

  it('should calculate bounds for rotated rectangles', () => {
    const element = {
      id: '1',
      type: 'rectangle',
      x: 10,
      y: 20,
      width: 40,
      height: 20,
      rotation: 90,
      style: {},
      data: {},
      zIndex: 0,
    } as WhiteboardElement;

    expect(service.getElementBounds(element)).toEqual({ x: -10, y: 20, width: 20, height: 40 });
  });
});
