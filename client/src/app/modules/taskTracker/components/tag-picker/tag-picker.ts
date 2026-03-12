import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { Icon } from 'app/components/icon/icon';

import { Tag } from '../../viewmodels/task';
import { TagItem } from '../tag-item/tag-item';
import { TagSearch } from '../tag-search/tag-search';

/**
 * Component for picking tags and displaying selected tags as badges.
 */
@Component({
  selector: 'app-tag-picker',
  imports: [CommonModule, Icon, TagItem, TagSearch],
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

      @if (tags().length > 0) {
        <div class="flex flex-wrap gap-3">
          @for (tag of tags(); track tag.id) {
            <app-tag-item
              [tag]="tag"
              [removable]="true"
              [clickable]="false"
              (remove)="removeTag($event.tag)" />
          }
        </div>
      }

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

  /** Emits when the search input changes */
  readonly searchChanged = output<string>();

  protected onTagSelected(tag: Tag) {
    this.tagAdded.emit(tag);
  }

  protected removeTag(tag: Tag) {
    this.tagRemoved.emit(tag.id);
  }
}
