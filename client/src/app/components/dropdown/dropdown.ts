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
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => DropDown),
      multi: true,
    },
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'flex flex-col items-center',
    '(document:click)': 'onDocumentClick($event)',
    '(window:scroll)': 'onWindowChange()',
    '(window:resize)': 'onWindowChange()',
  },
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
          [style.height.px]="controlSize()"
          [style.minHeight.px]="controlSize()"
          [class.cursor-pointer]="!effectiveDisabled()"
          [class.cursor-not-allowed]="effectiveDisabled()"
          [class.opacity-50]="effectiveDisabled()"
          [disabled]="effectiveDisabled()"
          (click)="onTriggerClick()">
          @if (hasSelection() && !open()) {
            <div
              class="pointer-events-none absolute inset-0 flex items-center overflow-hidden pr-10 pl-3"
              [class.pr-16]="showClear()">
              <div class="truncate">
                @if (selectedTemplate()) {
                  <ng-container
                    [ngTemplateOutlet]="selectedTemplate()"
                    [ngTemplateOutletContext]="{
                      $implicit: multiple() ? effectiveSelectedItems() : effectiveSelectedItem(),
                      item: multiple() ? effectiveSelectedItems() : effectiveSelectedItem(),
                    }"></ng-container>
                } @else if (multiple()) {
                  <span>{{ selectedItemsLabel() }}</span>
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
            class="flex w-full cursor-pointer items-center text-left hover:bg-base-200"
            (click)="selectItem(item, i)"
            [attr.data-index]="i"
            [class.bg-base-200]="i === activeIndex()"
            role="option"
            [attr.aria-selected]="isSelected(item)"
            [attr.tabindex]="i === activeIndex() ? 0 : -1">
            @if (multiple()) {
              <span class="flex shrink-0 items-center pl-3">
                <input
                  type="checkbox"
                  class="pointer-events-none checkbox checkbox-sm checkbox-primary"
                  tabindex="-1"
                  [checked]="isSelected(item)" />
              </span>
            }
            <span class="min-w-0 grow">
              @if (itemTemplate()) {
                <ng-container
                  [ngTemplateOutlet]="itemTemplate()"
                  [ngTemplateOutletContext]="{
                    $implicit: item,
                    item: item,
                    index: i,
                    selected: isSelected(item),
                    active: i === activeIndex(),
                  }"></ng-container>
              } @else {
                <span>{{ item }}</span>
              }
            </span>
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
  readonly controlSize = input<number>(48);
  readonly itemSize = input<number>(48);
  readonly maxItems = input<number>(6);
  readonly trackBy = input<(index: number, item: T) => unknown>((index) => index);
  readonly filterFn = input<(item: T, filterText: string) => boolean>();
  readonly disabled = input<boolean>(false);
  readonly selectedItem = input<T | T[] | null | undefined>(undefined);
  readonly clearable = input<boolean>(false);
  readonly multiple = input<boolean>(false);

  readonly selectionChange = output<T>();
  readonly cleared = output<void>();

  protected readonly open = signal(false);
  protected readonly animating = signal(false);
  protected readonly internalSelectedItem = signal<T | null>(null);
  protected readonly internalSelectedItems = signal<T[]>([]);
  protected readonly formDisabled = signal(false);
  protected readonly activeIndex = signal<number | null>(null);
  protected readonly viewportHeight = signal(0);
  protected readonly maxHeight = signal(0);
  protected readonly filterText = signal('');
  protected readonly inputId = computed(() => this.id() || this.elementIdService.generateId());

  protected readonly popoverTop = signal(0);
  protected readonly popoverLeft = signal(0);
  protected readonly popoverWidth = signal(0);
  protected readonly effectiveDisabled = computed(() => this.disabled() || this.formDisabled());

  protected readonly effectiveSelectedItem = computed(() => {
    if (this.multiple()) {
      return this.effectiveSelectedItems()[0] ?? null;
    }

    const selected = this.selectedItem();
    if (Array.isArray(selected)) {
      return selected[0] ?? null;
    }
    if (selected !== undefined) {
      if (selected === null) {
        return null;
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
  protected readonly effectiveSelectedItems = computed(() => {
    if (!this.multiple()) {
      return [];
    }

    const selected = this.selectedItem();
    if (selected !== undefined) {
      if (selected === null) {
        return [];
      }
      if (Array.isArray(selected)) {
        return this.resolveSelectedItems(selected);
      }
      return this.resolveSelectedItems([selected]);
    }

    return this.resolveSelectedItems(this.internalSelectedItems());
  });
  protected readonly hasSelection = computed(() =>
    this.multiple()
      ? this.effectiveSelectedItems().length > 0
      : this.effectiveSelectedItem() !== null,
  );
  protected readonly selectedItemsLabel = computed(() => {
    const selectedItems = this.effectiveSelectedItems();
    if (!selectedItems.length) {
      return this.placeholder();
    }
    return selectedItems.join(', ');
  });

  protected readonly showClear = computed(() =>
    Boolean(this.clearable() && this.hasSelection() && !this.effectiveDisabled()),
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
  private onChange: (value: T | T[] | null) => void = () => void 0;
  private onTouched: () => void = () => void 0;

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

  onDocumentClick(event: MouseEvent): void {
    if (this.open()) {
      const clickedInside = this.elementRef.nativeElement.contains(event.target);
      const clickedPopover = this.popover()?.nativeElement.contains(event.target as Node);
      if (!clickedInside && !clickedPopover) {
        this.close();
        this.onTouched();
      }
    }
  }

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

    if (this.multiple() && this.effectiveSelectedItems().length > 0) {
      const index = this.items().indexOf(this.effectiveSelectedItems()[0]);
      if (index !== -1) {
        this.activeIndex.set(index);
      }
    } else if (this.effectiveSelectedItem() !== null) {
      const index = this.items().indexOf(this.effectiveSelectedItem() as T);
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
      const selectedItems = this.effectiveSelectedItems();
      const nextSelection = this.isSelected(item)
        ? selectedItems.filter((selectedItem) => !this.areItemsEqual(selectedItem, item))
        : [...selectedItems, item];
      this.internalSelectedItems.set(nextSelection);
      this.activeIndex.set(index);
      this.onChange(nextSelection as unknown as T);
      this.onTouched();
      this.selectionChange.emit(nextSelection as unknown as T);
      return;
    }

    this.internalSelectedItem.set(item);
    this.activeIndex.set(index);
    this.onChange(item);
    this.onTouched();
    this.selectionChange.emit(item);
    this.close();
  }

  protected isSelected(item: T): boolean {
    if (this.multiple()) {
      return this.effectiveSelectedItems().some((selectedItem) =>
        this.areItemsEqual(selectedItem, item),
      );
    }

    const effective = this.effectiveSelectedItem();
    if (effective === null) return false;
    if (item === effective) return true;

    return this.areItemsEqual(item, effective);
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
    this.internalSelectedItems.set([]);
    this.activeIndex.set(0);
    this.filterText.set('');
    this.onChange(this.multiple() ? ([] as T[]) : null);
    this.onTouched();
    this.cleared.emit();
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
          this.selectItem(item, this.activeIndex()!);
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

  writeValue(value: T | T[] | null): void {
    if (Array.isArray(value)) {
      this.internalSelectedItems.set(this.resolveSelectedItems(value));
      this.internalSelectedItem.set(value[0] ?? null);
      return;
    }
    this.internalSelectedItem.set(value);
    this.internalSelectedItems.set(value === null ? [] : this.resolveSelectedItems([value]));
  }

  registerOnChange(fn: (value: T | T[] | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.formDisabled.set(isDisabled);
  }

  private resolveSelectedItems(selectedItems: T[]): T[] {
    return this.items().filter((item) =>
      selectedItems.some((selectedItem) => this.areItemsEqual(selectedItem, item)),
    );
  }

  private areItemsEqual(firstItem: T, secondItem: T): boolean {
    if (firstItem === secondItem) {
      return true;
    }
    const trackByFn = this.trackBy();
    const items = this.items();
    const firstIndex = items.findIndex((item) => item === firstItem);
    const secondIndex = items.findIndex((item) => item === secondItem);
    return (
      trackByFn(firstIndex === -1 ? 0 : firstIndex, firstItem) ===
      trackByFn(secondIndex === -1 ? 0 : secondIndex, secondItem)
    );
  }
}
