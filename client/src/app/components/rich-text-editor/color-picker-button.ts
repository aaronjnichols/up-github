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
  viewChild,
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
        #triggerButton
        type="button"
        tabindex="-1"
        [disabled]="isDisabled()"
        [class]="buttonClass()"
        [attr.aria-label]="'Text Color'"
        [title]="'Text Color'"
        (pointerdown)="onPointerDown($event)"
        (mousedown)="onMouseDown($event)"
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
          #dropdownPanel
          class="fixed z-80 w-max rounded-lg border border-base-300 bg-base-100 p-2 shadow-lg"
          [style.top.px]="dropdownPosition().top"
          [style.left.px]="dropdownPosition().left"
          role="presentation"
          tabindex="-1"
          (click)="$event.stopPropagation()">
          <div class="grid grid-cols-7 gap-1.5">
            @for (color of colors(); track color.value) {
              <button
                type="button"
                tabindex="-1"
                class="size-6 shrink-0 rounded border border-base-300 transition-transform hover:scale-110"
                [style.background-color]="color.value"
                [attr.aria-label]="color.label"
                [title]="color.label"
                (pointerdown)="onPointerDown($event)"
                (mousedown)="onMouseDown($event)"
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
            tabindex="-1"
            class="mt-2 w-full rounded border border-base-300 px-2 py-1 text-xs hover:bg-base-200"
            (pointerdown)="onPointerDown($event)"
            (mousedown)="onMouseDown($event)"
            (click)="clearColor()">
            Reset Color
          </button>
        </div>
      }
    </div>
  `,
  host: {
    '(document:click)': 'onDocumentClick($event)',
    '(window:resize)': 'onViewportChanged()',
    '(window:scroll)': 'onViewportChanged()',
  },
})
export class ColorPickerButton {
  private readonly hostRef = inject(ElementRef<HTMLElement>);
  private readonly triggerButtonRef = viewChild<ElementRef<HTMLElement>>('triggerButton');
  private readonly dropdownPanelRef = viewChild<ElementRef<HTMLElement>>('dropdownPanel');
  private triggerElement: HTMLElement | null = null;

  readonly editor = input<Editor | null>(null);
  readonly colors = input<ColorOption[]>([]);
  readonly isDisabled = input<boolean>(false);
  readonly stateToken = input<number>(0);

  readonly colorChanged = output<string>();

  protected readonly isOpen = signal(false);
  protected readonly dropdownPosition = signal({ top: 0, left: 0 });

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
    const nextState = !this.isOpen();
    this.isOpen.set(nextState);
    if (nextState) {
      this.triggerElement = event.currentTarget as HTMLElement | null;
      this.updateDropdownPosition(this.triggerElement);
      requestAnimationFrame(() => this.updateDropdownPosition(this.triggerElement));
    } else {
      this.triggerElement = null;
    }
  }

  protected onDocumentClick(event: Event): void {
    const clickedInside = this.hostRef.nativeElement.contains(event.target as Node);
    if (!clickedInside) {
      this.isOpen.set(false);
    }
  }

  protected closeDropdown(): void {
    this.isOpen.set(false);
    this.triggerElement = null;
  }

  protected onViewportChanged(): void {
    if (!this.isOpen()) return;
    this.updateDropdownPosition(this.triggerElement);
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

  private updateDropdownPosition(anchor: HTMLElement | null): void {
    const button = anchor ?? this.triggerButtonRef()?.nativeElement ?? null;
    if (!button) return;
    const rect = button.getBoundingClientRect();
    const popup = this.dropdownPanelRef()?.nativeElement ?? null;
    const popupWidth = popup?.getBoundingClientRect().width || 248;
    const popupHeight = popup?.getBoundingClientRect().height || 190;
    const margin = 8;
    const boundsRect = this.getBoundsRect();
    const minLeft = boundsRect.left + margin;
    const maxLeft = boundsRect.right - popupWidth - margin;
    const maxTop = boundsRect.bottom - popupHeight - margin;
    const viewportLeft = Math.min(
      Math.max(rect.left + rect.width / 2 - popupWidth / 2, minLeft),
      Math.max(minLeft, maxLeft),
    );
    const viewportTop = Math.min(rect.bottom + 4, Math.max(boundsRect.top + margin, maxTop));
    const popupRect = popup?.getBoundingClientRect() ?? null;
    const currentStyleTop = popup ? Number.parseFloat(popup.style.top || '0') : 0;
    const currentStyleLeft = popup ? Number.parseFloat(popup.style.left || '0') : 0;
    const renderOffsetTop = popupRect ? popupRect.top - currentStyleTop : 0;
    const renderOffsetLeft = popupRect ? popupRect.left - currentStyleLeft : 0;
    const left = Math.max(viewportLeft - renderOffsetLeft, margin + 4);
    const top = viewportTop - renderOffsetTop;
    this.dropdownPosition.set({ top, left });
  }

  private getBoundsRect(): DOMRect {
    const modal = this.hostRef.nativeElement.closest('.modal-box');
    if (modal instanceof HTMLElement) {
      return modal.getBoundingClientRect();
    }
    return new DOMRect(0, 0, window.innerWidth, window.innerHeight);
  }

  protected onMouseDown(event: MouseEvent): void {
    event.preventDefault();
  }

  protected onPointerDown(event: PointerEvent): void {
    event.preventDefault();
  }
}
