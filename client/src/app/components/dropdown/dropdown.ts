import { CdkVirtualScrollViewport, ScrollingModule } from '@angular/cdk/scrolling';
import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  contentChild,
  effect,
  ElementRef,
  HostListener,
  inject,
  input,
  output,
  signal,
  TemplateRef,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ElementIdService } from 'app/services/element-id-service';

@Component({
  selector: 'app-dropdown',
  imports: [CommonModule, ScrollingModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'flex flex-col items-center',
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
          type="button"
          class="input border-2 border-base-300 outline-none w-full pr-10 flex items-center"
          [style.height.px]="itemSize()"
          [style.minHeight.px]="itemSize()"
          [class.cursor-pointer]="!disabled()"
          [class.cursor-not-allowed]="disabled()"
          [class.opacity-50]="disabled()"
          [disabled]="disabled()"
          (click)="onTriggerClick()"
        >
          @if (selectedItem() && !open()) {
            <div
              class="absolute inset-0 pl-3 pr-10 flex items-center pointer-events-none overflow-hidden"
            >
              <div class="truncate">
                @if (selectedTemplate()) {
                  <ng-container
                    [ngTemplateOutlet]="selectedTemplate()"
                    [ngTemplateOutletContext]="{ $implicit: selectedItem(), item: selectedItem() }"
                  ></ng-container>
                } @else {
                  <span>{{ selectedItem() }}</span>
                }
              </div>
            </div>
          } @else {
            <input
              #triggerInput
              type="text"
              class="flex-1 outline-none bg-transparent overflow-hidden truncate"
              [class.cursor-pointer]="!disabled()"
              [class.cursor-not-allowed]="disabled()"
              [id]="inputId()"
              [placeholder]="placeholder()"
              [title]="placeholder()"
              [disabled]="disabled()"
              autocomplete="off"
              (input)="onSearchInput($event)"
              (keydown)="onInputKeydown($event)"
            />
          }
          <span class="absolute right-3 top-1/2 -translate-y-1/2 p-1" tabindex="-1">
            <svg
              class="h-4 w-4 transition-transform"
              [class.rotate-180]="open()"
              xmlns="http://www.w3.org/2000/svg"
              fill="none"
              viewBox="0 0 24 24"
              stroke="currentColor"
            >
              <path
                stroke-linecap="round"
                stroke-linejoin="round"
                stroke-width="2"
                d="M19 9l-7 7-7-7"
              />
            </svg>
          </span>
        </button>
      </div>

      @if (open() || animating()) {
        <div
          id="dropdown-list"
          role="listbox"
          class="absolute z-10 mt-1 w-full bg-base-100 rounded-box shadow-lg overflow-hidden"
          [class.dropdown-enter]="open() && animating()"
          [class.dropdown-exit]="!open() && animating()"
          [style.maxHeight.px]="maxHeight()"
          (animationend)="onAnimationEnd()"
        >
          <cdk-virtual-scroll-viewport
            #viewport
            [itemSize]="itemSize()"
            [style.height.px]="viewportHeight()"
            class="w-full"
          >
            <button
              type="button"
              *cdkVirtualFor="let item of filteredItems(); let i = index; trackBy: trackBy"
              class="block w-full text-left cursor-pointer hover:bg-base-200"
              (click)="selectItem(item, i)"
              [attr.data-index]="i"
              [class.bg-base-200]="i === activeIndex()"
              role="option"
              [attr.aria-selected]="isSelected(item)"
              [attr.tabindex]="i === activeIndex() ? 0 : -1"
            >
              <ng-container
                [ngTemplateOutlet]="itemTemplate()!"
                [ngTemplateOutletContext]="{
                  $implicit: item,
                  item: item,
                  index: i,
                  selected: isSelected(item),
                  active: i === activeIndex(),
                }"
              ></ng-container>
            </button>
          </cdk-virtual-scroll-viewport>
        </div>
      }
    </div>
  `,
})
export class DropDown<T = unknown> {
  private readonly elementIdService = inject(ElementIdService);
  private readonly elementRef = inject(ElementRef);

  protected readonly triggerInput = viewChild<ElementRef<HTMLInputElement>>('triggerInput');
  protected readonly viewport = viewChild<CdkVirtualScrollViewport>('viewport');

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
  readonly trackBy = input<(index: number, item: T) => unknown>((index) => index);
  readonly filterFn = input<(item: T, filterText: string) => boolean>();
  readonly disabled = input<boolean>(false);

  readonly selectionChange = output<T>();

  protected readonly open = signal(false);
  protected readonly animating = signal(false);
  protected readonly selectedItem = signal<T | null>(null);
  protected readonly activeIndex = signal<number | null>(null);
  protected readonly viewportHeight = signal(0);
  protected readonly maxHeight = signal(0);
  protected readonly filterText = signal('');
  protected readonly inputId = computed(() => this.id() || this.elementIdService.generateId());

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

  constructor() {
    effect(() => {
      const itemCount = this.filteredItems().length;
      const maxItemCount = Math.min(itemCount, this.maxItems());
      const height = maxItemCount * this.itemSize();
      this.viewportHeight.set(height);
      this.maxHeight.set(height);
    });
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (this.open()) {
      const clickedInside = this.elementRef.nativeElement.contains(event.target);
      if (!clickedInside) {
        this.close();
      }
    }
  }

  protected toggle(): void {
    if (this.open()) {
      this.close();
    } else {
      this.openDropdown();
    }
  }

  protected openDropdown(): void {
    this.animating.set(true);
    this.open.set(true);
    this.filterText.set('');
    if (this.selectedItem()) {
      const index = this.items().indexOf(this.selectedItem()!);
      if (index !== -1) {
        this.activeIndex.set(index);
      }
    } else {
      this.activeIndex.set(0);
    }

    setTimeout(() => {
      this.triggerInput()?.nativeElement.focus();
    });
  }

  protected close(): void {
    this.animating.set(true);
    this.open.set(false);
  }

  protected onAnimationEnd(): void {
    this.animating.set(false);
  }

  protected selectItem(item: T, index: number): void {
    this.selectedItem.set(item);
    this.activeIndex.set(index);
    this.selectionChange.emit(item);
    this.close();
  }

  protected isSelected(item: T): boolean {
    return this.selectedItem() === item;
  }

  protected onTriggerClick(): void {
    if (!this.open() && !this.disabled()) {
      this.openDropdown();
    }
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
