import { CdkDragDrop, DragDropModule, moveItemInArray } from '@angular/cdk/drag-drop';
import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Icon } from 'app/components/icon/icon';
import { InputText } from 'app/components/input-text/input-text';
import { StatusDefinition } from '../../viewmodels/task';

@Component({
  selector: 'app-status-manager',
  imports: [CommonModule, DragDropModule, Icon, InputText, ReactiveFormsModule],
  template: `
    <div class="space-y-6">
      <!-- Create New Status -->
      @if (isAdmin()) {
        <div class="rounded-lg border border-base-300 bg-base-200/30 p-4">
          <h3 class="mb-4 text-sm font-bold tracking-wider text-base-content/50 uppercase">
            Create New Status
          </h3>

          <form [formGroup]="statusForm" (ngSubmit)="onCreate()" class="space-y-4">
            <div class="flex flex-col gap-4 md:flex-row md:items-end">
              <app-input-text
                label="Status Name"
                formControlName="name"
                [formControl]="statusForm.controls.name"
                placeholder="e.g., On Hold, Review, Blocked..."
                containerClasses="flex-1"
                autocomplete="off" />

              <div class="flex items-center gap-2">
                <div class="dropdown dropdown-end">
                  <button
                    id="new-status-color"
                    type="button"
                    tabindex="0"
                    class="h-12 w-12 rounded-xl border border-base-300 shadow-sm transition-all hover:scale-105 hover:shadow-md active:scale-95"
                    [style.background-color]="statusForm.get('color')?.value"
                    title="Pick color">
                    <span class="sr-only">Pick color</span>
                  </button>
                  <div
                    tabindex="0"
                    class="dropdown-content z-20 mt-1 w-52 rounded-xl border border-base-300 bg-base-100 p-3 shadow-2xl">
                    <div class="grid grid-cols-6 gap-2">
                      @for (color of colorPalette; track color) {
                        <button
                          type="button"
                          (click)="statusForm.patchValue({ color: color })"
                          class="h-6 w-6 rounded-full border border-base-300 transition-transform hover:scale-110 active:scale-95"
                          [style.background-color]="color"
                          [class.ring-2]="statusForm.get('color')?.value === color"
                          [class.ring-primary]="statusForm.get('color')?.value === color">
                          <span class="sr-only">Select color {{ color }}</span>
                        </button>
                      }
                    </div>
                  </div>
                </div>

                <button type="submit" class="btn btn-primary" [disabled]="statusForm.invalid">
                  <app-icon iconCode="add" />
                  Add Status
                </button>
              </div>
            </div>
          </form>
        </div>
      }

      <!-- Status List -->
      <div class="space-y-3">
        <h3 class="text-sm font-bold tracking-wider text-base-content/50 uppercase">
          Configured Statuses
        </h3>

        <div
          cdkDropList
          (cdkDropListDropped)="onDrop($event)"
          [cdkDropListDisabled]="!isAdmin()"
          class="space-y-2">
          @for (status of localStatuses(); track status.id) {
            <div
              cdkDrag
              [cdkDragDisabled]="status.isSystem"
              class="flex items-center gap-3 rounded-lg border border-base-300 bg-base-100 p-3"
              [class.cursor-move]="isAdmin() && !status.isSystem"
              [class.opacity-50]="status.isSystem">
              <div *cdkDragPlaceholder class="h-12 w-full rounded-lg bg-base-200"></div>

              @if (isAdmin() && !status.isSystem) {
                <div
                  cdkDragHandle
                  class="cursor-move text-base-content/30 hover:text-base-content/60">
                  <app-icon iconCode="drag_indicator" />
                </div>
              } @else {
                <div class="w-6"></div>
              }

              <div class="h-3 w-3 rounded-full" [style.background-color]="status.color"></div>

              <div class="flex-1">
                @if (editingId() === status.id) {
                  <div class="flex items-center gap-2" (focusout)="onFocusOut($event, status)">
                    <input
                      #editInput
                      type="text"
                      [value]="draftName()"
                      (input)="draftName.set(editInput.value)"
                      (keydown.enter)="onUpdate(status)"
                      (keydown.escape)="editingId.set(null)"
                      class="input-bordered input input-sm w-full max-w-xs font-bold" />

                    <div class="dropdown dropdown-end">
                      <button type="button" tabindex="0" class="btn btn-circle btn-ghost btn-xs">
                        <span class="sr-only">Change color</span>
                        <div
                          class="h-4 w-4 rounded-full border border-base-300"
                          [style.background-color]="status.color"></div>
                      </button>
                      <div
                        tabindex="0"
                        class="dropdown-content z-20 mt-1 w-52 rounded-xl border border-base-300 bg-base-100 p-3 shadow-2xl">
                        <div class="grid grid-cols-6 gap-2">
                          @for (color of colorPalette; track color) {
                            <button
                              type="button"
                              (click)="onColorChange(status, color)"
                              class="h-6 w-6 rounded-full border border-base-300 transition-transform hover:scale-110 active:scale-95"
                              [style.background-color]="color"
                              [class.ring-2]="status.color === color"
                              [class.ring-primary]="status.color === color">
                              <span class="sr-only">Set color to {{ color }}</span>
                            </button>
                          }
                        </div>
                      </div>
                    </div>
                  </div>
                } @else {
                  <div class="flex items-center gap-2">
                    <span class="font-bold">{{ status.name }}</span>
                    @if (status.isSystem) {
                      <span class="badge badge-ghost badge-xs tracking-tighter uppercase opacity-50"
                        >System</span
                      >
                    }
                  </div>
                }
              </div>

              <div class="flex gap-1">
                @if (!status.isSystem && isAdmin()) {
                  @if (editingId() !== status.id) {
                    <button
                      (click)="startEdit(status)"
                      class="btn btn-square btn-ghost btn-sm"
                      title="Rename">
                      <app-icon iconCode="edit" class="text-base" />
                    </button>
                  }
                  <button
                    (click)="delete.emit(status.id)"
                    class="btn btn-square text-error btn-ghost btn-sm"
                    title="Delete">
                    <app-icon iconCode="delete" class="text-base" />
                  </button>
                }
              </div>
            </div>
          }
        </div>

        @if (localStatuses().length === 0) {
          <div
            class="rounded-lg border border-dashed border-base-300 py-8 text-center text-base-content/40">
            No custom statuses defined.
          </div>
        }
      </div>
    </div>
  `,
  styles: [
    `
      .cdk-drag-preview {
        box-shadow:
          0 5px 5px -3px rgba(0, 0, 0, 0.2),
          0 8px 10px 1px rgba(0, 0, 0, 0.14),
          0 3px 14px 2px rgba(0, 0, 0, 0.12);
        border-radius: 8px;
        background: oklch(var(--b1));
        display: flex;
        align-items: center;
        padding: 0.75rem;
      }

      .cdk-drag-animating {
        transition: transform 250ms cubic-bezier(0, 0, 0.2, 1);
      }

      .cdk-drop-list-dragging .cdk-drag {
        transition: transform 250ms cubic-bezier(0, 0, 0.2, 1);
      }
    `,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusManager {
  private readonly fb = inject(FormBuilder);

  /** List of status definitions */
  readonly statuses = input.required<StatusDefinition[]>();

  /** Whether the current user has admin permissions */
  readonly isAdmin = input.required<boolean>();

  /** Emitted when a new status is created */
  readonly create = output<{ name: string; color: string }>();

  /** Emitted when a status is updated */
  readonly update = output<{ id: number; name: string; color: string }>();

  /** Emitted when a status is deleted */
  readonly delete = output<number>();

  /** Emitted when statuses are reordered */
  readonly reorder = output<number[]>();

  protected readonly editInput = viewChild<ElementRef<HTMLInputElement>>('editInput');

  protected readonly editingId = signal<number | null>(null);
  protected readonly draftName = signal<string>('');
  protected readonly localStatuses = signal<StatusDefinition[]>([]);

  protected readonly colorPalette = [
    '#64748b', // Slate
    '#ef4444', // Red
    '#f97316', // Orange
    '#f59e0b', // Amber
    '#eab308', // Yellow
    '#84cc16', // Lime
    '#22c55e', // Green
    '#10b981', // Emerald
    '#14b8a6', // Teal
    '#06b6d4', // Cyan
    '#0ea5e9', // Sky
    '#3b82f6', // Blue
    '#6366f1', // Indigo
    '#8b5cf6', // Violet
    '#a855f7', // Purple
    '#d946ef', // Fuchsia
    '#ec4899', // Pink
    '#f43f5e', // Rose
  ];

  protected readonly statusForm = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    color: ['#64748b', [Validators.required, Validators.pattern(/^#[0-9A-Fa-f]{6}$/)]],
  });

  constructor() {
    /** Keep local copy in sync with input for drag & drop UI responsiveness */
    effect(() => {
      this.localStatuses.set([...this.statuses()]);
    });
  }

  protected onCreate() {
    if (this.statusForm.invalid) return;
    const { name, color } = this.statusForm.getRawValue();

    // Check for duplicate name
    if (this.localStatuses().some((s) => s.name.toLowerCase() === name.toLowerCase())) {
      alert('A status with this name already exists.');
      return;
    }

    this.create.emit({ name, color });
    this.statusForm.reset({ name: '', color: '#64748b' });
  }

  protected startEdit(status: StatusDefinition) {
    this.draftName.set(status.name);
    this.editingId.set(status.id);
    setTimeout(() => this.editInput()?.nativeElement.focus(), 0);
  }

  protected onUpdate(status: StatusDefinition) {
    if (this.editingId() === null) return;
    const newName = this.draftName().trim();
    if (!newName) return;

    if (newName !== status.name) {
      // Check for duplicate name (excluding itself)
      if (
        this.localStatuses().some(
          (s) => s.id !== status.id && s.name.toLowerCase() === newName.toLowerCase(),
        )
      ) {
        alert('A status with this name already exists.');
        return;
      }

      this.update.emit({ id: status.id, name: newName, color: status.color });
    }

    this.editingId.set(null);
  }

  protected onFocusOut(event: FocusEvent, status: StatusDefinition) {
    const relatedTarget = event.relatedTarget as HTMLElement;
    const container = event.currentTarget as HTMLElement;
    if (relatedTarget && container.contains(relatedTarget)) {
      return;
    }
    this.onUpdate(status);
  }

  protected onColorChange(status: StatusDefinition, color: string) {
    const name = this.draftName().trim() || status.name;
    this.update.emit({ id: status.id, name, color });
    // If we're editing name too, don't close the edit mode
  }

  protected onDrop(event: CdkDragDrop<StatusDefinition[]>) {
    if (event.previousIndex === event.currentIndex) return;

    const list = [...this.localStatuses()];
    moveItemInArray(list, event.previousIndex, event.currentIndex);

    // Keep Completed at the end
    const completedIndex = list.findIndex((s) => s.name === 'Completed');
    if (completedIndex !== -1 && completedIndex !== list.length - 1) {
      const [completed] = list.splice(completedIndex, 1);
      list.push(completed);
    }

    this.localStatuses.set(list);
    this.reorder.emit(list.map((s) => s.id));
  }
}
