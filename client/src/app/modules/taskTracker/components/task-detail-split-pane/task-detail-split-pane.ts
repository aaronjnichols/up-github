import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  effect,
  input,
  signal,
  viewChild,
} from '@angular/core';

@Component({
  selector: 'app-task-detail-split-pane',
  template: `
    <div #container class="flex h-full min-h-0 flex-1 overflow-hidden">
      <div class="min-w-0 flex-1 overflow-hidden">
        <ng-content select="[splitPaneMain]" />
      </div>

      @if (showDetail()) {
        <div class="relative hidden h-full shrink-0 lg:block" [style.width.px]="detailPaneWidth()">
          <div
            role="separator"
            tabindex="0"
            aria-label="Resize task details"
            aria-orientation="vertical"
            class="group absolute top-0 left-0 z-10 hidden h-full w-4 -translate-x-1/2 cursor-col-resize touch-none items-center justify-center focus:outline-none lg:flex"
            [attr.aria-valuemax]="allowedMaxDetailWidth()"
            [attr.aria-valuemin]="effectiveMinDetailWidth()"
            [attr.aria-valuenow]="detailPaneWidth()"
            (keydown)="onSeparatorKeyDown($event)"
            (pointerdown)="onResizeStart($event)">
            <span
              class="h-18 w-[3px] rounded-full bg-base-300/70 shadow-[0_0_0_1px_rgba(255,255,255,0.04)] transition-all duration-150 group-hover:h-24 group-hover:bg-primary/70 group-focus:h-24 group-focus:bg-primary/70 group-focus:ring-2 group-focus:ring-primary/30"></span>
          </div>
          <div class="h-full border-l border-base-300 bg-base-100">
            <ng-content select="[splitPaneDetail]" />
          </div>
        </div>
      }
    </div>
  `,
  host: {
    '(document:pointercancel)': 'onResizeEnd()',
    '(document:pointermove)': 'onDocumentPointerMove($event)',
    '(document:pointerup)': 'onResizeEnd()',
    '(window:resize)': 'onWindowResize()',
    class: 'block h-full min-h-0 flex-1 overflow-hidden',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskDetailSplitPane {
  readonly showDetail = input(false);
  readonly defaultDetailWidth = input(672);
  readonly maxDetailWidth = input(960);
  readonly minDetailWidth = input(440);
  readonly minMainWidth = input(520);

  protected readonly container = viewChild<ElementRef<HTMLDivElement>>('container');
  protected readonly detailPaneWidth = signal(this.defaultDetailWidth());
  protected readonly isResizing = signal(false);
  protected readonly layoutVersion = signal(0);
  protected readonly allowedMaxDetailWidth = computed(() => this.getAllowedMaxDetailWidth());
  protected readonly effectiveMinDetailWidth = computed(() =>
    Math.min(this.minDetailWidth(), this.allowedMaxDetailWidth()),
  );

  constructor() {
    effect(() => {
      if (!this.showDetail()) {
        this.onResizeEnd();
        return;
      }

      queueMicrotask(() => {
        this.layoutVersion.update((version) => version + 1);
        this.detailPaneWidth.set(this.getClampedDetailWidth(this.detailPaneWidth()));
      });
    });
  }

  protected onResizeStart(event: PointerEvent) {
    event.preventDefault();
    this.isResizing.set(true);
    document.body.style.cursor = 'col-resize';
    document.body.style.userSelect = 'none';
    this.updateDetailWidth(event.clientX);
  }

  protected onDocumentPointerMove(event: PointerEvent) {
    if (!this.isResizing()) {
      return;
    }

    this.updateDetailWidth(event.clientX);
  }

  protected onResizeEnd() {
    if (!this.isResizing()) {
      return;
    }

    this.isResizing.set(false);
    document.body.style.removeProperty('cursor');
    document.body.style.removeProperty('user-select');
  }

  protected onSeparatorKeyDown(event: KeyboardEvent) {
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') {
      return;
    }

    event.preventDefault();
    const delta = event.key === 'ArrowLeft' ? 32 : -32;
    this.detailPaneWidth.set(this.getClampedDetailWidth(this.detailPaneWidth() + delta));
  }

  protected onWindowResize() {
    if (!this.showDetail()) {
      return;
    }

    this.layoutVersion.update((version) => version + 1);
    this.detailPaneWidth.set(this.getClampedDetailWidth(this.detailPaneWidth()));
  }

  private updateDetailWidth(clientX: number) {
    const container = this.container()?.nativeElement;
    if (!container) {
      return;
    }

    const bounds = container.getBoundingClientRect();
    this.detailPaneWidth.set(this.getClampedDetailWidth(bounds.right - clientX));
  }

  private getClampedDetailWidth(width: number) {
    const allowedMaxDetailWidth = this.getAllowedMaxDetailWidth();
    const effectiveMinDetailWidth = Math.min(this.minDetailWidth(), allowedMaxDetailWidth);
    return Math.max(effectiveMinDetailWidth, Math.min(width, allowedMaxDetailWidth));
  }

  private getAllowedMaxDetailWidth() {
    this.layoutVersion();
    const container = this.container()?.nativeElement;
    const containerWidth = container?.getBoundingClientRect().width ?? 0;

    if (containerWidth <= 0) {
      return this.maxDetailWidth();
    }

    return Math.max(0, Math.min(this.maxDetailWidth(), containerWidth - this.minMainWidth()));
  }
}
