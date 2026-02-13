import { inject, Injectable, signal } from '@angular/core';
import { LineElementData } from '../viewmodels/element-types';
import { WhiteboardElement } from '../viewmodels/whiteboard-element';
import { HistoryService } from './history.service';
import { WhiteboardStateService } from './whiteboard-state.service';

@Injectable({ providedIn: 'root' })
export class ClipboardService {
  private readonly stateService = inject(WhiteboardStateService);
  private readonly historyService = inject(HistoryService);

  private readonly clipboard = signal<WhiteboardElement[]>([]);

  hasContent(): boolean {
    return this.clipboard().length > 0;
  }

  copy(): void {
    const selected = this.stateService.selectedElements();
    if (selected.length === 0) return;

    // Create deep clones for clipboard
    this.clipboard.set(JSON.parse(JSON.stringify(selected)));
  }

  cut(): void {
    const selected = this.stateService.selectedElements();
    if (selected.length === 0) return;

    this.copy();

    const action = {
      type: 'remove' as const,
      elementsBefore: [...selected],
      label: `Cut ${selected.length > 1 ? selected.length + ' items' : selected[0].type}`,
    };

    selected.forEach((el) => this.stateService.removeElement(el.id));
    this.historyService.record(action);
  }

  paste(offset = 20): void {
    const items = this.clipboard();
    if (items.length === 0) return;

    const newIdsMap = new Map<string, string>();
    const newElements: WhiteboardElement[] = [];

    // First pass: create new IDs and basic element copies
    items.forEach((item) => {
      const newId = crypto.randomUUID();
      newIdsMap.set(item.id, newId);

      const newEl = {
        ...item,
        id: newId,
        x: item.x + offset,
        y: item.y + offset,
        zIndex: item.zIndex + 1,
      };

      newElements.push(newEl);
    });

    // Second pass: update anchor IDs if they point to other copied elements
    newElements.forEach((el) => {
      if (el.type === 'line' || el.type === 'arrow') {
        const data = el.data as LineElementData;
        if (data.startAnchor && newIdsMap.has(data.startAnchor.elementId)) {
          data.startAnchor = {
            ...data.startAnchor,
            elementId: newIdsMap.get(data.startAnchor.elementId)!,
          };
        }
        if (data.endAnchor && newIdsMap.has(data.endAnchor.elementId)) {
          data.endAnchor = {
            ...data.endAnchor,
            elementId: newIdsMap.get(data.endAnchor.elementId)!,
          };
        }
      }
    });

    this.stateService.clearSelection();
    newElements.forEach((el) => {
      this.stateService.addElement(el);
      this.stateService.selectElement(el.id, true);
    });

    this.historyService.record({
      type: 'add',
      elementsAfter: newElements,
      label: `Paste ${newElements.length > 1 ? newElements.length + ' items' : newElements[0].type}`,
    });

    // Update clipboard for next paste (cumulative offset)
    this.clipboard.set(JSON.parse(JSON.stringify(newElements)));
  }

  duplicate(): void {
    const originalClipboard = this.clipboard();
    this.copy();
    this.paste(20);
    this.clipboard.set(originalClipboard);
  }
}
