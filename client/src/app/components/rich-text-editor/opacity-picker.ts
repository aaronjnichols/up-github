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
  selector: 'app-opacity-picker',
  imports: [CommonModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="relative">
      <button
        type="button"
        tabindex="-1"
        [disabled]="isDisabled()"
        [class]="buttonClass()"
        [attr.aria-label]="'Text Opacity'"
        [title]="'Text Opacity'"
        (pointerdown)="onPointerDown($event)"
        (mousedown)="onMouseDown($event)"
        (click)="toggleDropdown($event)">
        <div class="flex items-center gap-1">
          <app-icon iconCode="opacity" [size]="18" />
          <span class="text-xs font-semibold">{{ currentOpacityDisplay() }}</span>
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
              (click)="clearOpacity()">
              Default
            </button>
            <div class="my-1 h-px bg-base-300"></div>
            @for (opacity of opacityOptions(); track opacity.value) {
              <button
                type="button"
                tabindex="-1"
                class="flex items-center justify-between rounded px-2 py-1.5 text-left text-xs hover:bg-base-200"
                [class.bg-base-200]="currentOpacity() === opacity.value"
                (pointerdown)="onPointerDown($event)"
                (mousedown)="onMouseDown($event)"
                (click)="selectOpacity(opacity.value)">
                <span>{{ opacity.label }}</span>
                @if (currentOpacity() === opacity.value) {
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
export class OpacityPicker {
  private readonly elementRef = inject(ElementRef);

  readonly editor = input<Editor | null>(null);
  readonly opacityOptions = input<{ label: string; value: string }[]>([]);
  readonly isDisabled = input<boolean>(false);
  readonly stateToken = input<number>(0);

  readonly opacityChanged = output<string>();

  protected readonly isOpen = signal(false);

  protected readonly currentOpacity = computed(() => {
    this.stateToken();
    const editor = this.editor();
    if (!editor) return '';
    return editor.getAttributes('textStyle')['opacity'] || '';
  });

  protected readonly currentOpacityDisplay = computed(() => {
    const opacity = this.currentOpacity();
    if (!opacity) return '100%';
    const percentage = Math.round(parseFloat(opacity) * 100);
    return `${percentage}%`;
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

  protected selectOpacity(opacity: string): void {
    const editor = this.editor();
    if (!editor || this.isDisabled()) return;
    editor.chain().focus().setOpacity(opacity).run();
    this.opacityChanged.emit(opacity);
    this.closeDropdown();
  }

  protected clearOpacity(): void {
    const editor = this.editor();
    if (!editor || this.isDisabled()) return;
    editor.chain().focus().unsetOpacity().run();
    this.opacityChanged.emit('');
    this.closeDropdown();
  }

  protected onMouseDown(event: MouseEvent): void {
    event.preventDefault();
  }

  protected onPointerDown(event: PointerEvent): void {
    event.preventDefault();
  }
}
