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
import { Editor } from '@tiptap/core';
import { Icon } from '../icon/icon';

@Component({
  selector: 'app-link-popover',
  imports: [Icon],
  host: {
    '(document:click)': 'onDocumentClick($event)',
    '(document:keydown.escape)': 'onEscape()',
  },
  template: `
    @if (visible()) {
      <div
        #popover
        class="absolute z-100 rounded-lg border border-base-300 bg-base-100 p-3 shadow-lg"
        [style.top.px]="position().top"
        [style.left.px]="position().left">
        <div class="flex items-center gap-2">
          <input
            #linkInput
            type="url"
            class="input-bordered input input-sm w-48 sm:w-64"
            placeholder="https://example.com"
            [value]="linkUrl()"
            (input)="onInput($event)"
            (keydown.enter)="apply()"
            (keydown.escape)="closed.emit()" />
          <button type="button" class="btn btn-sm btn-primary" (click)="apply()">
            <app-icon [iconCode]="'check'" />
          </button>
          @if (editor()?.isActive('link')) {
            <button
              type="button"
              class="btn btn-ghost btn-sm"
              title="Remove link"
              (click)="remove()">
              <app-icon [iconCode]="'link_off'" />
            </button>
          }
        </div>
      </div>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LinkPopover {
  private readonly elementRef = inject(ElementRef);
  private readonly linkInput = viewChild<ElementRef<HTMLInputElement>>('linkInput');

  /** The Tiptap editor instance. */
  readonly editor = input<Editor | null>(null);
  /** The position of the popover. */
  readonly position = input<{ top: number; left: number }>({ top: 0, left: 0 });
  /** Whether the popover is visible. */
  readonly visible = input<boolean>(false);
  /** The initial URL value. */
  readonly initialUrl = input<string>('https://');

  /** Emitted when a link is applied. */
  readonly linkApplied = output<string>();
  /** Emitted when a link is removed. */
  readonly linkRemoved = output<void>();
  /** Emitted when the popover should close. */
  readonly closed = output<void>();

  protected readonly linkUrl = signal('');

  constructor() {
    effect(() => {
      if (this.visible()) {
        this.linkUrl.set(this.initialUrl());
        setTimeout(() => {
          this.linkInput()?.nativeElement.focus();
        });
      }
    });
  }

  protected onInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.linkUrl.set(value);
  }

  protected apply(): void {
    this.linkApplied.emit(this.linkUrl());
  }

  protected remove(): void {
    this.linkRemoved.emit();
  }

  protected onDocumentClick(event: MouseEvent): void {
    if (!this.visible()) return;
    const target = event.target as HTMLElement;
    // Don't close if clicking inside the popover
    if (this.elementRef.nativeElement.contains(target)) return;

    // Don't close if clicking the link button in the toolbar (this handles toggling)
    // We search for the button with aria-label="Link" to be generic
    if (target.closest('button[aria-label="Link"]')) return;

    this.closed.emit();
  }
  protected onEscape(): void {
    if (this.visible()) {
      this.closed.emit();
    }
  }
}
