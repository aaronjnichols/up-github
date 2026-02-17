import { inject, Injectable } from '@angular/core';
import { ToolType } from '../viewmodels/tool-types';
import { HistoryService } from './history.service';
import { WhiteboardStateService } from './whiteboard-state.service';

export type KeyboardAction =
  | { type: 'undo' }
  | { type: 'redo' }
  | { type: 'selectAll' }
  | { type: 'delete' }
  | { type: 'setTool'; tool: ToolType }
  | { type: 'toggleSpace'; pressed: boolean }
  | { type: 'move'; key: string; shift: boolean }
  | { type: 'copy' }
  | { type: 'cut' }
  | { type: 'paste' }
  | { type: 'duplicate' }
  | { type: 'toggleProperties' }
  | { type: 'toggleHistory' }
  | { type: 'none' };

@Injectable({ providedIn: 'root' })
export class KeyboardShortcutService {
  private readonly stateService = inject(WhiteboardStateService);
  private readonly historyService = inject(HistoryService);

  handleKeyDown(event: KeyboardEvent, isEditing: boolean): KeyboardAction {
    if (isEditing) {
      return { type: 'none' };
    }

    if (event.key === ' ') {
      return { type: 'toggleSpace', pressed: true };
    }

    if (event.ctrlKey || event.metaKey) {
      return this.handleCtrlKeyCombo(event);
    }

    return this.handleSingleKey(event);
  }

  handleKeyUp(event: KeyboardEvent): KeyboardAction {
    if (event.key === ' ') {
      return { type: 'toggleSpace', pressed: false };
    }
    return { type: 'none' };
  }

  private handleCtrlKeyCombo(event: KeyboardEvent): KeyboardAction {
    switch (event.key.toLowerCase()) {
      case 'z':
        event.preventDefault();
        return event.shiftKey ? { type: 'redo' } : { type: 'undo' };
      case 'y':
        event.preventDefault();
        return { type: 'redo' };
      case 'a':
        event.preventDefault();
        return { type: 'selectAll' };
      case 'c':
        event.preventDefault();
        return { type: 'copy' };
      case 'x':
        event.preventDefault();
        return { type: 'cut' };
      case 'v':
        return { type: 'paste' };
      case 'd':
        event.preventDefault();
        return { type: 'duplicate' };
      case ',':
        event.preventDefault();
        return { type: 'toggleProperties' };
      case 'h':
        if (event.shiftKey) {
          event.preventDefault();
          return { type: 'toggleHistory' };
        }
        return { type: 'none' };
      default:
        return { type: 'none' };
    }
  }

  private handleSingleKey(event: KeyboardEvent): KeyboardAction {
    const key = event.key.toLowerCase();

    switch (key) {
      case 'v':
        event.preventDefault();
        return { type: 'setTool', tool: 'select' };
      case 'h':
        event.preventDefault();
        return { type: 'setTool', tool: 'hand' };
      case 'p':
        event.preventDefault();
        return { type: 'setTool', tool: 'pen' };
      case 'r':
        event.preventDefault();
        return { type: 'setTool', tool: 'rectangle' };
      case 'e':
        event.preventDefault();
        return { type: 'setTool', tool: 'ellipse' };
      case 'l':
        event.preventDefault();
        return { type: 'setTool', tool: 'line' };
      case 'a':
        event.preventDefault();
        return { type: 'setTool', tool: 'arrow' };
      case 't':
        event.preventDefault();
        return { type: 'setTool', tool: 'text' };
      case 's':
        event.preventDefault();
        return { type: 'setTool', tool: 'sticky' };
      case 'delete':
      case 'backspace':
      case 'del':
        event.preventDefault();
        return { type: 'delete' };
      case 'arrowup':
      case 'arrowdown':
      case 'arrowleft':
      case 'arrowright':
        event.preventDefault();
        return { type: 'move', key: event.key, shift: event.shiftKey };
      default:
        return { type: 'none' };
    }
  }

  executeAction(action: KeyboardAction): void {
    switch (action.type) {
      case 'undo':
        this.historyService.undo();
        break;
      case 'redo':
        this.historyService.redo();
        break;
      case 'selectAll': {
        const ids = new Set<string>(this.stateService.elements().map((el) => el.id));
        this.stateService.selectedElementIds.set(ids);
        break;
      }
      case 'setTool':
        this.stateService.currentTool.set(action.tool);
        break;
      case 'toggleProperties':
      case 'toggleHistory':
        break;
    }
  }
}
