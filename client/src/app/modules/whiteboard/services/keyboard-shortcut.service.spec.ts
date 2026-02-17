import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ToolType } from '../viewmodels/tool-types';
import { WhiteboardElement } from '../viewmodels/whiteboard-element';
import { HistoryService } from './history.service';
import { KeyboardShortcutService } from './keyboard-shortcut.service';
import { WhiteboardStateService } from './whiteboard-state.service';

describe('KeyboardShortcutService', () => {
  let service: KeyboardShortcutService;
  let historyServiceSpy: Partial<HistoryService>;
  let stateServiceSpy: Partial<WhiteboardStateService>;

  beforeEach(() => {
    historyServiceSpy = {
      undo: vi.fn(),
      redo: vi.fn(),
    };

    stateServiceSpy = {
      elements: signal([]),
      selectedElementIds: signal(new Set<string>()),
      currentTool: signal<ToolType>('select'),
      setTool: vi.fn(),
    };

    vi.spyOn(stateServiceSpy.selectedElementIds!, 'set');
    vi.spyOn(stateServiceSpy.currentTool!, 'set');

    TestBed.configureTestingModule({
      providers: [
        KeyboardShortcutService,
        { provide: HistoryService, useValue: historyServiceSpy },
        { provide: WhiteboardStateService, useValue: stateServiceSpy },
      ],
    });

    service = TestBed.inject(KeyboardShortcutService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should handle space key for panning', () => {
    const event = { key: ' ' } as KeyboardEvent;
    const downAction = service.handleKeyDown(event, false);
    expect(downAction).toEqual({ type: 'toggleSpace', pressed: true });

    const upAction = service.handleKeyUp(event);
    expect(upAction).toEqual({ type: 'toggleSpace', pressed: false });
  });

  it('should handle tool shortcuts', () => {
    const shortcuts = [
      { key: 'v', tool: 'select' },
      { key: 'h', tool: 'hand' },
      { key: 'p', tool: 'pen' },
      { key: 'r', tool: 'rectangle' },
      { key: 'e', tool: 'ellipse' },
      { key: 'l', tool: 'line' },
      { key: 'a', tool: 'arrow' },
      { key: 't', tool: 'text' },
      { key: 's', tool: 'sticky' },
    ];

    shortcuts.forEach(({ key, tool }) => {
      const action = service.handleKeyDown(
        { key, preventDefault: vi.fn() } as unknown as KeyboardEvent,
        false,
      );
      expect(action).toEqual({ type: 'setTool', tool });
    });
  });

  it('should handle delete/backspace', () => {
    ['Delete', 'Backspace'].forEach((key) => {
      const action = service.handleKeyDown(
        { key, preventDefault: vi.fn() } as unknown as KeyboardEvent,
        false,
      );
      expect(action).toEqual({ type: 'delete' });
    });
  });

  it('should handle Ctrl+Z for undo', () => {
    const event = { key: 'z', ctrlKey: true, preventDefault: vi.fn() } as unknown as KeyboardEvent;
    const action = service.handleKeyDown(event, false);
    expect(action).toEqual({ type: 'undo' });
    expect(event.preventDefault).toHaveBeenCalled();
  });

  it('should handle Ctrl+Shift+Z for redo', () => {
    const event = {
      key: 'z',
      ctrlKey: true,
      shiftKey: true,
      preventDefault: vi.fn(),
    } as unknown as KeyboardEvent;
    const action = service.handleKeyDown(event, false);
    expect(action).toEqual({ type: 'redo' });
  });

  it('should handle Ctrl+Y for redo', () => {
    const event = { key: 'y', ctrlKey: true, preventDefault: vi.fn() } as unknown as KeyboardEvent;
    const action = service.handleKeyDown(event, false);
    expect(action).toEqual({ type: 'redo' });
  });

  it('should handle Ctrl+A for select all', () => {
    const event = { key: 'a', ctrlKey: true, preventDefault: vi.fn() } as unknown as KeyboardEvent;
    const action = service.handleKeyDown(event, false);
    expect(action).toEqual({ type: 'selectAll' });
  });

  it('should handle Ctrl+V for paste without preventing browser paste event', () => {
    const event = { key: 'v', ctrlKey: true, preventDefault: vi.fn() } as unknown as KeyboardEvent;
    const action = service.handleKeyDown(event, false);
    expect(action).toEqual({ type: 'paste' });
    expect(event.preventDefault).not.toHaveBeenCalled();
  });

  it('should return none when editing', () => {
    const event = { key: 'v' } as KeyboardEvent;
    const action = service.handleKeyDown(event, true);
    expect(action).toEqual({ type: 'none' });
  });

  it('should execute actions correctly', () => {
    service.executeAction({ type: 'undo' });
    expect(historyServiceSpy.undo).toHaveBeenCalled();

    service.executeAction({ type: 'redo' });
    expect(historyServiceSpy.redo).toHaveBeenCalled();

    stateServiceSpy.elements!.set([
      { id: '1' } as WhiteboardElement,
      { id: '2' } as WhiteboardElement,
    ]);
    service.executeAction({ type: 'selectAll' });
    expect(stateServiceSpy.selectedElementIds!.set).toHaveBeenCalled();

    service.executeAction({ type: 'setTool', tool: 'pen' });
    expect(stateServiceSpy.currentTool!.set).toHaveBeenCalledWith('pen');
  });
});
