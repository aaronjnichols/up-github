import { OverlayModule } from '@angular/cdk/overlay';
import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  computed,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { startWith } from 'rxjs';

import { Icon } from 'app/components/icon/icon';
import { Tag } from '../../viewmodels/task';
import { TagItem } from '../tag-item/tag-item';

/**
 * A searchable dropdown for selecting tags from a list of available tags.
 */
@Component({
  selector: 'app-tag-search',
  imports: [CommonModule, ReactiveFormsModule, Icon, OverlayModule, TagItem],
  template: `
    <div class="relative w-full" cdkOverlayOrigin #origin="cdkOverlayOrigin">
      <div
        class="flex items-center gap-2 rounded-lg border bg-base-100 px-3 py-2 transition-all duration-200 focus-within:border-primary focus-within:ring-2 focus-within:ring-primary"
        [class.border-error]="error()">
        <app-icon iconCode="search" class="text-sm text-base-content/50" />
        <input
          #searchInput
          type="text"
          [formControl]="searchControl"
          placeholder="Search tags..."
          class="flex-1 border-none bg-transparent text-sm outline-none"
          (focus)="onFocus()"
          (keydown.enter)="onEnter($event)"
          (keydown.escape)="showDropdown.set(false)" />
      </div>

      @if (error()) {
        <div class="animate-in fade-in slide-in-from-top-1 mt-1 px-1 text-xs text-error">
          {{ error() }}
        </div>
      }

      <!-- Tag Results Dropdown -->
      <ng-template
        cdkConnectedOverlay
        [cdkConnectedOverlayOrigin]="origin"
        [cdkConnectedOverlayOpen]="
          showDropdown() && (filteredTags().length > 0 || !!searchControl.value)
        "
        [cdkConnectedOverlayOffsetY]="8"
        [cdkConnectedOverlayWidth]="origin.elementRef.nativeElement.offsetWidth"
        (detach)="showDropdown.set(false)">
        <div
          class="animate-in fade-in slide-in-from-top-1 max-h-60 overflow-y-auto rounded-xl border border-base-300 bg-base-100/95 shadow-2xl backdrop-blur-md duration-200">
          @for (tag of filteredTags(); track tag.id) {
            <button
              type="button"
              class="group flex w-full items-center gap-3 p-3 text-left transition-colors hover:bg-base-200"
              (mousedown)="selectTag(tag); $event.preventDefault(); $event.stopPropagation()">
              <app-tag-item [tag]="tag" [clickable]="false" />
            </button>
          }

          @if (filteredTags().length === 0 && searchControl.value) {
            <button
              type="button"
              class="group flex w-full items-center gap-3 p-3 text-left transition-colors hover:bg-base-200"
              (mousedown)="addNewTag(); $event.preventDefault(); $event.stopPropagation()">
              <div
                class="flex h-6 w-6 items-center justify-center rounded-full bg-primary/10 text-primary">
                <app-icon iconCode="add" class="text-xs" />
              </div>
              <div class="flex-1">
                <div class="text-sm font-semibold transition-colors group-hover:text-primary">
                  Add tag "{{ searchControl.value }}"
                </div>
              </div>
            </button>
          }
        </div>
      </ng-template>
    </div>
  `,
  host: {
    class: 'block w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TagSearch {
  private readonly elementRef = inject(ElementRef);

  /** List of tags available to be selected */
  readonly availableTags = input<Tag[]>([]);

  /** Optional error message to display */
  readonly error = input<string | null>(null);

  /** List of tags that are already selected */
  readonly selectedTags = input<Tag[]>([]);

  /** Emits when a tag is selected */
  readonly tagSelected = output<Tag>();

  /** Emits when a new tag name is entered after no results */
  readonly addTag = output<string>();

  /** Emits when the search input changes */
  readonly searchChanged = output<string>();

  protected readonly searchInput = viewChild<ElementRef<HTMLInputElement>>('searchInput');

  protected readonly searchControl = new FormControl('');
  protected readonly showDropdown = signal(false);

  private readonly searchQuery = toSignal(
    this.searchControl.valueChanges.pipe(startWith(this.searchControl.value)),
  );

  protected readonly filteredTags = computed(() => {
    const query = (this.searchQuery() || '').toLowerCase();
    const tags = this.availableTags();
    const selectedIds = new Set(this.selectedTags().map((t) => t.id));
    const unselectedTags = tags.filter((t) => !selectedIds.has(t.id));

    if (!query) return unselectedTags;
    return unselectedTags.filter((t) => t.name.toLowerCase().includes(query));
  });

  protected readonly hasExactMatch = computed(() => {
    const query = (this.searchQuery() || '').trim().toLowerCase();
    if (!query) return false;
    return this.availableTags().some((t) => t.name.toLowerCase() === query);
  });

  constructor() {
    this.searchControl.valueChanges.subscribe((value) => {
      if (value && value !== value.toLowerCase()) {
        this.searchControl.setValue(value.toLowerCase(), { emitEvent: false });
      }
      this.searchChanged.emit((value || '').toLowerCase());
    });
  }

  @HostListener('document:mousedown', ['$event'])
  onDocumentClick(event: MouseEvent) {
    const target = event.target as HTMLElement;
    const isInsideComponent = this.elementRef.nativeElement.contains(target);
    const isInsideOverlay = !!target.closest('.cdk-overlay-container');

    if (!isInsideComponent && !isInsideOverlay) {
      this.showDropdown.set(false);
    }
  }

  protected onFocus() {
    this.showDropdown.set(true);
  }

  protected onEnter(event: Event) {
    event.preventDefault();
    const query = this.searchControl.value?.trim().toLowerCase();
    if (!query) return;

    const filtered = this.filteredTags();
    if (filtered.length > 0) {
      this.selectTag(filtered[0]);
    } else {
      this.addNewTag();
    }
  }

  protected selectTag(tag: Tag) {
    this.tagSelected.emit(tag);
    this.searchControl.setValue('', { emitEvent: false });
    this.showDropdown.set(false);
    this.searchInput()?.nativeElement.blur();
  }

  protected addNewTag() {
    const name = this.searchControl.value?.trim().toLowerCase();
    if (!name) return;

    if (this.hasExactMatch()) {
      return;
    }

    this.addTag.emit(name);
    this.searchControl.setValue('', { emitEvent: false });
    this.showDropdown.set(false);
    this.searchInput()?.nativeElement.blur();
  }
}
