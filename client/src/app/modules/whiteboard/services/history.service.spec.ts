import { TestBed } from '@angular/core/testing';
import { WhiteboardElement } from '../viewmodels/whiteboard-element';
import { HistoryService } from './history.service';
import { WhiteboardStateService } from './whiteboard-state.service';

describe('HistoryService', () => {
  let service: HistoryService;
  let stateServiceMock: {
    addElement: ReturnType<typeof vi.fn>;
    removeElement: ReturnType<typeof vi.fn>;
    updateElement: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    stateServiceMock = {
      addElement: vi.fn(),
      removeElement: vi.fn(),
      updateElement: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [HistoryService, { provide: WhiteboardStateService, useValue: stateServiceMock }],
    });
    service = TestBed.inject(HistoryService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should record an action and update undo stack', () => {
    const element: WhiteboardElement = { id: '1', type: 'rectangle' } as WhiteboardElement;
    service.record({
      type: 'add',
      elementsAfter: [element],
    });

    expect(service.undoStack().length).toBe(1);
    expect(service.undoStack()[0].type).toBe('add');
    expect(service.canUndo()).toBe(true);
  });

  it('should undo an add action', () => {
    const element: WhiteboardElement = { id: '1', type: 'rectangle' } as WhiteboardElement;
    service.record({
      type: 'add',
      elementsAfter: [element],
    });

    service.undo();

    expect(stateServiceMock.removeElement).toHaveBeenCalledWith('1');
    expect(service.undoStack().length).toBe(0);
    expect(service.redoStack().length).toBe(1);
  });

  it('should redo an add action', () => {
    const element: WhiteboardElement = { id: '1', type: 'rectangle' } as WhiteboardElement;
    service.record({
      type: 'add',
      elementsAfter: [element],
    });

    service.undo();
    service.redo();

    expect(stateServiceMock.addElement).toHaveBeenCalledWith(element);
    expect(service.undoStack().length).toBe(1);
    expect(service.redoStack().length).toBe(0);
  });

  it('should limit history size', () => {
    for (let i = 0; i < 110; i++) {
      service.record({ type: 'add', elementsAfter: [{ id: `${i}` } as WhiteboardElement] });
    }

    expect(service.undoStack().length).toBe(100);
    expect(service.undoStack()[0].elementsAfter![0].id).toBe('10');
  });
});
