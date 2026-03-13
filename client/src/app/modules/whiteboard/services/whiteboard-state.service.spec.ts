import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { WhiteboardBoard } from '../viewmodels/whiteboard-board';
import { WhiteboardElement } from '../viewmodels/whiteboard-element';
import { WhiteboardSignalRService } from './whiteboard-signalr.service';
import { WhiteboardStateService } from './whiteboard-state.service';

describe('WhiteboardStateService', () => {
  let service: WhiteboardStateService;
  let signalRServiceMock: {
    elementUpdated: ReturnType<typeof signal>;
    elementAdded: ReturnType<typeof signal>;
    elementDeleted: ReturnType<typeof signal>;
    nameUpdated: ReturnType<typeof signal>;
    viewportUpdated: ReturnType<typeof signal>;
    sendElementAdd: ReturnType<typeof vi.fn>;
    sendElementUpdateRealtime: ReturnType<typeof vi.fn>;
    queueElementUpdateForPersistence: ReturnType<typeof vi.fn>;
    sendElementDelete: ReturnType<typeof vi.fn>;
    flushPendingElementUpdates: ReturnType<typeof vi.fn>;
    sendNameUpdate: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    signalRServiceMock = {
      elementUpdated: signal<WhiteboardElement | null>(null),
      elementAdded: signal<WhiteboardElement | null>(null),
      elementDeleted: signal<string | null>(null),
      nameUpdated: signal<{ boardId: number; name: string } | null>(null),
      viewportUpdated: signal<string | null>(null),
      sendElementAdd: vi.fn(),
      sendElementUpdateRealtime: vi.fn(),
      queueElementUpdateForPersistence: vi.fn(),
      sendElementDelete: vi.fn(),
      flushPendingElementUpdates: vi.fn(),
      sendNameUpdate: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        WhiteboardStateService,
        { provide: WhiteboardSignalRService, useValue: signalRServiceMock },
      ],
    });
    service = TestBed.inject(WhiteboardStateService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should set board and parse elements', () => {
    const board = {
      id: 1,
      name: 'Test Board',
      elementsJson: JSON.stringify([
        {
          id: '1',
          type: 'rectangle',
          x: 10,
          y: 10,
          width: 100,
          height: 100,
          rotation: 0,
          style: {},
          data: {},
          zIndex: 1,
        },
      ]),
      viewportJson: '{}',
      modifiedUtc: Date.now(),
    } as WhiteboardBoard;

    service.setBoard(board);

    expect(service.currentBoard()).toEqual(board);
    expect(service.elements().length).toBe(1);
    expect(service.elements()[0].id).toBe('1');
  });

  it('should normalize line and arrow styles when missing', () => {
    const board = {
      id: 1,
      name: 'Test Board',
      elementsJson: JSON.stringify([
        {
          id: 'line-1',
          type: 'line',
          x: 10,
          y: 10,
          width: 100,
          height: 10,
          rotation: 0,
          style: {},
          data: {},
          zIndex: 1,
        },
        {
          id: 'arrow-1',
          type: 'arrow',
          x: 20,
          y: 20,
          width: 120,
          height: 20,
          rotation: 0,
          style: {},
          data: {},
          zIndex: 2,
        },
      ]),
      viewportJson: '{}',
      modifiedUtc: Date.now(),
    } as WhiteboardBoard;

    service.setBoard(board);

    const line = service.elements().find((el) => el.id === 'line-1');
    const arrow = service.elements().find((el) => el.id === 'arrow-1');

    expect(line?.style.lineStyle).toBe('solid');
    expect(line?.style.lineType).toBe('curved');
    expect(line?.style.startArrowHead).toBe('none');
    expect(line?.style.endArrowHead).toBe('none');
    expect(arrow?.style.lineStyle).toBe('solid');
    expect(arrow?.style.lineType).toBe('curved');
    expect(arrow?.style.startArrowHead).toBe('none');
    expect(arrow?.style.endArrowHead).toBe('arrow');
  });

  it('should add element and notify signalR', () => {
    const element: WhiteboardElement = {
      id: '2',
      type: 'ellipse',
      x: 20,
      y: 20,
      width: 50,
      height: 50,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 2,
    };

    service.addElement(element);

    expect(service.elements()).toContain(element);
    expect(signalRServiceMock.sendElementAdd).toHaveBeenCalledWith(element);
  });

  it('should update element and queue persistence', () => {
    const element: WhiteboardElement = {
      id: '1',
      type: 'rectangle',
      x: 10,
      y: 10,
      width: 100,
      height: 100,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 1,
    };
    service.elements.set([element]);

    service.updateElement('1', { x: 50 });

    expect(service.elements()[0].x).toBe(50);
    expect(signalRServiceMock.sendElementUpdateRealtime).toHaveBeenCalled();
    expect(signalRServiceMock.queueElementUpdateForPersistence).toHaveBeenCalled();
  });

  it('should remove element and notify signalR', () => {
    const element: WhiteboardElement = {
      id: '1',
      type: 'rectangle',
      x: 10,
      y: 10,
      width: 100,
      height: 100,
      rotation: 0,
      style: {},
      data: {},
      zIndex: 1,
    };
    service.elements.set([element]);

    service.removeElement('1');

    expect(service.elements().length).toBe(0);
    expect(signalRServiceMock.sendElementDelete).toHaveBeenCalledWith('1');
  });

  it('should manage selection', () => {
    service.selectElement('1');
    expect(service.selectedElementIds().has('1')).toBe(true);

    service.selectElement('2', true);
    expect(service.selectedElementIds().has('1')).toBe(true);
    expect(service.selectedElementIds().has('2')).toBe(true);

    service.deselectElement('1');
    expect(service.selectedElementIds().has('1')).toBe(false);
    expect(service.selectedElementIds().has('2')).toBe(true);

    service.clearSelection();
    expect(service.selectedElementIds().size).toBe(0);
  });

  it('should flush pending element updates', () => {
    service.flushPendingElementUpdates();
    expect(signalRServiceMock.flushPendingElementUpdates).toHaveBeenCalled();
  });

  it('should restore viewport from board state without emitting a local save event', () => {
    const emittedViewports: unknown[] = [];
    service.viewportChangedLocally$.subscribe((viewport) => emittedViewports.push(viewport));

    const board = {
      id: 1,
      name: 'Test Board',
      elementsJson: '[]',
      viewportJson: JSON.stringify({ x: 120, y: -80, zoom: 1.5 }),
      modifiedUtc: Date.now(),
    } as WhiteboardBoard;

    service.setBoard(board);

    expect(service.viewport()).toEqual({ x: 120, y: -80, zoom: 1.5 });
    expect(emittedViewports).toEqual([]);
  });
});
