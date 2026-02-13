import { inject, Injectable, signal } from '@angular/core';
import { WhiteboardElement } from '../viewmodels/whiteboard-element';
import { WhiteboardStateService } from './whiteboard-state.service';

export type HistoryAction = {
  id: string;
  type: 'add' | 'remove' | 'update' | 'batch';
  label: string;
  timestamp: number;
  elementsBefore?: WhiteboardElement[];
  elementsAfter?: WhiteboardElement[];
  actions?: HistoryAction[];
};

@Injectable({ providedIn: 'root' })
export class HistoryService {
  private readonly stateService = inject(WhiteboardStateService);
  private readonly MAX_HISTORY = 100;

  readonly undoStack = signal<HistoryAction[]>([]);
  readonly redoStack = signal<HistoryAction[]>([]);
  readonly canUndo = signal<boolean>(false);
  readonly canRedo = signal<boolean>(false);

  record(action: Omit<HistoryAction, 'id' | 'timestamp' | 'label'> & { label?: string }): void {
    const id = crypto.randomUUID();
    const timestamp = Date.now();
    const label = action.label || this.generateLabel({ ...action, id, timestamp, label: '' });

    const fullAction: HistoryAction = {
      ...action,
      id,
      timestamp,
      label,
    };

    const currentUndo = this.undoStack();
    const newUndo = [...currentUndo, fullAction];
    if (newUndo.length > this.MAX_HISTORY) {
      newUndo.shift();
    }

    this.undoStack.set(newUndo);
    this.redoStack.set([]);
    this.updateStatus();
  }

  private generateLabel(action: HistoryAction): string {
    const count = action.elementsAfter?.length || action.elementsBefore?.length || 1;
    const type = action.elementsAfter?.[0]?.type || action.elementsBefore?.[0]?.type || 'item';

    switch (action.type) {
      case 'add':
        return `Add ${type}`;
      case 'remove':
        return `Delete ${count > 1 ? count + ' items' : type}`;
      case 'update':
        return `Modify ${type}`;
      case 'batch':
        return `Batch action (${action.actions?.length || 0})`;
      default:
        return 'Action';
    }
  }

  undo(): void {
    const currentUndo = this.undoStack();
    if (currentUndo.length === 0) return;

    const action = currentUndo[currentUndo.length - 1];
    const newUndo = currentUndo.slice(0, -1);

    this.applyAction(action, true);

    this.undoStack.set(newUndo);
    this.redoStack.update((redo) => [...redo, action]);
    this.updateStatus();
  }

  redo(): void {
    const currentRedo = this.redoStack();
    if (currentRedo.length === 0) return;

    const action = currentRedo[currentRedo.length - 1];
    const newRedo = currentRedo.slice(0, -1);

    this.applyAction(action, false);

    this.redoStack.set(newRedo);
    this.undoStack.update((undo) => [...undo, action]);
    this.updateStatus();
  }

  jumpTo(actionId: string): void {
    // Logic to jump to a specific point in time
    const undoIdx = this.undoStack().findIndex((a) => a.id === actionId);
    if (undoIdx !== -1) {
      // It's in the past, undo until we reach it
      const steps = this.undoStack().length - 1 - undoIdx;
      for (let i = 0; i < steps; i++) this.undo();
      return;
    }

    const redoIdx = this.redoStack().findIndex((a) => a.id === actionId);
    if (redoIdx !== -1) {
      // It's in the future, redo until we reach it
      const steps = redoIdx + 1;
      for (let i = 0; i < steps; i++) this.redo();
    }
  }

  private applyAction(action: HistoryAction, isUndo: boolean): void {
    switch (action.type) {
      case 'add':
        if (isUndo) {
          action.elementsAfter?.forEach((el) => this.stateService.removeElement(el.id));
        } else {
          action.elementsAfter?.forEach((el) => this.stateService.addElement(el));
        }
        break;
      case 'remove':
        if (isUndo) {
          action.elementsBefore?.forEach((el) => this.stateService.addElement(el));
        } else {
          action.elementsBefore?.forEach((el) => this.stateService.removeElement(el.id));
        }
        break;
      case 'update': {
        const elements = isUndo ? action.elementsBefore : action.elementsAfter;
        elements?.forEach((el) => this.stateService.updateElement(el.id, el));
        break;
      }
      case 'batch':
        if (isUndo) {
          const reversedActions = [...(action.actions ?? [])].reverse();
          reversedActions.forEach((a) => this.applyAction(a, true));
        } else {
          action.actions?.forEach((a) => this.applyAction(a, false));
        }
        break;
    }
  }

  private updateStatus(): void {
    this.canUndo.set(this.undoStack().length > 0);
    this.canRedo.set(this.redoStack().length > 0);
  }

  clear(): void {
    this.undoStack.set([]);
    this.redoStack.set([]);
    this.updateStatus();
  }
}
