import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  OnDestroy,
  OnInit,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { ConnectionStatusComponent } from 'app/components/connection-status/connection-status';
import { Icon } from 'app/components/icon/icon';
import { Modal } from 'app/components/modal/modal';
import { MemberPicker } from 'app/components/user/member-picker/member-picker';
import { CurrentUserService } from 'app/services/current-user/current-user-service';
import { TelemetryContextService } from 'app/services/telemetry/telemetry-context-service';
import { isEditableElement } from 'app/utils/dom-utils';
import { CanvasRenderer } from '../../components/canvas-renderer/canvas-renderer';
import { HistoryPanel } from '../../components/history-panel/history-panel';
import {
  InlineTextEditor,
  TextEditResult,
} from '../../components/inline-text-editor/inline-text-editor';
import { PropertiesPanel } from '../../components/properties-panel/properties-panel';
import { RemoteCursorsComponent } from '../../components/remote-cursors/remote-cursors';
import { SaveIndicator } from '../../components/save-indicator/save-indicator';
import { ToolPalette } from '../../components/tool-palette/tool-palette';
import { UserPresenceComponent } from '../../components/user-presence/user-presence';
import { AutoSaveService } from '../../services/auto-save.service';
import { CanvasEventHandlerService } from '../../services/canvas-event-handler.service';
import { ClipboardService } from '../../services/clipboard.service';
import { HistoryService } from '../../services/history.service';
import { KeyboardShortcutService } from '../../services/keyboard-shortcut.service';
import { WhiteboardApiService } from '../../services/whiteboard-api.service';
import { WhiteboardSignalRService } from '../../services/whiteboard-signalr.service';
import { WhiteboardStateService } from '../../services/whiteboard-state.service';
import { getTextElementRichText } from '../../utils/text-content';
import { ImageElementData, TextElementData } from '../../viewmodels/element-types';
import { ToolType } from '../../viewmodels/tool-types';
import { WhiteboardElement } from '../../viewmodels/whiteboard-element';

export function normalizeEditedTextFrame(
  before: Pick<WhiteboardElement, 'x' | 'y' | 'width' | 'height'>,
  newWidth: number,
  newHeight: number,
): Pick<WhiteboardElement, 'x' | 'y' | 'width' | 'height'> {
  return {
    x: before.width < 0 ? before.x + before.width : before.x,
    y: before.height < 0 ? before.y + before.height : before.y,
    width: newWidth,
    height: newHeight,
  };
}

export function hasTextEditChanges(
  before: Pick<WhiteboardElement, 'width' | 'height' | 'data'>,
  result: Pick<TextEditResult, 'newText' | 'newWidth' | 'newHeight' | 'richText'>,
): boolean {
  const beforeData = before.data as TextElementData;
  const previousRichText = getTextElementRichText(beforeData);

  return (
    result.newText !== beforeData.text ||
    JSON.stringify(result.richText) !== JSON.stringify(previousRichText) ||
    result.newWidth !== Math.abs(before.width) ||
    result.newHeight !== Math.abs(before.height)
  );
}

@Component({
  selector: 'app-board-canvas',
  imports: [
    CanvasRenderer,
    ConnectionStatusComponent,
    HistoryPanel,
    Icon,
    InlineTextEditor,
    MemberPicker,
    Modal,
    PropertiesPanel,
    RemoteCursorsComponent,
    SaveIndicator,
    ToolPalette,
    UserPresenceComponent,
  ],
  host: {
    '(window:blur)': 'onWindowBlur()',
    '(window:paste)': 'handlePaste($event)',
    '(window:mouseup)': 'onWindowMouseUp()',
    '(window:keyup)': 'handleKeyUp($event)',
    '(window:keydown)': 'handleKeyDown($event)',
  },
  template: `
    <div
      class="fixed inset-0 overflow-hidden bg-linear-to-br from-base-200/50 via-base-100 to-base-200/30">
      <div
        class="absolute top-3 right-4 left-16 z-40 flex h-14 items-center justify-between rounded-2xl border border-base-300/70 bg-base-100/90 px-3 shadow-lg backdrop-blur">
        <div class="flex items-center gap-3">
          <button
            class="btn aspect-square btn-ghost btn-sm"
            (click)="goBack()"
            title="Back to boards">
            <app-icon iconCode="arrow_back"></app-icon>
          </button>
          <div class="h-6 w-px bg-base-300"></div>
          <div class="flex min-w-0 flex-col">
            @if (isEditingBoardName()) {
              <input
                id="boardTitleInput"
                type="text"
                maxlength="250"
                class="input input-xs h-7 w-56 input-ghost px-2 text-sm font-semibold"
                [value]="boardNameDraft()"
                (input)="onBoardNameDraftInput($event)"
                (blur)="commitBoardNameEdit()"
                (keydown.enter)="commitBoardNameEdit()"
                (keydown.escape)="cancelBoardNameEdit()" />
            } @else {
              <h1
                class="truncate text-sm font-semibold"
                title="Double-click to rename board"
                (dblclick)="startBoardNameEdit()">
                {{ currentBoard()?.name }}
              </h1>
            }
            <span class="text-[11px] text-base-content/55">Collaborative whiteboard</span>
          </div>
        </div>

        <div class="flex items-center gap-1.5">
          <app-user-presence></app-user-presence>
          <div class="mx-1 hidden h-6 w-px bg-base-300 lg:block"></div>
          <div class="hidden lg:block">
            <app-save-indicator></app-save-indicator>
          </div>
          <div class="mx-1 h-6 w-px bg-base-300"></div>
          <button
            class="btn aspect-square btn-ghost btn-sm"
            [disabled]="!canUndo()"
            (click)="undo()"
            title="Undo (Ctrl+Z)">
            <app-icon iconCode="undo"></app-icon>
          </button>
          <button
            class="btn aspect-square btn-ghost btn-sm"
            [disabled]="!canRedo()"
            (click)="redo()"
            title="Redo (Ctrl+Y)">
            <app-icon iconCode="redo"></app-icon>
          </button>
          <div class="mx-1 h-6 w-px bg-base-300"></div>
          <button
            class="btn min-w-14 btn-ghost btn-sm"
            (click)="resetView()"
            title="Reset view (0)">
            {{ zoomPercent() }}%
          </button>
          <div class="mx-1 h-6 w-px bg-base-300"></div>
          <button
            class="btn aspect-square btn-ghost btn-sm"
            [class.btn-primary]="showHistory()"
            (click)="showHistory.set(!showHistory())"
            title="Toggle History (Ctrl+Shift+H)">
            <app-icon iconCode="history"></app-icon>
          </button>
          <button
            class="btn aspect-square btn-ghost btn-sm"
            [class.btn-primary]="showProperties()"
            (click)="showProperties.set(!showProperties())"
            title="Toggle Properties (Ctrl+,)">
            <app-icon iconCode="tune"></app-icon>
          </button>
          <button
            class="btn aspect-square btn-ghost btn-sm"
            (click)="showSettings.set(true)"
            title="Settings">
            <app-icon iconCode="settings"></app-icon>
          </button>
        </div>
      </div>

      <div
        class="relative h-full w-full overflow-hidden bg-base-100"
        (mousedown)="onMouseDown($event)"
        (mousemove)="onMouseMove($event)"
        (dblclick)="onDoubleClick($event)"
        (wheel)="onWheel($event)">
        <app-canvas-renderer
          [editingElementId]="editingElement()?.id ?? null"></app-canvas-renderer>

        <app-remote-cursors [viewport]="viewport()"></app-remote-cursors>

        @if (editingElement(); as el) {
          <app-inline-text-editor
            [element]="el"
            (finished)="onTextEditFinished($event)"
            (cancelled)="cancelEditing()">
          </app-inline-text-editor>
        }

        @if (eventHandler.hoveredLine(); as h) {
          <div
            class="pointer-events-none absolute z-60 -translate-x-1/2 -translate-y-full rounded bg-neutral px-2 py-1 text-xs text-neutral-content shadow-lg"
            [style.left.px]="h.x"
            [style.top.px]="h.y - 10">
            Alt + Click to add elbow
          </div>
        }

        <div
          class="pointer-events-none absolute right-4 bottom-4 z-30 rounded-full border border-base-300/80 bg-base-100/90 px-3 py-1.5 text-[11px] text-base-content/60 shadow-sm">
          Hold <span class="font-semibold text-base-content/75">Space</span> to pan
        </div>
      </div>

      <div class="pointer-events-none absolute inset-0 z-30">
        <div class="pointer-events-auto absolute top-20 left-16">
          <app-tool-palette></app-tool-palette>
        </div>
        @if (showHistory()) {
          <div [class]="historyPanelContainerClass()">
            <app-history-panel></app-history-panel>
          </div>
        }
        @if (showProperties()) {
          <div class="pointer-events-auto absolute top-20 right-4 bottom-4">
            <app-properties-panel></app-properties-panel>
          </div>
        }
      </div>

      <app-connection-status></app-connection-status>

      <!-- Settings Modal -->
      <app-modal
        [(visible)]="showSettings"
        title="Board Settings"
        width="Large"
        height="Large"
        [overflowVisible]="true">
        @if (showSettings()) {
          <div class="flex h-150 min-h-0 flex-col overflow-hidden">
            <div class="sticky -top-4 z-10 -mx-4 bg-base-100 px-4 pt-4 pb-2">
              <div class="tabs-box tabs bg-base-300/50">
                <button
                  class="tab text-xs font-bold uppercase transition-all"
                  [class.tab-active]="settingsTab() === 'general'"
                  (click)="settingsTab.set('general')">
                  General
                </button>
                @if (isAdmin()) {
                  <button
                    class="tab text-xs font-bold uppercase transition-all"
                    [class.tab-active]="settingsTab() === 'members'"
                    (click)="settingsTab.set('members')">
                    Collaboration
                  </button>
                }
              </div>
            </div>

            <div class="min-h-0 flex-1 overflow-y-auto px-2 py-4">
              @switch (settingsTab()) {
                @case ('general') {
                  <div class="space-y-6">
                    <div class="form-control">
                      <label class="label" for="boardName">
                        <span class="label-text font-bold">Board Name</span>
                      </label>
                      <div class="flex gap-2">
                        <input
                          type="text"
                          id="boardName"
                          #nameInput
                          [value]="currentBoard()?.name"
                          class="input-bordered input flex-1" />
                        <button class="btn btn-primary" (click)="onUpdateName(nameInput.value)">
                          Update
                        </button>
                      </div>
                    </div>

                    @if (isAdmin()) {
                      <div class="divider"></div>
                      <div class="rounded-xl border border-error/20 bg-error/5 p-6">
                        <h3 class="mb-2 text-sm font-bold tracking-wider text-error uppercase">
                          Danger Zone
                        </h3>
                        <p class="mb-4 text-sm text-base-content/70">
                          Once you delete a board, there is no going back. Please be certain.
                        </p>
                        <button class="btn btn-outline btn-sm btn-error" (click)="onDeleteBoard()">
                          <app-icon iconCode="delete" class="mr-1"></app-icon>
                          Delete Board
                        </button>
                      </div>
                    }
                  </div>
                }
                @case ('members') {
                  <app-member-picker
                    [members]="boardMembers()"
                    [owner]="boardOwner()"
                    [showRoleSelector]="true"
                    [currentUserEmail]="currentUserEmail()"
                    [modulePath]="'whiteboard'"
                    (memberAdded)="onMemberAdded($event)"
                    (memberRemoved)="onMemberRemoved($event)"
                    (roleUpdated)="onRoleChanged($event.email, $event.role)" />
                }
              }
            </div>
          </div>
        }
      </app-modal>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardCanvas implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly apiService = inject(WhiteboardApiService);
  private readonly stateService = inject(WhiteboardStateService);
  private readonly historyService = inject(HistoryService);
  private readonly autoSaveService = inject(AutoSaveService);
  private readonly keyboardService = inject(KeyboardShortcutService);
  private readonly signalRService = inject(WhiteboardSignalRService);
  private readonly clipboardService = inject(ClipboardService);
  private readonly currentUserService = inject(CurrentUserService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly telemetryContextService = inject(TelemetryContextService);

  protected readonly eventHandler = inject(CanvasEventHandlerService);

  protected readonly currentBoard = this.stateService.currentBoard;
  protected readonly isAdmin = this.stateService.isAdmin;
  protected readonly canUndo = this.historyService.canUndo;
  protected readonly canRedo = this.historyService.canRedo;
  protected readonly viewport = this.stateService.viewport;
  protected readonly zoomPercent = computed(() => Math.round(this.viewport().zoom * 100));

  protected readonly showHistory = signal(false);
  protected readonly showProperties = signal(false);
  protected readonly showSettings = signal(false);
  protected readonly settingsTab = signal<'general' | 'members'>('general');
  protected readonly editingElement = signal<WhiteboardElement | null>(null);
  protected readonly isEditingBoardName = signal(false);
  protected readonly boardNameDraft = signal('');
  protected readonly currentUserEmail = signal<string | null>(null);

  protected readonly boardMembers = computed(
    () =>
      this.currentBoard()?.members?.map((m) => ({
        userId: m.user.id,
        email: m.user.email,
        displayName: m.user.displayName,
        photoUrl: m.user.photoUrl,
        role: m.role,
      })) || [],
  );

  protected readonly boardOwner = computed(() => {
    const owner = this.currentBoard()?.owner;
    return owner
      ? {
          userId: owner.id,
          email: owner.email,
          displayName: owner.displayName,
          photoUrl: owner.photoUrl,
        }
      : null;
  });
  protected readonly historyPanelContainerClass = computed(() =>
    this.showProperties()
      ? 'pointer-events-auto absolute top-20 right-4 bottom-4 lg:right-88'
      : 'pointer-events-auto absolute top-20 right-4 bottom-4',
  );

  private readonly spacePressed = signal(false);
  private readonly cursorUpdateInterval = 50;
  private previousTool: ToolType;
  private lastCursorUpdate = 0;

  constructor() {
    this.previousTool = this.stateService.currentTool();
    effect(() => {
      const currentTool = this.stateService.currentTool();
      if (currentTool !== this.previousTool && this.editingElement()) {
        this.cancelEditing();
      }
      this.previousTool = currentTool;
    });
  }

  ngOnInit(): void {
    this.currentUserService.getUser().subscribe((user) => {
      this.currentUserEmail.set(user.name || null);
    });
    this.route.params.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const id = +params['id'];
      this.loadBoard(id);
    });
  }

  ngOnDestroy(): void {
    this.stateService.flushPendingElementUpdates();
    this.autoSaveService.stop();
    this.historyService.clear();
    this.eventHandler.resetState();
    this.signalRService.leaveBoard();
  }

  private loadBoard(id: number): void {
    this.telemetryContextService.setOperationContext('Whiteboard.Board.Load', 'whiteboard');
    this.telemetryContextService.recordAction('submit', 'Loaded Whiteboard Board');
    this.apiService.getBoard(id).subscribe({
      next: (board) => {
        this.stateService.setBoard(board);
        this.signalRService.joinBoard(id);
      },
      error: () => this.router.navigate(['/whiteboard']),
    });
  }

  protected goBack(): void {
    this.router.navigate(['/whiteboard']);
  }

  protected startBoardNameEdit(): void {
    const name = this.currentBoard()?.name;
    if (!name) {
      return;
    }

    this.boardNameDraft.set(name);
    this.isEditingBoardName.set(true);

    setTimeout(() => {
      const input = document.getElementById('boardTitleInput') as HTMLInputElement | null;
      input?.focus();
      input?.select();
    }, 0);
  }

  protected onBoardNameDraftInput(event: Event): void {
    const target = event.target as HTMLInputElement;
    this.boardNameDraft.set(target.value);
  }

  protected commitBoardNameEdit(): void {
    if (!this.isEditingBoardName()) {
      return;
    }

    const updatedName = this.boardNameDraft().trim();
    this.isEditingBoardName.set(false);

    if (updatedName.length === 0) {
      this.boardNameDraft.set(this.currentBoard()?.name ?? '');
      return;
    }

    this.onUpdateName(updatedName);
  }

  protected cancelBoardNameEdit(): void {
    this.isEditingBoardName.set(false);
    this.boardNameDraft.set(this.currentBoard()?.name ?? '');
  }

  protected undo(): void {
    this.historyService.undo();
  }

  protected redo(): void {
    this.historyService.redo();
  }

  protected resetView(): void {
    this.stateService.setViewport({ x: 0, y: 0, zoom: 1.0 });
  }

  onWindowBlur(): void {
    this.spacePressed.set(false);
    this.eventHandler.resetState();
  }

  onWindowMouseUp(): void {
    this.onMouseUp();
  }

  handleKeyUp(event: KeyboardEvent): void {
    if (isEditableElement(event.target) || isEditableElement(document.activeElement)) {
      return;
    }

    const action = this.keyboardService.handleKeyUp(event);
    if (action.type === 'toggleSpace') {
      this.spacePressed.set(false);
    }
  }

  handleKeyDown(event: KeyboardEvent): void {
    if (isEditableElement(event.target) || isEditableElement(document.activeElement)) {
      return;
    }

    const action = this.keyboardService.handleKeyDown(event, !!this.editingElement());

    if (action.type === 'toggleSpace') {
      this.spacePressed.set(action.pressed);
      return;
    }

    if (action.type === 'delete') {
      this.eventHandler.deleteSelected();
      return;
    }

    if (action.type === 'move') {
      const delta = event.shiftKey ? 10 : 1;
      let dx = 0;
      let dy = 0;

      switch (event.key) {
        case 'ArrowLeft':
          dx = -delta;
          break;
        case 'ArrowRight':
          dx = delta;
          break;
        case 'ArrowUp':
          dy = -delta;
          break;
        case 'ArrowDown':
          dy = delta;
          break;
      }

      if (dx !== 0 || dy !== 0) {
        this.eventHandler.moveSelected(dx, dy);
      }
      return;
    }

    if (action.type === 'copy') {
      this.clipboardService.copy();
      return;
    }

    if (action.type === 'cut') {
      this.clipboardService.cut();
      return;
    }

    if (action.type === 'paste') {
      return;
    }

    if (action.type === 'duplicate') {
      this.clipboardService.duplicate();
      return;
    }

    if (action.type === 'toggleProperties') {
      this.showProperties.set(!this.showProperties());
      return;
    }

    if (action.type === 'toggleHistory') {
      this.showHistory.set(!this.showHistory());
      return;
    }

    this.keyboardService.executeAction(action);
  }

  protected handlePaste(event: ClipboardEvent): void {
    if (isEditableElement(document.activeElement)) {
      return;
    }

    const clipboardItems = Array.from(event.clipboardData?.items ?? []);
    const imageItem = clipboardItems.find((item) => item.type.startsWith('image/'));

    if (imageItem) {
      const imageFile = imageItem.getAsFile();
      if (!imageFile) {
        return;
      }

      event.preventDefault();
      this.pasteScreenshot(imageFile);
      return;
    }

    if (this.clipboardService.hasContent()) {
      event.preventDefault();
      this.clipboardService.paste();
    }
  }

  private async pasteScreenshot(file: File): Promise<void> {
    const imageSrc = await this.readFileAsDataUrl(file);
    const imageDimensions = await this.getImageDimensions(imageSrc);
    if (!imageDimensions) {
      return;
    }

    const canvasRect = document.querySelector('app-canvas-renderer')?.getBoundingClientRect();
    const canvasWidth = canvasRect?.width ?? window.innerWidth;
    const canvasHeight = canvasRect?.height ?? window.innerHeight;
    const viewport = this.viewport();
    const maxWidth = (canvasWidth * 0.6) / viewport.zoom;
    const maxHeight = (canvasHeight * 0.6) / viewport.zoom;
    const scale = Math.min(1, maxWidth / imageDimensions.width, maxHeight / imageDimensions.height);
    const width = Math.max(80, Math.round(imageDimensions.width * scale));
    const height = Math.max(80, Math.round(imageDimensions.height * scale));
    const centerX = canvasWidth / 2 / viewport.zoom + viewport.x;
    const centerY = canvasHeight / 2 / viewport.zoom + viewport.y;

    const imageElement: WhiteboardElement = {
      id: crypto.randomUUID(),
      type: 'image',
      x: centerX - width / 2,
      y: centerY - height / 2,
      width,
      height,
      rotation: 0,
      zIndex: this.stateService.elements().length,
      style: {
        strokeColor: 'transparent',
        fillColor: 'transparent',
        strokeWidth: 0,
        fontSize: 16,
        fontFamily: 'sans-serif',
      },
      data: { src: imageSrc } as ImageElementData,
    };

    this.stateService.addElement(imageElement);
    this.stateService.clearSelection();
    this.stateService.selectElement(imageElement.id);
    this.historyService.record({
      type: 'add',
      label: 'Paste screenshot',
      elementsAfter: [imageElement],
    });
  }

  private readFileAsDataUrl(file: File): Promise<string> {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(reader.result as string);
      reader.onerror = () => reject(new Error('Failed to read image file'));
      reader.readAsDataURL(file);
    });
  }

  private getImageDimensions(src: string): Promise<{ width: number; height: number } | null> {
    return new Promise((resolve) => {
      const img = new Image();
      img.onload = () => resolve({ width: img.naturalWidth, height: img.naturalHeight });
      img.onerror = () => resolve(null);
      img.src = src;
    });
  }

  protected onMouseDown(event: MouseEvent): void {
    if (this.editingElement()) return;

    const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
    const pos = { x: event.clientX - rect.left, y: event.clientY - rect.top };

    const result = this.eventHandler.handleMouseDown(
      pos,
      this.stateService.currentTool(),
      this.spacePressed(),
      event.button,
      event.altKey,
      event.ctrlKey || event.metaKey,
    );

    if (result.shouldStartEditing) {
      (event.target as HTMLElement).style.cursor = 'grabbing';
    }
  }

  protected onDoubleClick(event: MouseEvent): void {
    const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
    const pos = { x: event.clientX - rect.left, y: event.clientY - rect.top };

    const result = this.eventHandler.handleDoubleClick(pos);

    if (result.shouldStartEditing) {
      this.beginEditing(result.element);
    }
  }

  protected onMouseMove(event: MouseEvent): void {
    const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
    const pos = { x: event.clientX - rect.left, y: event.clientY - rect.top };

    const cursor = this.eventHandler.handleMouseMove(
      pos,
      this.stateService.currentTool(),
      this.spacePressed(),
      event.shiftKey,
      event.ctrlKey || event.metaKey,
    );

    (event.target as HTMLElement).style.cursor = cursor;

    // Send throttled cursor updates
    const now = Date.now();
    if (now - this.lastCursorUpdate >= this.cursorUpdateInterval) {
      const viewport = this.viewport();
      const canvasX = pos.x / viewport.zoom + viewport.x;
      const canvasY = pos.y / viewport.zoom + viewport.y;
      this.signalRService.sendCursorUpdate(canvasX, canvasY);
      this.lastCursorUpdate = now;
    }
  }

  protected onMouseUp(): void {
    const result = this.eventHandler.handleMouseUp();
    this.stateService.flushPendingElementUpdates();

    if (result.shouldStartEditing) {
      this.beginEditing(result.element);
    }
  }

  protected onWheel(event: WheelEvent): void {
    if (this.editingElement()) return;
    event.preventDefault();

    const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
    const pos = { x: event.clientX - rect.left, y: event.clientY - rect.top };

    this.eventHandler.handleWheel(pos, event.deltaX, event.deltaY, event.ctrlKey || event.metaKey);
  }

  protected onTextEditFinished(result: TextEditResult): void {
    const state = this.eventHandler.state();
    const before = state.elementsBeforeAction[0];
    const current = this.stateService.elements().find((e) => e.id === result.elementId);

    if (current && before && hasTextEditChanges(before, result)) {
      const normalizedFrame = normalizeEditedTextFrame(before, result.newWidth, result.newHeight);
      const after = {
        ...current,
        ...normalizedFrame,
        data: {
          ...current.data,
          text: result.newText,
          richText: result.richText,
          richHtml: result.richHtml,
        } as TextElementData,
      };

      this.stateService.updateElement(result.elementId, {
        ...normalizedFrame,
        data: {
          ...current.data,
          text: result.newText,
          richText: result.richText,
          richHtml: result.richHtml,
        } as TextElementData,
      });

      this.historyService.record({
        type: 'update',
        elementsBefore: state.elementsBeforeAction,
        elementsAfter: [after],
      });
    }

    this.editingElement.set(null);
  }

  protected cancelEditing(): void {
    this.editingElement.set(null);
  }

  private beginEditing(element: WhiteboardElement): void {
    this.previousTool = this.stateService.currentTool();
    this.editingElement.set(element);
  }

  protected onUpdateName(name: string): void {
    const board = this.currentBoard();
    if (board && name && name !== board.name) {
      this.telemetryContextService.setOperationContext('Whiteboard.Board.Save', 'whiteboard');
      this.telemetryContextService.recordAction('save', 'Updated Whiteboard Board Name');
      this.apiService.updateBoard(board.id, { ...board, name }).subscribe(() => {
        this.stateService.updateBoardName(name);
      });
    }
  }

  protected onDeleteBoard(): void {
    const board = this.currentBoard();
    if (board && confirm(`Are you sure you want to delete "${board.name}"?`)) {
      this.telemetryContextService.setOperationContext('Whiteboard.Board.Delete', 'whiteboard');
      this.telemetryContextService.recordAction('submit', 'Deleted Whiteboard Board');
      this.apiService.deleteBoard(board.id).subscribe(() => {
        this.router.navigate(['/whiteboard']);
      });
    }
  }

  protected onMemberAdded(member: {
    userId: string;
    email: string;
    displayName: string;
    role: string;
  }): void {
    const board = this.currentBoard();
    if (board) {
      this.telemetryContextService.setOperationContext('Whiteboard.Board.AddMember', 'whiteboard');
      this.telemetryContextService.recordAction('submit', 'Added Whiteboard Collaborator');
      this.apiService
        .addMember(board.id, {
          role: member.role,
          user: {
            id: member.userId,
            email: member.email,
            displayName: member.displayName,
          },
        })
        .subscribe((newMember) => {
          this.stateService.addMemberToState(newMember);
        });
    }
  }

  protected onMemberRemoved(email: string): void {
    const board = this.currentBoard();
    if (board) {
      this.telemetryContextService.setOperationContext(
        'Whiteboard.Board.RemoveMember',
        'whiteboard',
      );
      this.telemetryContextService.recordAction('submit', 'Removed Whiteboard Collaborator');
      this.apiService.removeMember(board.id, email).subscribe(() => {
        this.stateService.removeMemberFromState(email);
      });
    }
  }

  protected onRoleChanged(email: string, role: string): void {
    const board = this.currentBoard();
    if (board) {
      this.telemetryContextService.setOperationContext(
        'Whiteboard.Board.UpdateMemberRole',
        'whiteboard',
      );
      this.telemetryContextService.recordAction('save', 'Updated Whiteboard Collaborator Role');
      this.apiService.updateMemberRole(board.id, email, role).subscribe(() => {
        this.stateService.updateMemberRoleInState(email, role);
      });
    }
  }
}
