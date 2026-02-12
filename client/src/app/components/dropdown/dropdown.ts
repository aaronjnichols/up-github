import { CdkVirtualScrollViewport, ScrollingModule } from '@angular/cdk/scrolling';
import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  contentChild,
  effect,
  ElementRef,
  forwardRef,
  HostListener,
  inject,
  input,
  output,
  signal,
  TemplateRef,
  viewChild,
} from '@angular/core';
import { ControlValueAccessor, FormsModule, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Icon } from 'app/components/icon/icon';
import { ElementIdService } from 'app/services/element-id-service';

@Component({
  selector: 'app-dropdown',
  imports: [CommonModule, FormsModule, Icon, ScrollingModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'flex flex-col items-center',
  },
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => DropDown),
      multi: true,
    },
  ],
  styles: `
    .dropdown-enter {
      animation: dropdownSlideIn 0.15s ease-out forwards;
    }

    .dropdown-exit {
      animation: dropdownSlideOut 0.1s ease-in forwards;
    }

    @keyframes dropdownSlideIn {
      from {
        opacity: 0;
        transform: translateY(-8px) scale(0.98);
      }
      to {
        opacity: 1;
        transform: translateY(0) scale(1);
      }
    }

    @keyframes dropdownSlideOut {
      from {
        opacity: 1;
        transform: translateY(0) scale(1);
      }
      to {
        opacity: 0;
        transform: translateY(-4px) scale(0.99);
      }
    }
  `,
  template: `
    <div class="relative inline-block w-full">
      <div class="relative">
        <button
          #trigger
          type="button"
          class="input flex w-full items-center border-2 border-base-300 pr-10 outline-none"
          [class.pr-16]="showClear()"
          [style.height.px]="itemSize()"
          [style.minHeight.px]="itemSize()"
          [class.cursor-pointer]="!effectiveDisabled()"
          [class.cursor-not-allowed]="effectiveDisabled()"
          [class.opacity-50]="effectiveDisabled()"
          [disabled]="effectiveDisabled()"
          (click)="onTriggerClick()">
          @if (effectiveSelectedItem() && !open()) {
            <div
              class="pointer-events-none absolute inset-0 flex items-center overflow-hidden pr-10 pl-3"
              [class.pr-16]="showClear()">
              <div class="truncate">
                @if (selectedTemplate()) {
                  <ng-container
                    [ngTemplateOutlet]="selectedTemplate()"
                    [ngTemplateOutletContext]="{
                      $implicit: effectiveSelectedItem(),
                      item: effectiveSelectedItem(),
                    }"></ng-container>
                } @else {
                  <span>{{ effectiveSelectedItem() }}</span>
                }
              </div>
            </div>
          } @else {
            <input
              #triggerInput
              type="text"
              class="flex-1 truncate overflow-hidden bg-transparent outline-none"
              [class.cursor-pointer]="!effectiveDisabled()"
              [class.cursor-not-allowed]="effectiveDisabled()"
              [id]="inputId()"
              [placeholder]="placeholder()"
              [title]="placeholder()"
              [disabled]="effectiveDisabled()"
              autocomplete="off"
              (input)="onSearchInput($event)"
              (keydown)="onInputKeydown($event)" />
          }

          @if (showClear()) {
            <span class="absolute top-1/2 right-9 -translate-y-1/2 p-1" tabindex="-1">
              <button
                type="button"
                class="cursor-pointer"
                [disabled]="effectiveDisabled()"
                aria-label="Clear selection"
                title="Clear"
                (click)="onClearClick($event)">
                <app-icon iconCode="close" class="text-[16px]" />
              </button>
            </span>
          }
          <span class="absolute top-1/2 right-3 -translate-y-1/2 p-1" tabindex="-1">
            <app-icon
              iconCode="expand_more"
              class="text-[16px] transition-transform"
              [class.rotate-180]="open()" />
          </span>
        </button>
      </div>

      <div
        #popover
        popover
        id="dropdown-list"
        role="listbox"
        class="fixed z-50 overflow-hidden rounded-box bg-base-100 shadow-lg"
        [class.dropdown-enter]="open() && animating()"
        [class.dropdown-exit]="!open() && animating()"
        [style.maxHeight.px]="maxHeight()"
        [style.width.px]="popoverWidth()"
        [style.top.px]="popoverTop()"
        [style.left.px]="popoverLeft()"
        (animationend)="onAnimationEnd()">
        <cdk-virtual-scroll-viewport
          #viewport
          [itemSize]="itemSize()"
          [style.height.px]="viewportHeight()"
          class="w-full">
          <button
            type="button"
            *cdkVirtualFor="let item of filteredItems(); let i = index; trackBy: trackBy"
            class="block w-full cursor-pointer text-left hover:bg-base-200"
            (click)="selectItem(item, i)"
            [attr.data-index]="i"
            [class.bg-base-200]="i === activeIndex()"
            role="option"
            [attr.aria-selected]="isSelected(item)"
            [attr.tabindex]="i === activeIndex() ? 0 : -1">
            <ng-container
              [ngTemplateOutlet]="itemTemplate()!"
              [ngTemplateOutletContext]="{
                $implicit: item,
                item: item,
                index: i,
                selected: isSelected(item),
                active: i === activeIndex(),
              }"></ng-container>
          </button>
        </cdk-virtual-scroll-viewport>
      </div>
    </div>
  `,
})
export class DropDown<T = unknown> implements ControlValueAccessor {
  private readonly elementIdService = inject(ElementIdService);
  private readonly elementRef = inject(ElementRef);

  protected readonly trigger = viewChild<ElementRef<HTMLButtonElement>>('trigger');
  protected readonly triggerInput = viewChild<ElementRef<HTMLInputElement>>('triggerInput');
  protected readonly viewport = viewChild<CdkVirtualScrollViewport>('viewport');
  protected readonly popover = viewChild<ElementRef<HTMLElement>>('popover');

  readonly selectedTemplate = contentChild<TemplateRef<{ $implicit: T; item: T }>>('selected');
  readonly itemTemplate = contentChild<
    TemplateRef<{
      $implicit: T;
      item: T;
      index: number;
      selected: boolean;
      active: boolean;
    }>
  >('item');

  readonly items = input.required<T[]>();
  readonly name = input<string>();
  readonly id = input<string>();
  readonly placeholder = input<string>('Select an item');
  readonly itemSize = input<number>(48);
  readonly maxItems = input<number>(6);
  readonly trackBy = input<(index: number, item: T) => unknown>((index, item) => item);
  readonly filterFn = input<(item: T, filterText: string) => boolean>();
  readonly disabled = input<boolean>(false);
  readonly selectedItem = input<T | T[] | undefined>(undefined);
  readonly clearable = input<boolean>(false);
  readonly multiple = input<boolean>(false);

  readonly selectionChange = output<T | T[]>();
  readonly cleared = output<void>();

  protected readonly open = signal(false);
  protected readonly animating = signal(false);
  protected readonly internalSelectedItem = signal<T | T[] | null>(null);
  protected readonly internalDisabled = signal(false);
  protected readonly activeIndex = signal<number | null>(null);
  protected readonly viewportHeight = signal(0);
  protected readonly maxHeight = signal(0);
  protected readonly filterText = signal('');
  protected readonly inputId = computed(() => this.id() || this.elementIdService.generateId());

  protected readonly popoverTop = signal(0);
  protected readonly popoverLeft = signal(0);
  protected readonly popoverWidth = signal(0);

  private onChange: (value: T | T[] | null) => void = () => {
    // Intentionally empty
  };

  private onTouched: () => void = () => {
    // Intentionally empty
  };

  writeValue(value: T | T[] | null): void {
    this.internalSelectedItem.set(value);
  }

  registerOnChange(fn: (value: T | T[] | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.internalDisabled.set(isDisabled);
  }

  protected readonly effectiveDisabled = computed(() => this.disabled() || this.internalDisabled());

  protected readonly effectiveSelectedItem = computed(() => {
    const selected = this.selectedItem();
    if (selected !== undefined) {
      if (selected === null) {
        return null;
      }

      if (this.multiple() && Array.isArray(selected)) {
        return selected;
      }

      const items = this.items();
      const directMatch = items.find((item) => item === selected);
      if (directMatch) {
        return directMatch;
      }
      return selected;
    }
    return this.internalSelectedItem();
  });

  protected readonly showClear = computed(() =>
    Boolean(this.clearable() && this.effectiveSelectedItem() !== null && !this.effectiveDisabled()),
  );

  protected readonly filteredItems = computed(() => {
    const filter = this.filterText().toLowerCase().trim();
    if (!filter) {
      return this.items();
    }

    const customFilter = this.filterFn();
    if (customFilter) {
      return this.items().filter((item) => customFilter(item, filter));
    }

    return this.items().filter((item) => {
      const itemStr = JSON.stringify(item).toLowerCase();
      return itemStr.includes(filter);
    });
  });

  private readonly naturalHeight = computed(() => {
    const itemCount = this.filteredItems().length;
    const maxItemCount = Math.min(itemCount, this.maxItems());
    return maxItemCount * this.itemSize();
  });

  constructor() {
    effect(() => {
      const naturalHeight = this.naturalHeight();
      if (this.open()) {
        this.updatePopoverPosition();
        setTimeout(() => this.viewport()?.checkViewportSize());
      } else {
        this.viewportHeight.set(naturalHeight);
        this.maxHeight.set(naturalHeight);
      }
    });
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (this.open()) {
      const clickedInside = this.elementRef.nativeElement.contains(event.target);
      const clickedPopover = this.popover()?.nativeElement.contains(event.target as Node);
      if (!clickedInside && !clickedPopover) {
        this.close();
      }
    }
  }

  @HostListener('window:scroll')
  @HostListener('window:resize')
  onWindowChange(): void {
    if (this.open()) {
      this.updatePopoverPosition();
    }
  }

  protected toggle(): void {
    if (this.open()) {
      this.close();
    } else {
      this.filterText.set('');
      this.openDropdown();
    }
  }

  protected openDropdown(): void {
    this.updatePopoverPosition();
    this.animating.set(true);
    this.open.set(true);

    const popoverEl = this.popover()?.nativeElement;
    if (popoverEl) {
      popoverEl.showPopover();
    }

    if (this.effectiveSelectedItem()) {
      const index = this.items().indexOf(this.effectiveSelectedItem()!);
      if (index !== -1) {
        this.activeIndex.set(index);
      }
    } else {
      this.activeIndex.set(0);
    }

    setTimeout(() => {
      this.viewport()?.checkViewportSize();
      this.triggerInput()?.nativeElement.focus();
    });
  }

  protected close(): void {
    this.animating.set(true);
    this.open.set(false);
    const popoverEl = this.popover()?.nativeElement;
    if (popoverEl) {
      popoverEl.hidePopover();
    }
  }

  private updatePopoverPosition(): void {
    const triggerEl = this.trigger()?.nativeElement;
    if (!triggerEl) return;

    const rect = triggerEl.getBoundingClientRect();
    const viewportHeight = window.innerHeight;
    const viewportWidth = window.innerWidth;
    const buffer = 16;
    const gap = 4;

    const naturalHeight = this.naturalHeight();
    const spaceBelow = Math.max(0, viewportHeight - rect.bottom - buffer - gap);
    const spaceAbove = Math.max(0, rect.top - buffer - gap);

    let top: number;
    let height: number;

    if (naturalHeight > spaceBelow && spaceAbove > spaceBelow) {
      height = Math.min(naturalHeight, spaceAbove);
      top = rect.top - height - gap;
    } else {
      height = Math.min(naturalHeight, spaceBelow);
      top = rect.bottom + gap;
    }

    let left = rect.left;
    if (left + rect.width > viewportWidth - buffer) {
      left = viewportWidth - rect.width - buffer;
    }

    this.popoverTop.set(top);
    this.popoverLeft.set(Math.max(buffer, left));
    this.popoverWidth.set(rect.width);
    this.viewportHeight.set(height);
    this.maxHeight.set(height);
  }

  protected onAnimationEnd(): void {
    this.animating.set(false);
  }

  protected selectItem(item: T, index: number): void {
    if (this.multiple()) {
      const current = Array.isArray(this.internalSelectedItem())
        ? [...(this.internalSelectedItem() as T[])]
        : [];
      const trackByFn = this.trackBy();
      const itemKey = trackByFn(0, item);
      const existingIndex = current.findIndex((i) => trackByFn(0, i) === itemKey);

      if (existingIndex !== -1) {
        current.splice(existingIndex, 1);
      } else {
        current.push(item);
      }

      this.internalSelectedItem.set(current);
      this.selectionChange.emit(current);
      this.onChange(current);
    } else {
      this.internalSelectedItem.set(item);
      this.selectionChange.emit(item);
      this.onChange(item);
      this.close();
    }

    this.activeIndex.set(index);
    this.onTouched();
  }

  protected isSelected(item: T): boolean {
    const effective = this.effectiveSelectedItem();
    if (!effective) return false;

    const trackByFn = this.trackBy();
    const itemKey = trackByFn(0, item);

    if (this.multiple() && Array.isArray(effective)) {
      return effective.some((i) => trackByFn(0, i) === itemKey);
    }

    if (item === effective) return true;
    return trackByFn(0, effective) === itemKey;
  }

  protected onTriggerClick(): void {
    if (!this.effectiveDisabled()) {
      this.toggle();
    }
  }

  protected onClearClick(event: MouseEvent): void {
    event.preventDefault();
    event.stopPropagation();

    this.internalSelectedItem.set(null);
    this.activeIndex.set(0);
    this.filterText.set('');
    this.cleared.emit();
    this.onChange(null);
    this.onTouched();
  }

  protected onSearchInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.filterText.set(input.value);
    this.activeIndex.set(0);
    if (!this.open()) {
      this.openDropdown();
    }
  }

  protected onInputKeydown(event: KeyboardEvent): void {
    if (!this.open()) {
      if (event.key === 'Enter' || event.key === ' ' || event.key === 'ArrowDown') {
        event.preventDefault();
        this.filterText.set('');
        this.openDropdown();
      }
      return;
    }

    const currentIndex = this.activeIndex() ?? 0;
    const maxIndex = this.filteredItems().length - 1;

    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        this.activeIndex.set(Math.min(currentIndex + 1, maxIndex));
        this.scrollActiveItemIntoView();
        break;
      case 'ArrowUp':
        event.preventDefault();
        this.activeIndex.set(Math.max(currentIndex - 1, 0));
        this.scrollActiveItemIntoView();
        break;
      case 'Enter':
        event.preventDefault();
        if (this.activeIndex() !== null && this.filteredItems().length > 0) {
          const item = this.filteredItems()[this.activeIndex()!];
          const originalIndex = this.items().indexOf(item);
          this.selectItem(item, originalIndex);
        }
        break;
      case 'Escape':
        event.preventDefault();
        this.close();
        break;
      case 'Home':
        event.preventDefault();
        this.activeIndex.set(0);
        this.scrollActiveItemIntoView();
        break;
      case 'End':
        event.preventDefault();
        this.activeIndex.set(maxIndex);
        this.scrollActiveItemIntoView();
        break;
    }
  }

  private scrollActiveItemIntoView(): void {
    const activeIdx = this.activeIndex();

    if (activeIdx === null || activeIdx === undefined) {
      return;
    }

    setTimeout(() => {
      const vp = this.viewport();
      if (!vp) {
        return;
      }

      const itemElement = document.querySelector(`[data-index="${activeIdx}"]`) as HTMLElement;
      if (!itemElement) {
        return;
      }

      const vpElement = vp.elementRef.nativeElement;
      const itemRect = itemElement.getBoundingClientRect();
      const vpRect = vpElement.getBoundingClientRect();
      let indexToScrollTo = activeIdx;
      let scrollToIndex = false;

      if (itemRect.top < vpRect.top) {
        indexToScrollTo = activeIdx - 1;
        scrollToIndex = true;
      }

      if (itemRect.bottom > vpRect.bottom) {
        indexToScrollTo = activeIdx - this.maxItems();
        scrollToIndex = true;
      }

      if (indexToScrollTo < 0) indexToScrollTo = 0;

      if (scrollToIndex) {
        vp.scrollToIndex(indexToScrollTo, 'smooth');
      }
    });
  }
}
