import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';

import { Icon } from 'app/components/icon/icon';

import { Tag } from '../../viewmodels/task';
import { TagSearch } from '../tag-search/tag-search';

/**
 * Component for picking tags and displaying selected tags as badges.
 */
@Component({
  selector: 'app-tag-picker',
  imports: [CommonModule, Icon, TagSearch],
  template: `
    <div class="flex flex-col gap-3">
      <div class="relative">
        <app-tag-search
          [availableTags]="availableTags()"
          [selectedTags]="tags()"
          [error]="error()"
          (tagSelected)="onTagSelected($event)"
          (addTag)="tagCreated.emit($event)"
          (searchChanged)="searchChanged.emit($event)" />
      </div>

      <div class="flex flex-wrap gap-3">
        @for (tag of tags(); track tag.id) {
          <div
            class="group animate-in zoom-in-95 relative flex items-center gap-2 rounded-full border px-3 py-1.5 duration-200"
            [style.background-color]="(tag.color || '#6b7280') + '15'"
            [style.border-color]="(tag.color || '#6b7280') + '40'">
            <button
              type="button"
              class="h-2.5 w-2.5 rounded-full transition-transform hover:scale-125 active:scale-95"
              [style.background-color]="tag.color || '#6b7280'"
              [title]="'Change color'"
              (click)="
                activeColorPicker.set(activeColorPicker() === tag.id ? null : tag.id)
              "></button>
            <span class="text-sm font-medium">{{ tag.name }}</span>

            <button
              type="button"
              class="flex h-5 w-5 items-center justify-center rounded-full transition-colors hover:bg-atwell-red hover:text-white"
              (click)="removeTag(tag)">
              <app-icon iconCode="close" class="text-xs" />
            </button>

            @if (activeColorPicker() === tag.id) {
              <div
                class="animate-in fade-in zoom-in-95 absolute bottom-full left-0 z-60 mb-2 flex w-32 flex-wrap gap-1.5 rounded-xl border border-base-300 bg-base-100 p-2 shadow-2xl">
                @for (c of presetColors; track c) {
                  <button
                    type="button"
                    class="h-4 w-4 rounded-full border border-base-300 transition-all hover:scale-110 active:scale-95"
                    [style.background-color]="c"
                    (click)="changeTagColor(tag, c)">
                    <span class="sr-only">{{ c }}</span>
                  </button>
                }
              </div>
            }
          </div>
        }
      </div>

      @if (showCreateNew()) {
        <button
          type="button"
          class="btn gap-2 self-start btn-ghost btn-sm"
          (click)="createNewClicked.emit()">
          <app-icon iconCode="add" />
          Create New Tag
        </button>
      }
    </div>
  `,
  host: {
    class: 'block w-full',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TagPicker {
  /** Currently selected tags */
  readonly tags = input<Tag[]>([]);

  /** List of all tags available to choose from */
  readonly availableTags = input<Tag[]>([]);

  /** Whether to show the button to create a new tag */
  readonly showCreateNew = input<boolean>(true);

  /** Optional error message to display in the search input */
  readonly error = input<string | null>(null);

  /** Emits when a tag is added */
  readonly tagAdded = output<Tag>();

  /** Emits when a tag is removed (outputs the tag ID) */
  readonly tagRemoved = output<number>();

  /** Emits when a new tag name is entered after no results */
  readonly tagCreated = output<string>();

  /** Emits when the "Create New Tag" button is clicked */
  readonly createNewClicked = output<void>();

  /** Emits when a tag's color is changed */
  readonly tagColorChanged = output<{ id: number; color: string }>();

  /** Emits when the search input changes */
  readonly searchChanged = output<string>();

  protected readonly activeColorPicker = signal<number | null>(null);

  protected readonly presetColors = [
    '#ae132a',
    '#1c2b39',
    '#475d76',
    '#6e80a9',
    '#72808a',
    '#e1b74c',
    '#2563eb',
    '#10b981',
    '#f59e0b',
    '#ef4444',
  ];

  protected onTagSelected(tag: Tag) {
    this.tagAdded.emit(tag);
  }

  protected removeTag(tag: Tag) {
    this.tagRemoved.emit(tag.id);
  }

  protected changeTagColor(tag: Tag, color: string) {
    this.tagColorChanged.emit({ id: tag.id, color });
    this.activeColorPicker.set(null);
  }
}
