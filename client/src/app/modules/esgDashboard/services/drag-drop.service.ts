import { Injectable, signal } from '@angular/core';

export type DraggedItem = {
  type: 'card' | 'chart' | 'section';
  id: number;
  sourceSectionId: number | null;
};

@Injectable({
  providedIn: 'root',
})
export class DragDropService {
  readonly draggedItem = signal<DraggedItem | null>(null);
  readonly dropTargetSectionId = signal<number | null | 'root'>(null);

  startDrag(item: DraggedItem): void {
    this.draggedItem.set(item);
  }

  setDropTarget(sectionId: number | null | 'root'): void {
    this.dropTargetSectionId.set(sectionId);
  }

  endDrag(): void {
    this.draggedItem.set(null);
    this.dropTargetSectionId.set(null);
  }

  canDrop(): boolean {
    const item = this.draggedItem();
    if (!item) return false;
    if (item.type === 'section') return false;
    return true;
  }
}
