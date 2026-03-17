import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { Editor } from '@tiptap/core';
import { Icon } from '../icon/icon';

@Component({
  selector: 'app-font-size-picker',
  imports: [CommonModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="relative">
      <button
        type="button"
        tabindex="-1"
        [disabled]="isDisabled()"
        [class]="buttonClass()"
        [attr.aria-label]="'Font Size'"
        [title]="'Font Size'"
        (pointerdown)="onPointerDown($event)"
        (mousedown)="onMouseDown($event)"
        (click)="toggleDropdown($event)">
        <div class="flex items-center gap-1">
          <span class="text-xs font-semibold">{{ currentSizeDisplay() }}</span>
          <app-icon iconCode="arrow_drop_down" [size]="18" />
        </div>
      </button>

      @if (isOpen()) {
        <div
          class="absolute top-full left-0 z-50 mt-1 max-h-60 min-w-24 overflow-y-auto rounded-lg border border-base-300 bg-base-100 p-1 shadow-lg"
          role="presentation"
          tabindex="-1"
          (click)="$event.stopPropagation()">
          <div class="flex flex-col gap-0.5">
            <button
              type="button"
              tabindex="-1"
              class="rounded px-2 py-1.5 text-left text-xs hover:bg-base-200"
              (pointerdown)="onPointerDown($event)"
              (mousedown)="onMouseDown($event)"
              (click)="clearFontSize()">
              Default
            </button>
            <div class="my-1 h-px bg-base-300"></div>
            @for (size of fontSizes(); track size) {
              <button
                type="button"
                tabindex="-1"
                class="flex items-center justify-between rounded px-2 py-1.5 text-left text-xs hover:bg-base-200"
                [class.bg-base-200]="currentSize() === size"
                (pointerdown)="onPointerDown($event)"
                (mousedown)="onMouseDown($event)"
                (click)="selectFontSize(size)">
                <span>{{ size }}</span>
                @if (currentSize() === size) {
                  <app-icon iconCode="check" [size]="14" />
                }
              </button>
            }
          </div>
        </div>
      }
    </div>
  `,
  host: {
    '(document:click)': 'onDocumentClick($event)',
  },
})
export class FontSizePicker {
  private readonly elementRef = inject(ElementRef);

  readonly editor = input<Editor | null>(null);
  readonly fontSizes = input<string[]>([]);
  readonly isDisabled = input<boolean>(false);
  readonly stateToken = input<number>(0);

  readonly fontSizeChanged = output<string>();

  protected readonly isOpen = signal(false);

  protected readonly currentSize = computed(() => {
    this.stateToken();
    const editor = this.editor();
    if (!editor) return '';
    return editor.getAttributes('textStyle')['fontSize'] || '';
  });

  protected readonly currentSizeDisplay = computed(() => {
    const size = this.currentSize();
    return size ? size.replace('px', '') : '16'; // Defaulting display to 16 if not set
  });

  protected readonly buttonClass = computed(() => {
    const disabled = this.isDisabled();
    const open = this.isOpen();
    return [
      'flex h-8 min-w-12 items-center justify-center rounded px-2 transition-colors',
      disabled
        ? 'cursor-not-allowed opacity-50'
        : 'hover:bg-base-200 active:bg-base-300 cursor-pointer',
      open ? 'bg-base-200' : '',
    ].join(' ');
  });

  protected toggleDropdown(event: Event): void {
    if (this.isDisabled()) return;
    event.stopPropagation();
    this.isOpen.update((v) => !v);
  }

  protected onDocumentClick(event: Event): void {
    const clickedInside = this.elementRef.nativeElement.contains(event.target);
    if (!clickedInside) {
      this.isOpen.set(false);
    }
  }

  protected closeDropdown(): void {
    this.isOpen.set(false);
  }

  protected selectFontSize(size: string): void {
    const editor = this.editor();
    if (!editor || this.isDisabled()) return;
    editor.chain().focus().setFontSize(size).run();
    this.fontSizeChanged.emit(size);
    this.closeDropdown();
  }

  protected clearFontSize(): void {
    const editor = this.editor();
    if (!editor || this.isDisabled()) return;
    editor.chain().focus().unsetFontSize().run();
    this.fontSizeChanged.emit('');
    this.closeDropdown();
  }

  protected onMouseDown(event: MouseEvent): void {
    event.preventDefault();
  }

  protected onPointerDown(event: PointerEvent): void {
    event.preventDefault();
  }
}
