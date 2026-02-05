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
import { ColorOption } from './rich-text-editor.types';

@Component({
  selector: 'app-color-picker-button',
  imports: [CommonModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="relative">
      <button
        type="button"
        [disabled]="isDisabled()"
        [class]="buttonClass()"
        [attr.aria-label]="'Text Color'"
        [title]="'Text Color'"
        (click)="toggleDropdown($event)">
        <div class="relative">
          <app-icon iconCode="format_color_text" [size]="20" />
          <div
            class="absolute right-0 bottom-0 left-0 h-0.5"
            [style.background-color]="currentColor()"></div>
        </div>
      </button>

      @if (isOpen()) {
        <div
          class="absolute top-full left-0 z-50 mt-1 w-max rounded-lg border border-base-300 bg-base-100 p-2 shadow-lg"
          role="presentation"
          tabindex="-1"
          (click)="$event.stopPropagation()">
          <div class="grid grid-cols-7 gap-1.5">
            @for (color of colors(); track color.value) {
              <button
                type="button"
                class="size-6 shrink-0 rounded border border-base-300 transition-transform hover:scale-110"
                [style.background-color]="color.value"
                [attr.aria-label]="color.label"
                [title]="color.label"
                (click)="selectColor(color.value)">
                @if (currentColor() === color.value) {
                  <div class="flex h-full w-full items-center justify-center">
                    <app-icon
                      iconCode="check"
                      [size]="14"
                      class="drop-shadow"
                      [class.text-white]="color.value.toLowerCase() !== '#ffffff'"
                      [class.text-black]="color.value.toLowerCase() === '#ffffff'" />
                  </div>
                }
              </button>
            }
          </div>
          <button
            type="button"
            class="mt-2 w-full rounded border border-base-300 px-2 py-1 text-xs hover:bg-base-200"
            (click)="clearColor()">
            Reset Color
          </button>
        </div>
      }
    </div>
  `,
  host: {
    '(document:click)': 'onDocumentClick($event)',
  },
})
export class ColorPickerButton {
  private readonly elementRef = inject(ElementRef);

  readonly editor = input<Editor | null>(null);
  readonly colors = input<ColorOption[]>([]);
  readonly isDisabled = input<boolean>(false);
  readonly stateToken = input<number>(0);

  readonly colorChanged = output<string>();

  protected readonly isOpen = signal(false);

  protected readonly currentColor = computed(() => {
    this.stateToken();
    const editor = this.editor();
    if (!editor) return 'var(--color-base-content)';
    const color = editor.getAttributes('textStyle')['color'];
    return color || 'var(--color-base-content)';
  });

  protected readonly buttonClass = computed(() => {
    const disabled = this.isDisabled();
    const open = this.isOpen();
    return [
      'flex h-8 w-8 items-center justify-center rounded transition-colors',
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

  protected selectColor(color: string): void {
    const editor = this.editor();
    if (!editor || this.isDisabled()) return;
    editor.chain().focus().setColor(color).run();
    this.colorChanged.emit(color);
    this.closeDropdown();
  }

  protected clearColor(): void {
    const editor = this.editor();
    if (!editor || this.isDisabled()) return;
    editor.chain().focus().unsetColor().run();
    this.colorChanged.emit('');
    this.closeDropdown();
  }
}
