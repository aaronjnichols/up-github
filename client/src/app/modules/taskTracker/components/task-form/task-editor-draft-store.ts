import { Injectable, signal } from '@angular/core';

import { TaskFormDraft } from './task-form';

@Injectable()
export class TaskEditorDraftStore {
  readonly draft = signal<TaskFormDraft | null>(null);

  clear() {
    this.draft.set(null);
  }
}
