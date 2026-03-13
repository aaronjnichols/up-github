import { ChangeDetectionStrategy, Component, computed, inject, OnDestroy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Icon } from 'app/components/icon/icon';
import { Subject } from 'rxjs';
import { debounceTime, takeUntil } from 'rxjs/operators';
import { HistoryService } from '../../services/history.service';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { ElementData, ElementStyle } from '../../viewmodels/element-types';
import { isTextElement } from '../../viewmodels/type-guards';
import { WhiteboardElement } from '../../viewmodels/whiteboard-element';

@Component({
  selector: 'app-properties-panel',
  imports: [FormsModule, Icon],
  host: {
    class:
      'z-20 flex h-full w-80 max-w-full flex-none flex-col overflow-hidden rounded-2xl border border-base-300/70 bg-base-100/92 shadow-xl backdrop-blur',
  },
  template: `
    <div
      class="flex items-center justify-between border-b border-base-300/50 bg-base-200/45 px-4 py-3">
      <h3 class="text-[11px] font-semibold tracking-[0.18em] text-base-content/60 uppercase">
        Properties
      </h3>
      @if (selectedElements().length > 0) {
        <span class="badge badge-sm badge-primary">{{ selectedElements().length }}</span>
      }
    </div>

    <div class="flex flex-1 flex-col gap-1 overflow-y-auto p-3">
      @if (selectedElements().length === 0) {
        <div class="mt-1 space-y-3">
          <div class="rounded-xl border border-base-300/60 bg-base-100/75 p-3">
            <label
              for="boardName"
              class="form-label mb-1.5 text-xs font-medium tracking-wide text-base-content/60 uppercase">
              Board Name
            </label>
            <input
              id="boardName"
              type="text"
              maxlength="250"
              [ngModel]="currentBoard()?.name"
              (ngModelChange)="updateBoardName($event)"
              class="input-bordered input input-sm w-full truncate" />
          </div>

          <div class="rounded-xl border border-base-300/60 bg-base-100/75 p-3">
            <div class="mb-3 text-xs font-medium tracking-wide text-base-content/60 uppercase">
              Canvas
            </div>
            <div class="flex items-center justify-between py-1.5">
              <span class="text-base text-base-content/80">Show Grid</span>
              <input
                id="showGrid"
                type="checkbox"
                [ngModel]="showGrid()"
                (ngModelChange)="setShowGrid($event)"
                class="toggle toggle-primary toggle-sm" />
            </div>

            <div class="flex items-center justify-between py-1.5">
              <span class="text-base text-base-content/80">Snap to Grid</span>
              <input
                id="snapToGrid"
                type="checkbox"
                [ngModel]="snapToGrid()"
                (ngModelChange)="setSnapToGrid($event)"
                class="toggle toggle-primary toggle-sm" />
            </div>

            <div class="form-group mt-2">
              <label
                for="gridSize"
                class="form-label mb-1.5 text-xs font-medium tracking-wide text-base-content/60 uppercase">
                Grid Size
              </label>
              <select
                id="gridSize"
                [ngModel]="gridSize()"
                (ngModelChange)="setGridSize($event)"
                class="select-bordered select w-full select-sm">
                <option [ngValue]="5">5 px</option>
                <option [ngValue]="10">10 px</option>
                <option [ngValue]="15">15 px</option>
                <option [ngValue]="20">20 px</option>
                <option [ngValue]="25">25 px</option>
                <option [ngValue]="50">50 px</option>
                <option [ngValue]="100">100 px</option>
              </select>
            </div>
          </div>
        </div>
      } @else {
        <div class="space-y-4">
          @if (hasText()) {
            <div
              class="rounded-xl border border-base-300/60 bg-base-100/75 p-3 text-sm text-base-content/70">
              Double-click the selected text on the canvas to edit rich text formatting.
            </div>
          }

          <div class="space-y-3">
            <span class="text-sm font-medium tracking-wide text-base-content/60 uppercase"
              >Colors</span
            >
            <div
              class="grid gap-3"
              [class.grid-cols-1]="!showsFillColor()"
              [class.grid-cols-2]="showsFillColor()">
              <div class="form-control">
                <span class="label px-0 py-2">
                  <span class="label-text text-sm">Stroke</span>
                </span>
                <div class="flex items-center gap-1">
                  <input
                    id="strokeColor"
                    type="color"
                    [ngModel]="commonStrokeColor()"
                    (ngModelChange)="updateProperty('style', { strokeColor: $event })"
                    class="input h-7 w-14 cursor-pointer rounded-md p-0.5" />
                  <button
                    class="btn btn-square btn-ghost btn-xs"
                    (click)="resetStrokeColor()"
                    title="Reset to default">
                    <app-icon iconCode="refresh" class="text-xs"></app-icon>
                  </button>
                </div>
              </div>
              @if (showsFillColor()) {
                <div class="form-control">
                  <span class="label px-0 py-2">
                    <span class="label-text text-sm">Fill</span>
                  </span>
                  <div class="flex items-center gap-1">
                    <input
                      id="fillColor"
                      type="color"
                      [ngModel]="commonFillColor()"
                      (ngModelChange)="updateProperty('style', { fillColor: $event })"
                      class="input h-7 w-14 cursor-pointer rounded-md p-0.5" />
                    <button
                      class="btn btn-square btn-ghost btn-xs"
                      (click)="clearFillColor()"
                      title="Clear fill">
                      <app-icon iconCode="close" class="text-xs"></app-icon>
                    </button>
                  </div>
                </div>
              }
            </div>
          </div>

          <div class="divider my-2"></div>

          @if (showsStrokeWidth()) {
            <div class="form-group">
              <label
                for="strokeWidth"
                class="form-label mb-1.5 text-xs font-medium tracking-wide text-base-content/60 uppercase">
                Stroke Width
              </label>
              <div class="flex items-center gap-3">
                <input
                  id="strokeWidth"
                  type="range"
                  [ngModel]="commonStrokeWidth()"
                  (ngModelChange)="updateProperty('style', { strokeWidth: $event })"
                  class="range flex-1 range-primary range-xs"
                  min="1"
                  max="20"
                  step="1" />
                <span class="w-6 text-right font-mono text-base">{{ commonStrokeWidth() }}</span>
              </div>
            </div>
          }

          @if (isLineSelected()) {
            <div class="space-y-3">
              <span class="text-sm font-medium tracking-wide text-base-content/60 uppercase"
                >Line</span
              >

              <div class="grid grid-cols-2 gap-3">
                <div class="form-control">
                  <span class="label px-0 py-1">
                    <span class="label-text text-sm">Style</span>
                  </span>
                  <select
                    id="lineStyle"
                    [ngModel]="commonLineStyle()"
                    (ngModelChange)="updateProperty('style', { lineStyle: $event })"
                    class="select-bordered select w-full select-sm">
                    <option value="solid">Solid</option>
                    <option value="dashed">Dashed</option>
                    <option value="dotted">Dotted</option>
                  </select>
                </div>
                <div class="form-control">
                  <span class="label px-0 py-1">
                    <span class="label-text text-sm">Type</span>
                  </span>
                  <select
                    id="lineType"
                    [ngModel]="commonLineType()"
                    (ngModelChange)="updateProperty('style', { lineType: $event })"
                    class="select-bordered select w-full select-sm">
                    <option value="straight">Straight</option>
                    <option value="curved">Curved</option>
                    <option value="orthogonal">Orthogonal</option>
                  </select>
                </div>
              </div>

              <div class="grid grid-cols-2 gap-3">
                <div class="form-control">
                  <span class="label px-0 py-1">
                    <span class="label-text text-sm">Start</span>
                  </span>
                  <select
                    id="startArrow"
                    [ngModel]="commonStartArrow()"
                    (ngModelChange)="updateProperty('style', { startArrowHead: $event })"
                    class="select-bordered select w-full select-sm">
                    <option value="none">None</option>
                    <option value="arrow">Arrow</option>
                    <option value="hollow-arrow">Hollow</option>
                    <option value="dot">Dot</option>
                    <option value="square">Square</option>
                  </select>
                </div>
                <div class="form-control">
                  <span class="label px-0 py-1">
                    <span class="label-text text-sm">End</span>
                  </span>
                  <select
                    id="endArrow"
                    [ngModel]="commonEndArrow()"
                    (ngModelChange)="updateProperty('style', { endArrowHead: $event })"
                    class="select-bordered select w-full select-sm">
                    <option value="none">None</option>
                    <option value="arrow">Arrow</option>
                    <option value="hollow-arrow">Hollow</option>
                    <option value="dot">Dot</option>
                    <option value="square">Square</option>
                  </select>
                </div>
              </div>
            </div>
          }

          @if (hasText()) {
            <div class="divider my-2"></div>

            <div class="form-group">
              <label
                for="fontSize"
                class="form-label mb-1.5 text-xs font-medium tracking-wide text-base-content/60 uppercase">
                Font Size
              </label>
              <div class="flex items-center gap-3">
                <input
                  id="fontSize"
                  type="range"
                  [ngModel]="commonFontSize()"
                  (ngModelChange)="updateProperty('style', { fontSize: $event })"
                  class="range flex-1 range-primary range-xs"
                  min="8"
                  max="144"
                  step="1" />
                <span class="w-10 text-right font-mono text-base">{{ commonFontSize() }}px</span>
              </div>
            </div>
          }
        </div>
      }
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertiesPanel implements OnDestroy {
  private readonly stateService = inject(WhiteboardStateService);
  private readonly historyService = inject(HistoryService);

  private readonly destroy$ = new Subject<void>();
  private readonly historySubject = new Subject<{
    before: WhiteboardElement[];
    after: WhiteboardElement[];
  }>();

  protected readonly selectedElements = this.stateService.selectedElements;
  protected readonly currentBoard = this.stateService.currentBoard;
  protected readonly snapToGrid = this.stateService.snapToGrid;
  protected readonly showGrid = this.stateService.showGrid;
  protected readonly gridSize = this.stateService.gridSize;

  protected readonly commonStrokeColor = computed(() =>
    this.getCommonProperty((el) => el.style.strokeColor),
  );
  protected readonly commonFillColor = computed(() =>
    this.getCommonProperty((el) => el.style.fillColor),
  );
  protected readonly commonStrokeWidth = computed(() =>
    this.getCommonProperty((el) => el.style.strokeWidth),
  );
  protected readonly commonFontSize = computed(() =>
    this.getCommonProperty((el) => el.style.fontSize),
  );
  protected readonly commonLineStyle = computed(() =>
    this.getCommonProperty((el) => el.style.lineStyle),
  );
  protected readonly commonLineType = computed(() =>
    this.getCommonProperty((el) => el.style.lineType),
  );
  protected readonly commonStartArrow = computed(() =>
    this.getCommonProperty((el) => el.style.startArrowHead),
  );
  protected readonly commonEndArrow = computed(() =>
    this.getCommonProperty((el) => el.style.endArrowHead),
  );
  protected readonly hasText = computed(() =>
    this.selectedElements().some((el) => el.type === 'text' || el.type === 'sticky'),
  );
  protected readonly showsStrokeWidth = computed(() =>
    this.selectedElements().some((el) => !isTextElement(el)),
  );
  protected readonly showsFillColor = computed(() =>
    this.selectedElements().some(
      (el) => el.type === 'rectangle' || el.type === 'ellipse' || el.type === 'sticky',
    ),
  );

  protected readonly isLineSelected = computed(() =>
    this.selectedElements().some((el) => el.type === 'line' || el.type === 'arrow'),
  );

  constructor() {
    this.historySubject
      .pipe(debounceTime(300), takeUntil(this.destroy$))
      .subscribe(({ before, after }) => {
        this.historyService.record({
          type: 'update',
          elementsBefore: before,
          elementsAfter: after,
        });
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  private getCommonProperty<T>(selector: (el: WhiteboardElement) => T): T | undefined {
    const selected = this.selectedElements();
    if (selected.length === 0) return undefined;
    const first = selector(selected[0]);
    return selected.every((el) => selector(el) === first) ? first : undefined;
  }

  protected updateBoardName(name: string): void {
    this.stateService.updateBoardName(name);
  }

  protected setSnapToGrid(val: boolean): void {
    this.stateService.snapToGrid.set(val);
  }

  protected setShowGrid(val: boolean): void {
    this.stateService.showGrid.set(val);
  }

  protected setGridSize(val: number): void {
    this.stateService.gridSize.set(val);
  }

  protected updateProperty(path: string, value: Record<string, unknown>): void {
    const selected = this.selectedElements();
    if (selected.length === 0) return;

    const before = JSON.parse(JSON.stringify(selected));

    selected.forEach((el) => {
      const updates: Partial<WhiteboardElement> = {};
      if (path === 'style') {
        updates.style = { ...el.style, ...value } as ElementStyle;
      } else if (path === 'data') {
        updates.data = { ...el.data, ...value } as ElementData;
      }
      this.stateService.updateElement(el.id, updates);
    });

    const after = JSON.parse(JSON.stringify(this.stateService.selectedElements()));

    this.historySubject.next({ before, after });
  }

  protected clearFillColor(): void {
    this.updateProperty('style', { fillColor: 'transparent' });
  }

  protected resetStrokeColor(): void {
    this.updateProperty('style', { strokeColor: '#000000' });
  }
}
