import { Injectable, effect, inject, signal } from '@angular/core';
import { Subject, debounceTime, takeUntil } from 'rxjs';
import { WhiteboardSignalRService } from './whiteboard-signalr.service';
import { WhiteboardStateService } from './whiteboard-state.service';

export type SaveStatus = 'idle' | 'saving' | 'saved' | 'error';

@Injectable({ providedIn: 'root' })
export class AutoSaveService {
  private readonly stateService = inject(WhiteboardStateService);
  private readonly signalRService = inject(WhiteboardSignalRService);

  readonly saveStatus = signal<SaveStatus>('idle');
  private readonly destroy$ = new Subject<void>();

  constructor() {
    this.stateService.viewportChangedLocally$
      .pipe(
        debounceTime(2000), // 2s debounce for viewport
        takeUntil(this.destroy$),
      )
      .subscribe(() => this.saveViewport());

    effect(() => {
      // Trigger whenever elements change to show "Saved" briefly
      this.stateService.elements();
      this.showSavedStatus();
    });
  }

  private showSavedStatus(): void {
    if (this.saveStatus() === 'saving') return;
    this.saveStatus.set('saved');
    setTimeout(() => {
      if (this.saveStatus() === 'saved') this.saveStatus.set('idle');
    }, 2000);
  }

  private async saveViewport(): Promise<void> {
    const board = this.stateService.currentBoard();
    if (!board) return;
    this.saveStatus.set('saving');

    const viewport = this.stateService.viewport();
    const viewportJson = JSON.stringify(viewport);

    try {
      await this.signalRService.sendViewportUpdate(viewportJson);
      this.saveStatus.set('saved');
      setTimeout(() => {
        if (this.saveStatus() === 'saved') this.saveStatus.set('idle');
      }, 2000);
    } catch {
      this.saveStatus.set('error');
    }
  }

  stop(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
